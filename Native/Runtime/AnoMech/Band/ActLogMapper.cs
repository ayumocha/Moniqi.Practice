using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AnoMech.Band;

internal sealed class ActLogMapper
{
    private readonly Dictionary<string, string[]> actors = new();
    private readonly Dictionary<string, string> bases = new();
    internal void Clear() { actors.Clear(); bases.Clear(); }

    internal static string Combat(bool active) =>
        $"260|{DateTimeOffset.Now:O}|" + (active ? "1|1|1|1" : "1|0|1|0") + "|0000000000000000";

    // ExtraLog and OverlayPlugin use additional event IDs for coordinates and tether subjects.
    // A multi-target ability has one cast location, regardless of how many recipients it hits.
    internal string? Extra(string mapped)
    {
        var f = mapped.Split('|');
        string Row(string type, params string[] fields) =>
            type + "|" + f[1] + "|" + string.Join('|', fields) + "|0000000000000000";
        if (f[0] is "21" or "22" && f[45] is "0" or "")
            return Row("264", f[2], f[4], f[44], "0", f[40], f[41], f[42], f[43], f[6]);
        if (f[0] == "261")
            return Row("4357", f[3], "", f[5], f[9], f[11], f[13], f[7], "0");
        if (f[0] is "35" or "271" && bases.TryGetValue(f[2], out var npc) && actors.TryGetValue(f[2], out var p))
        {
            if (f[0] == "35")
                return Row("4368", f[2], f[3], "", npc, p[0], p[1], p[2], p[3], f[4], f[8], "00");
            return Row("4367", f[2], "敌人", "", npc, f[6], f[7], f[8], f[3]);
        }
        return null;
    }
    internal string? Convert(string input, int zone, int groups, Func<uint, string?> resolve)
    {
        if (!ActBatch.Supported(zone) || input.Length > 2048 || input.Any(char.IsControl)) return null;
        var f = input.Split('|');
        if (f.Length < 5 || f[^1] != "" || !DateTimeOffset.TryParseExact(f[1], "yyyy-MM-ddTHH:mm:ss.fffzzz",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var at)) return null;
        string Name(string id) => uint.TryParse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var entity)
            ? (resolve(entity) ?? "").Replace('|', ' ').Replace('\n', ' ').Replace('\r', ' ') : "";
        string[] Row(string type, params string[] body) => [type, "", ..body, ""];
        var director = zone == 1363 ? "800375D2" : zone == 968 ? "8003759A" : null;
        if (f[0].StartsWith('M'))
        {
            switch (f[0])
            {
                case "M0" when f.Length == 5 && director != null:
                    f = Row("257", director, f[2], f[3]); break;
                case "M8" when f.Length == 5 && director != null:
                    f = Row("33", director, f[2], f[3], "0", "0", "0"); break;
                case "M6" when f.Length == 6: f = Row("266", f[2], f[3], f[4]); break;
                case "M9" when f.Length == 6: f = Row("29", "Add", f[2], f[3], Name(f[3]), f[4], Name(f[4])); break;
                case "M1" or "M2" or "M3" or "M5" or "MA" when f.Length >= 6 &&
                        uint.TryParse(f[3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var baseId):
                    var id = f[2];
                    var npc = baseId.ToString(CultureInfo.InvariantCulture);
                    if (f[0] is "M1" or "M3" or "M5" && (bases.Count < 512 || bases.ContainsKey(id))) bases[id] = npc;
                    if (f[0] == "M5" && f.Length == 6)
                    {
                        var pos = actors.GetValueOrDefault(id) ?? ["", "", "", ""];
                        f = Row("65943", id, "敌人", "", npc, pos[0], pos[1], pos[2], pos[3], f[4]);
                        break;
                    }
                    if (f.Length != (f[0] == "MA" ? 11 : 9)) return null;
                    if (actors.Count < 512 || actors.ContainsKey(id)) actors[id] = f[4..8];
                    f = f[0] switch
                    {
                        "M1" => Row("03", id, "敌人", "", "", "", "", "", "", npc, "", "", "", "", "", "", f[4], f[5], f[6], f[7]),
                        "M2" => Row("261", "Add", id, "BNpcID", f[3], "Heading", f[7], "PosX", f[4], "PosY", f[5], "PosZ", f[6]),
                        "M3" => Row("271", id, f[7], "", "", f[4], f[5], f[6]),
                        _ => Row("65949", id, "物件", "", npc, f[4], f[5], f[6], f[7], f[8], f[9], "0", "0")
                    };
                    break;
                default: return null;
            }
        }
        else
        {
            if (f.Length < 7) return null;
            void Restore(int i) { if (f.Length > i + 1 && f[i + 1] == "") f[i + 1] = Name(f[i]); }
            switch (f[0])
            {
                case "20" or "21" or "22": Restore(2); Restore(6); break;
                case "25" or "34": Restore(2); Restore(4); break;
                case "26" or "30": Restore(5); Restore(7); break;
                case "27": Restore(2); f[4] = f[5] = "0000"; break;
                case "35" when f.Length == 10: Restore(2); Restore(4); f[6] = f[7] = "0000"; break;
                case "271" when f.Length == 10:
                    if (actors.ContainsKey(f[2])) actors[f[2]] = [f[6], f[7], f[8], f[3]];
                    break;
                case "263" or "273": break;
                default: return null;
            }
        }
        if ((ActBatch.Group(f[0]) & groups) == 0) return null;
        f[1] = at.ToString("O", CultureInfo.InvariantCulture);
        f[^1] = "0000000000000000";
        var result = string.Join('|', f);
        return ActBatch.ValidLine(result) ? result : null;
    }
}
