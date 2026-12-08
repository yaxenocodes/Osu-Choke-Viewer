using Avalonia.Controls;
using System;
using Avalonia.Interactivity;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia;
using Avalonia.Media;
using Avalonia.Input;

namespace OsuChokeTracker;

public partial class MainWindow : Window
{
    private void MainWindow_Opened(object? sender, EventArgs e)
    {
        if (MainPanel.IsVisible && !string.IsNullOrWhiteSpace(_settings.LastUsername))
        {
            SubmitButton_Click(this, new RoutedEventArgs());
        }
    }
    public MainWindow()
    {
        InitializeComponent();
        _settings = SettingsStore.Load();
        UsernameBox.Text = _settings.LastUsername;

        AccentPicker.Color = Color.Parse(_settings.AccentStart);
        LazerSwitch.IsChecked = _settings.UseLazer;
        string[]? saved = CredentialStore.Load();
        Opened += MainWindow_Opened;
        if (saved != null)
        {
            _clientId = saved[0];
            _clientSecret = saved[1];
            CredentialsPanel.IsVisible = false;
            MainPanel.IsVisible = true;
        }
    }
    private List<Play> _allPlays = new List<Play>();
    private double _profilePp;
    private bool _useNc = true;
    private readonly Dictionary<int, Bitmap> _coverBitmaps = new Dictionary<int, Bitmap>();
    private int _page = 0;
    private bool _calculating = false;
    private AppSettings _settings = new AppSettings();
    private string _clientId = "";
    private CoverCache _covers = new CoverCache();
    private string _clientSecret = "";
    private async void SubmitButton_Click(object? sender, RoutedEventArgs e)
    {
        string? username = UsernameBox.Text;
        if (string.IsNullOrWhiteSpace(username))
        {
            OutputText.Text = "Enter username before you continue.";
            return;
        }
        OutputText.Text = "Working Please wait...";
        try
        {
            var api = new OsuApi();
            string token = await api.GetTokenAsync(_clientId, _clientSecret);
            UserInfo user = await api.GetUserAsync(token, username);
            List<Play> plays = await api.GetTopPlaysAsync(token, user.Id);
            _allPlays = plays;
            _profilePp = user.Pp;
            for (int i = 0; i < plays.Count; i++)
            {
                plays[i].Rank = i + 1;
            }
            _page = 0;
            ShowPlays();
            _settings.LastUsername = username.Trim();
            SettingsStore.Save(_settings);
        }
        catch (Exception ex)
        {
            OutputText.Text = ex.Message;
        }
    }
    private async void SaveCredsButton_Click(object? sender, RoutedEventArgs e)
    {
        string id = (ClientIdBox.Text ?? "").Trim();
        string secret = (ClientSecretBox.Text ?? "").Trim();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret))
        {
            CredsStatus.Text = "Enter both the Client ID and the Client Secret.";
            return;
        }
        CredsStatus.Text = "Checking...";
        SaveCredsButton.IsEnabled = false;
        try
        {
            var api = new OsuApi();
            await api.GetTokenAsync(id, secret);
        }
        catch (Exception ex)
        {
            CredsStatus.Text = ex.Message;
            SaveCredsButton.IsEnabled = true;
            return;
        }
        SaveCredsButton.IsEnabled = true;
        _clientId = id;
        _clientSecret = secret;
        CredentialStore.Save(id, secret);
        CredentialsPanel.IsVisible = false;
        MainPanel.IsVisible = true;
    }
    private async void LogoutButton_Click(object? sender, RoutedEventArgs e)
    {
        ConfirmWindow dialog = new ConfirmWindow();
        bool confirmed = await dialog.ShowDialog<bool>(this);
        if (!confirmed)
        {
            return;
        }
        CredentialStore.Delete();
        _clientId = "";
        _clientSecret = "";
        _allPlays = new List<Play>();
        CardsList.ItemsSource = null;
        OutputText.Text = "Results will appear here.";
        ClientIdBox.Text = "";
        ClientSecretBox.Text = "";
        CredsStatus.Text = "";
        MainPanel.IsVisible = false;
        CredentialsPanel.IsVisible = true;
    }
    private void OpenLink_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string url)
        {
            bool useLazer = LazerSwitch.IsChecked == true && url.StartsWith("osu://");
            if (useLazer)
            {
                string lazerPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "osulazer", "current", "osu!.exe");
                if (!File.Exists(lazerPath))
                {
                    OutputText.Text = "Could not find osu!(lazer) at " + lazerPath;
                    return;
                }
                Process.Start(new ProcessStartInfo(lazerPath, url));
            }
            else
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }
    }
    private async Task LoadCoversAsync(List<PlayCard> cards)
    {
        foreach (PlayCard card in cards)
        {
            if (_coverBitmaps.TryGetValue(card.SetId, out Bitmap? cached))
            {
                card.Cover = cached;
                continue;
            }
            string? path = await _covers.GetCoverPathAsync(card.SetId, card.CoverUrl);
            if (path == null)
            {
                continue;
            }
            try
            {
                using FileStream stream = File.OpenRead(path);
                Bitmap bmp = Bitmap.DecodeToWidth(stream, 560);
                _coverBitmaps[card.SetId] = bmp;
                card.Cover = bmp;
            }
            catch
            {
                continue;
            }
        }
    }
    private void LazerSwitch_Changed(object? sender, RoutedEventArgs e)
    {
        _settings.UseLazer = LazerSwitch.IsChecked == true;
        SettingsStore.Save(_settings);
    }
    private async Task LoadSsAsync(List<Play> list)
    {
        _calculating = true;
        try
        {
            MapCache cache = new MapCache();
            int done = 0;
            foreach (Play play in list)
            {
                if (play.SsReady)
                {
                    continue;
                }
                string path = await cache.GetMapPathAsync(play.Map.Id);
                string[] mods = play.GetCalcMods();
                play.SsPp = await Task.Run(() => PpCalculator.CalculateSs(path, mods));
                NcResult nc = await Task.Run(() => PpCalculator.CalculateNoChoke(path, mods, play.Statistics));
                play.NcPp = nc.Pp;
                play.AimDiff = nc.Aim;
                play.SpeedDiff = nc.Speed;
                play.MapMaxCombo = nc.MaxCombo;
                play.NcReady = true;
                play.SsReady = true;
                done++;
                PageLabel.Text = $"Calculating SS pp {done}/{list.Count}";
            }
            _calculating = false;
            ShowPlays();
        }
        catch (Exception ex)
        {
            _calculating = false;
            OutputText.Text = ex.Message;
        }
    }

    private void ShowPlays()
    {
        if (_allPlays.Count == 0)
        {
            return;
        }
        double minPp = (double)(MinPpBox.Value ?? 0);
        double minGain = (double)(MinGainBox.Value ?? 0);
        double maxAcc = (double)(MaxAccBox.Value ?? 0);
        bool onlyChokes = MissesBox.IsChecked == true;
        bool lazerOnly = LazerBox.IsChecked == true;
        bool useNc = _useNc;
        List<Play> filtered = _allPlays.Where(play => play.Pp > minPp && (!(useNc ? play.NcReady : play.SsReady) || (useNc ? play.NcGain : play.Gain) >= minGain) && (play.Accuracy * 100 < maxAcc) && (!onlyChokes || play.IsChoke) && (!lazerOnly || play.Type == "solo_score")).ToList();
        int sortChoice = SortBox.SelectedIndex;
        if (sortChoice == 0)
        {
            filtered = filtered.OrderBy(play => play.Accuracy).ToList();
        }
        else if (sortChoice == 1)
        {
            filtered = filtered.OrderBy(play => play.Pp).ToList();
        }
        else if (sortChoice == 2)
        {
            filtered = filtered.OrderBy(play => play.Statistics.CountMiss).ToList();
        }
        else if (sortChoice == 3)
        {
            filtered = filtered.OrderBy(play => useNc ? play.NcGain : play.Gain).ToList();
        }
        bool highToLow = OrderBox.SelectedIndex == 0;
        if (highToLow)
        {
            filtered.Reverse();
        }
        int[] sizes = { 10, 20, 50, 100, int.MaxValue };
        int perPage = sizes[PpPg.SelectedIndex];
        int totalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)perPage));
        if (_page >= totalPages)
        {
            _page = totalPages - 1;
        }
        List<Play> shown = filtered.Skip(_page * perPage).Take(perPage).ToList();
        PageLabel.Text = $"Page {_page + 1} of {totalPages}";
        PrevButton.IsEnabled = _page > 0;
        NextButton.IsEnabled = _page < totalPages - 1;
        List<PlayCard> cards = new List<PlayCard>();
        bool showSs = SsBox.IsChecked == true;
        var allPps = _allPlays.Select(p => p.Pp).ToList();
        double oldTotal = ProfileMath.WeightedTotal(allPps);
        foreach (Play play in shown)
        {
            PlayCard card = new PlayCard();
            card.Title = play.MapSet.Title;
            card.Version = play.Map.Version;
            card.Subtitle = play.MapSet.Artist;
            string mods = play.Mods.Count > 0 ? string.Join(", ", play.Mods) : "NM";
            string version = play.Type == "solo_score" ? "Lazer" : "Stable";
            card.ModsText = $"{mods} · {version}" + (play.NcReady ? $" · {play.GetMapType()}" : "");
            card.RankText = $"#{play.Rank}";
            card.AccText = $"{play.Accuracy * 100:F2}%";
            card.MissText = play.Statistics.CountMiss.ToString();
            card.PpText = $"{play.Pp:F2}pp";
            card.ShowSs = showSs;
            card.SsText = play.SsReady ? $"{play.SsPp:F2}pp" : "calculating...";
            if (useNc)
            {
                card.GainText = play.NcReady ? $"+{play.NcGain:F2}pp" : "";
            }
            else
            {
                card.GainText = play.SsReady ? $"+{play.Gain:F2}pp" : "";
            }
            card.NcText = play.NcReady ? $"{play.NcPp:F2}pp" : "calculating...";
            card.NcGainText = play.NcReady ? $"+{play.NcGain:F2}pp" : "";
            card.FixText = play.NcReady && play.IsChoke ? $"Misses {play.Statistics.CountMiss} → 0 · Combo {play.MaxCombo}x → {play.MapMaxCombo}x" : "";
            card.BeatmapUrl = $"https://osu.ppy.sh/beatmapsets/{play.Map.BeatmapSetId}#osu/{play.Map.Id}";
            card.DirectUrl = $"osu://b/{play.Map.Id}";
            double newPp = useNc ? play.NcPp : play.SsPp;
            double profileGain = 0;
            bool ready = useNc ? play.NcReady : play.SsReady;
            if (ready)
            {
                var swapped = new List<double>(allPps);
                swapped[swapped.IndexOf(play.Pp)] = newPp;
                profileGain = ProfileMath.WeightedTotal(swapped) - oldTotal;
            }
            card.ProfileGainText = ready ? $"+{profileGain:F2} profile pp" : "";
            cards.Add(card);
            card.SetId = play.Map.BeatmapSetId;
            card.CoverUrl = play.MapSet.Covers.Card;
        }
        var fixedPps = new List<double>();
        foreach (Play p in _allPlays)
        {
            bool rdy = useNc ? p.NcReady : p.SsReady;
            fixedPps.Add(rdy ? (useNc ? p.NcPp : p.SsPp) : p.Pp);
        }
        double newTotal = ProfileMath.WeightedTotal(fixedPps);
        TotalText.Text = $"Profile pp: {_profilePp:F0}pp → {_profilePp + newTotal - oldTotal:F0}pp if all chokes were fixed (+{newTotal - oldTotal:F0})";
        var chokes = filtered.Where(p => p.IsChoke && p.NcReady).ToList();
        LostText.Text = LostLine("All chokes", chokes) + "\n"
          + LostLine("Aim", chokes.Where(p => p.GetMapType() == "Aim").ToList()) + "\n"
          + LostLine("Stream", chokes.Where(p => p.GetMapType() == "Stream").ToList()) + "\n"
          + LostLine("Balanced", chokes.Where(p => p.GetMapType() == "Balanced").ToList());

        SummaryPanel.IsVisible = showSs;
        CardsList.ItemsSource = cards;
        _ = LoadCoversAsync(cards);
        OutputText.Text = "Plays Shown: " + filtered.Count;
        bool needAll = sortChoice == 3 || showSs;
        var toCalc = needAll ? filtered : shown;
        if ((showSs || needAll) && !_calculating && toCalc.Any(play => !play.SsReady))
        {
            _ = LoadSsAsync(toCalc);
        }
    }
    private string LostLine(string label, List<Play> list)
    {
        if (list.Count == 0)
        {
            return $"{label}: none";
        }
        double total = list.Sum(p => p.NcGain);
        double avg = total / list.Count;
        return $"{label}: {list.Count} chokes · avg {avg:F1}pp lost · total {total:F0} unweighted pp total";
    }
    private void OptionChanged(object? sender, SelectionChangedEventArgs e)
    {
        _page = 0;
        ShowPlays();
    }
    private void CheckChanged(object? sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.IsChecked != true)
        {
            return;
        }
        if (sender == NcRadio)
        {
            _useNc = true;
        }
        else if (sender == SsRadio)
        {
            _useNc = false;
        }
        _page = 0;
        ShowPlays();
    }
    private void NumberChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        _page = 0;
        ShowPlays();
    }
    private void PrevButton_Click(object? sender, RoutedEventArgs e)
    {
        _page--;
        ShowPlays();
    }
    private void NextButton_Click(object? sender, RoutedEventArgs e)
    {
        _page++;
        ShowPlays();
    }
    private void SettingsButton_Click(object? sender, RoutedEventArgs e)
    {
        MainPanel.IsVisible = false;
        SettingsPanel.IsVisible = true;
    }

    private void BackButton_Click(object? sender, RoutedEventArgs e)
    {
        MainPanel.IsVisible = true;
        SettingsPanel.IsVisible = false;
    }
    private void AccentPicker_ColorChanged(object? sender, ColorChangedEventArgs e)
    {
        Application.Current!.Resources["AccentStartColor"] = e.NewColor;
        _settings.AccentStart = e.NewColor.ToString();
        SettingsStore.Save(_settings);
    }
    private void ResetButton_Click(object? sender, RoutedEventArgs e)
    {
        AccentPicker.Color = Color.Parse("#7c3aed");
    }
    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);

        }
    }
    private void MinButton_Click(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }
    private void MaxButton_Click(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
