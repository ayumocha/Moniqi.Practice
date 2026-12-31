using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AnoMech.Band;

internal sealed record Credentials(string Client, string Secret);
internal static class BandStorage
{
    internal static void Write(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllBytes(temp, bytes); File.Move(temp, path, true); }
        finally { File.Delete(temp); }
    }
    internal static void Save(string path, Credentials pair) => Write(path,
        ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(pair), null, DataProtectionScope.CurrentUser));
    internal static Credentials Read(string path) => JsonSerializer.Deserialize<Credentials>(
        ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser))!;
}

internal sealed class LogsClient(HttpClient http)
{
    internal static string Code(string value)
    {
        value = value.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var u) && u.Scheme == "https" &&
            (u.Host == "fflogs.com" || u.Host.EndsWith(".fflogs.com", StringComparison.OrdinalIgnoreCase))
            && u.Segments.Length >= 3 && u.Segments[1] == "reports/") value = u.Segments[2].TrimEnd('/');
        return Regex.IsMatch(value, "^[a-zA-Z0-9]{8,32}$") ? value : throw new InvalidDataException("请粘贴 FFLogs 报告地址或报告代码。");
    }
    private async Task<JsonElement> Read(HttpRequestMessage request, CancellationToken ct)
    {
        using (request)
        using (var response = await http.SendAsync(request, ct).ConfigureAwait(false))
        {
            if (!response.IsSuccessStatusCode) throw new InvalidDataException((int)response.StatusCode switch
            {
                401 or 403 => "授权失败，请确认凭据与公开报告权限。",
                429 => "FFLogs 请求达到上限，请稍后再试。",
                _ => $"FFLogs 返回 HTTP {(int)response.StatusCode}。"
            });
            using var doc = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false));
            return doc.RootElement.Clone();
        }
    }
    internal async Task<string> Token(Credentials pair, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(pair.Client) || string.IsNullOrWhiteSpace(pair.Secret))
            throw new InvalidDataException("请填写 Client ID 和 Client Secret。");
        var request = new HttpRequestMessage(HttpMethod.Post, "https://www.fflogs.com/oauth/token");
        request.Headers.Authorization = new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Client + ":" + pair.Secret)));
        request.Content = new FormUrlEncodedContent(new Dictionary<string,string> { ["grant_type"] = "client_credentials" });
        var data = await Read(request, ct).ConfigureAwait(false);
        return data.GetProperty("access_token").GetString() ?? throw new InvalidDataException("未取得授权。");
    }
    private async Task<JsonElement> Query(string token, string query, object variables, CancellationToken ct)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "https://www.fflogs.com/api/v2/client");
        request.Headers.Authorization = new("Bearer", token);
        request.Content = new StringContent(JsonSerializer.Serialize(new { query, variables }), Encoding.UTF8, "application/json");
        var root = await Read(request, ct).ConfigureAwait(false);
        if (root.TryGetProperty("errors", out _) || !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object ||
            data.GetProperty("reportData").GetProperty("report") is not { ValueKind: JsonValueKind.Object } report)
            throw new InvalidDataException("无法访问该报告，请确认公开权限、存档状态和 API 可用性。");
        return report;
    }
    internal async Task<LogReport> Report(string value, Credentials pair, CancellationToken ct)
    {
        var code = Code(value);
        var token = await Token(pair, ct).ConfigureAwait(false);
        var report = await Query(token, """
            query($code:String!){reportData{report(code:$code){
              fights { id name startTime endTime kill friendlyPlayers }
              masterData {actors(type:"Player"){ id name subType }}
            }}}
            """, new { code }, ct).ConfigureAwait(false);
        var fights = report.GetProperty("fights").EnumerateArray().Select(f => new LogFight(f.GetProperty("id").GetInt32(),
            f.GetProperty("name").GetString() ?? "", f.GetProperty("startTime").GetInt64(), f.GetProperty("endTime").GetInt64(),
            f.GetProperty("kill").ValueKind == JsonValueKind.True, f.GetProperty("friendlyPlayers").Deserialize<int[]>() ?? []))
            .Where(f => f.Team.Length > 0 && f.End > f.Start).OrderByDescending(f => f.Kill).ThenByDescending(f => f.Id).ToArray();
        var actors = report.GetProperty("masterData").GetProperty("actors").EnumerateArray().Select(a =>
            new LogActor(a.GetProperty("id").GetInt32(), a.GetProperty("name").GetString() ?? "",
                Array.FindIndex(Plan.Jobs, j => j.Equals(a.GetProperty("subType").GetString()?.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))))
            .Where(a => a.Job > 0).ToArray();
        if (fights.Length == 0) throw new InvalidDataException("未找到可用战斗。");
        return new(code, fights, actors);
    }
    internal async Task<Draft> Load(LogReport report, LogFight fight, Credentials pair, CancellationToken ct)
    {
        var token = await Token(pair, ct).ConfigureAwait(false);
        List<LogCast> casts = [];
        await LoadCasts(report.Code, fight, token, "Friendlies", casts, ct).ConfigureAwait(false);
        await LoadCasts(report.Code, fight, token, "Enemies", casts, ct).ConfigureAwait(false);
        var draft = new Draft(fight, report.Actors, casts.Distinct().OrderBy(c => c.At).ToList());
        draft.SuggestSeats();
        return draft;
    }
    private async Task LoadCasts(string code, LogFight fight, string token, string side, List<LogCast> casts, CancellationToken ct)
    {
        var cursor = fight.Start;
        for (var page = 0; page < 30; page++)
        {
            var root = await Query(token, """
                query($code:String!,$id:Int!,$side:HostilityType!,$start:Float!,$end:Float!){reportData{report(code:$code){
                  events(fightIDs:[$id],startTime:$start,endTime:$end,dataType:Casts,hostilityType:$side,limit:5000){data nextPageTimestamp}
                }}}
                """, new { code, side, id = fight.Id, start = cursor, end = fight.End }, ct).ConfigureAwait(false);
            var events = root.GetProperty("events");
            foreach (var e in events.GetProperty("data").EnumerateArray())
            {
                var type = e.GetProperty("type").GetString();
                if (type is not ("begincast" or "cast") || !e.TryGetProperty("abilityGameID", out var id) ||
                    !e.TryGetProperty("sourceID", out var source)) continue;
                casts.Add(new(e.GetProperty("timestamp").GetInt64(), source.GetInt32(),
                    e.TryGetProperty("targetID", out var dst) && dst.ValueKind == JsonValueKind.Number ? dst.GetInt32() : -1,
                    id.GetUInt32(), type == "begincast"));
            }
            if (events.GetProperty("nextPageTimestamp") is not { ValueKind: JsonValueKind.Number } next || next.GetInt64() > fight.End)
                return;
            if (next.GetInt64() <= cursor) break;
            cursor = next.GetInt64();
        }
        throw new InvalidDataException("日志分页不完整，已停止导入。");
    }
}
