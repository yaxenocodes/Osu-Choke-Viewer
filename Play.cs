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
    public bool SsReady { get; set; }
    public double Gain => SsPp - Pp;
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