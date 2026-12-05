namespace OsuChokeTracker;

public class PlayCard
{
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string ModsText { get; set; } = "";
    public string AccText { get; set; } = "";
    public string MissText { get; set; } = "";
    public string PpText { get; set; } = "";
    public string SsText { get; set; } = "";
    public string GainText { get; set; } = "";
    public bool ShowSs { get; set; }
    public string BeatmapUrl { get; set; } = "";
    public string DirectUrl { get; set; } = "";
}