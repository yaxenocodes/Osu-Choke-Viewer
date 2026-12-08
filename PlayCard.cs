using System.ComponentModel;
using Avalonia.Media.Imaging;

namespace OsuChokeTracker;

public class PlayCard : INotifyPropertyChanged
{


public event PropertyChangedEventHandler? PropertyChanged;

public int SetId { get; set; }
public string CoverUrl { get; set; } = "";

private Bitmap? _cover;
public Bitmap? Cover
{
    get { return _cover; }
    set
    {
        _cover = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Cover)));
    }
}

    public string Title { get; set; } = "";
    public string Version { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string ModsText { get; set; } = "";
    public string AccText { get; set; } = "";
    public string MissText { get; set; } = "";
    public string PpText { get; set; } = "";
    public string SsText { get; set; } = "";
    public string GainText { get; set; } = "";
    public string NcText { get; set; } = "";
    public string FixText { get; set; } = "";
    public string NcGainText { get; set; } = "";
    public string RankText { get; set; } = "";
    public string ProfileGainText { get; set; } = "";
    public bool ShowSs { get; set; }
    public string BeatmapUrl { get; set; } = "";
    public string DirectUrl { get; set; } = "";
}
