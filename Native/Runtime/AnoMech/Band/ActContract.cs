#nullable disable
using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Moniqi.Control.Protocol;

namespace AnoMech.Band;

// Shared by the net48 ACT consumer and the Dalamud producer. No arbitrary destinations or commands.
internal sealed class ActBatch
{
    public string client { get; set; }
    public long seq { get; set; }
    public long created { get; set; }
    public string speech { get; set; }
    public string[] lines { get; set; } = Array.Empty<string>();
    public int zone { get; set; }
    // Optional, so older receivers can keep accepting ordinary combat events.
    public uint[] roster { get; set; }
    internal static bool ValidRoster(uint[] ids) => ids != null && ids.Length == 8 &&
        ids.All(id => id is > 0 and < 0xE0000000) && ids.Distinct().Count() == 8;

    internal string PartyLine() => zone == 1363 && (roster?.Length == 0 || ValidRoster(roster))
        ? $"11|{DateTimeOffset.Now:O}|{roster.Length}|" +
            string.Concat(roster.Select(id => id.ToString("X8", CultureInfo.InvariantCulture) + "|")) +
            "0000000000000000"
        : null;
    public PracticeActPage page { get; set; }
    public bool close { get; set; }

    internal static readonly string Pipe = PipeName();
    private static string PipeName()
    {
        using var process = Process.GetCurrentProcess();
        return "IsshoniPractice.Act.v1." + process.SessionId.ToString(CultureInfo.InvariantCulture);
    }
    internal static bool Supported(int id) => id is 887 or 968 or 1122 or 1238 or 1363;
    internal static int Group(string type) => type switch
    {
        "20" or "21" or "22" or "263" or "264" => 1,
        "25" or "26" or "30" => 2,
        "27" or "35" or "29" or "4368" => 4,
        "03" or "33" or "34" or "257" or "266" or "271" or "273" or "65943" or "65949" or "261" or "4357" or "4367" or "260" => 8,
        _ => 0
    };
    internal bool Valid(long now) => Guid.TryParseExact(client, "N", out _) && seq > 0 &&
        created >= now - 3000 && created <= now + 1000 &&
        (speech == null || speech.Length <= 96 && !speech.Any(char.IsControl)) &&
        lines != null && lines.Length <= 32 && (lines.Length == 0 || Supported(zone)) &&
        (roster == null || zone == 1363 && (roster.Length == 0 || ValidRoster(roster))) &&
        lines.All(ValidLine) && (page == null || Supported(page.zone) && page.zone == zone && !close);

    internal static bool ValidLine(string line)
    {
        if (string.IsNullOrEmpty(line) || line.Length > 2048 || line.Any(char.IsControl)) return false;
        var f = line.Split('|');
        var count = f[0] switch
        {
            "20" => 14, "21" or "22" => 48, "25" => 7, "26" or "30" => 13,
            "27" or "263" or "273" or "29" => 9, "34" => 8, "35" or "271" => 10,
            "03" => 22, "33" => 9, "257" or "266" => 6, "65943" => 12, "65949" => 15, "261" => 15,
            "264" => 12, "4357" or "4367" => 11, "4368" => 14, "260" => 7,
            _ => 0
        };
        return f.Length == count && f[count - 1] == "0000000000000000" &&
            DateTimeOffset.TryParseExact(f[1], "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }
}
internal sealed class ActAck
{
    public string client { get; set; }
    public long seq { get; set; }
    public int accepted { get; set; }
    public bool partySubmitted { get; set; }
    public string status { get; set; }
    public int next { get; set; }
    public string meter { get; set; }
}
