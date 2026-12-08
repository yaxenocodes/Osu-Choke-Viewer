using System.Collections.Generic;
using System.Text.Json.Serialization;
using HtmlAgilityPack;

public class PlayStats
{
    [JsonPropertyName("count_300")]
    public int Count300 { get; set; }
    [JsonPropertyName("count_100")]
    public int Count100 { get; set; }
    [JsonPropertyName("count_50")]
    public int Count50 { get; set; }
    [JsonPropertyName("count_miss")]
    public int CountMiss { get; set; }
}
public class Play
{

    public string[] GetCalcMods()
    {
        List<string> result = new List<string>(Mods);
        if (Type != "solo_score" && !result.Contains("CL"))
        {
            result.Add("CL");
        }
        return result.ToArray();
    }
    public double SsPp { get; set; }
    public double NcPp { get; set; }
    public double AimDiff { get; set; }
    public double SpeedDiff { get; set; }
    public int MapMaxCombo { get; set; }
    public bool SsReady { get; set; }
    public bool NcReady { get; set; }
    public double NcGain => NcPp - Pp;
    public double StyleRatio => AimDiff > 0 ? SpeedDiff / AimDiff : 0;
    public int Rank { get; set; }
    public double Gain => SsPp - Pp;
    public string GetMapType()
    {
        if (StyleRatio >= 0.8)
        {
            return "Stream";
        }
        if (StyleRatio < 0.7)
        {
            return "Aim";
        }
        return "Balanced";
    }
    [JsonPropertyName("accuracy")]
    public double Accuracy { get; set; }
    [JsonPropertyName("max_combo")]
    public int MaxCombo { get; set; }
    [JsonPropertyName("mods")]
    public List<string> Mods { get; set; } = new List<string>();
    [JsonPropertyName("pp")]
    public double Pp { get; set; }
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";
    [JsonPropertyName("statistics")]
    public PlayStats Statistics { get; set; } = new PlayStats();
    [JsonPropertyName("beatmap")]
    public MapInfo Map { get; set; } = new MapInfo();
    [JsonPropertyName("beatmapset")]
    public MapSetInfo MapSet { get; set; } = new MapSetInfo();
    [JsonPropertyName("is_perfect_combo")]
    public bool? IsPerfectCombo { get; set; }
    [JsonPropertyName("legacy_perfect")]
    public bool? LegacyPerfect { get; set; }
    [JsonPropertyName("perfect")]
    public bool? Perfect { get; set; }

    public bool IsChoke => Statistics.CountMiss > 0 || IsPerfectCombo == false || LegacyPerfect == false || Perfect == false;

}
public class MapInfo
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
    [JsonPropertyName("beatmapset_id")]
    public int BeatmapSetId { get; set; }
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";
    [JsonPropertyName("difficulty_rating")]
    public double DifficultyRating { get; set; }
}
public class MapSetInfo
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";
    [JsonPropertyName("artist")]
    public string Artist { get; set; } = "";
    [JsonPropertyName("covers")]
    public CoverInfo Covers { get; set; } = new CoverInfo();
}

public class CoverInfo
{
    [JsonPropertyName("card@2x")]
    public string Card { get; set; } = "";
}