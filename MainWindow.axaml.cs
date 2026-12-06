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
    public MainWindow()
    {
        InitializeComponent();
        _settings = SettingsStore.Load();
        AccentPicker.Color = Color.Parse(_settings.AccentStart);
        LazerSwitch.IsChecked = _settings.UseLazer;
        string[]? saved = CredentialStore.Load();
        if (saved != null)
        {
            _clientId = saved[0];
            _clientSecret = saved[1];
            CredentialsPanel.IsVisible = false;
            MainPanel.IsVisible = true;
        }
    }
    private List<Play> _allPlays = new List<Play>();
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
            int userId = await api.GetUserIdAsync(token, username);
            List<Play> plays = await api.GetTopPlaysAsync(token, userId);
            _allPlays = plays;
            _page = 0;
            ShowPlays();
        }
        catch (Exception ex)
        {
            OutputText.Text = ex.Message;
        }
    }
    private void SaveCredsButton_Click(object? sender, RoutedEventArgs e)
    {
        string id = (ClientIdBox.Text ?? "").Trim();
        string secret = (ClientSecretBox.Text ?? "").Trim();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret))
        {
            CredsStatus.Text = "Enter both the Client ID and the Client Secret.";
            return;
        }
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
            string? path = await _covers.GetCoverPathAsync(card.SetId, card.CoverUrl);
            if (path == null)
            {
                continue;
            }
            try
            {
                using FileStream stream = File.OpenRead(path);
                card.Cover = Bitmap.DecodeToWidth(stream, 560);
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
        double maxAcc = (double)(MaxAccBox.Value ?? 0);
        bool onlyMisses = MissesBox.IsChecked == true;
        bool lazerOnly = LazerBox.IsChecked == true;
        List<Play> filtered = _allPlays.Where(play => play.Pp > minPp && (play.Accuracy * 100 < maxAcc) && (!onlyMisses || play.Statistics.CountMiss > 0) && (!lazerOnly || play.Type == "solo_score")).ToList();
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
            filtered = filtered.OrderBy(play => play.Gain).ToList();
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
            card.Subtitle = $"{play.MapSet.Artist} · {play.Map.Version}";
            string mods = play.Mods.Count > 0 ? string.Join(", ", play.Mods) : "NM";
            string version = play.Type == "solo_score" ? "Lazer" : "Stable";
            card.ModsText = $"{mods} · {version}";
            card.AccText = $"{play.Accuracy * 100:F2}%";
            card.MissText = play.Statistics.CountMiss.ToString();
            card.PpText = $"{play.Pp:F2}pp";
            card.ShowSs = showSs;
            card.SsText = play.SsReady ? $"{play.SsPp:F2}pp" : "calculating...";
            card.GainText = play.SsReady ? $"+{play.Gain:F2}pp" : "";
            card.BeatmapUrl = $"https://osu.ppy.sh/beatmapsets/{play.Map.BeatmapSetId}#osu/{play.Map.Id}";
            card.DirectUrl = $"osu://b/{play.Map.Id}";
            double profileGain = 0;
            if (play.SsReady)
            {
                var swapped = new List<double>(allPps);
                swapped[swapped.IndexOf(play.Pp)] = play.SsPp;
                profileGain = ProfileMath.WeightedTotal(swapped) - oldTotal;
            }
            card.ProfileGainText = play.SsReady ? $"+{profileGain:F2} profile pp" : "";
            cards.Add(card);
            card.SetId = play.Map.BeatmapSetId;
            card.CoverUrl = play.MapSet.Covers.Card;
        }
        CardsList.ItemsSource = cards;
        _ = LoadCoversAsync(cards);
        OutputText.Text = "Plays Shown: " + filtered.Count;
        bool needAll = sortChoice == 3;
        var toCalc = needAll ? filtered : shown;
        if ((showSs || needAll) && !_calculating && toCalc.Any(play => !play.SsReady))
        {
            _ = LoadSsAsync(toCalc);
        }
    }
    private void OptionChanged(object? sender, SelectionChangedEventArgs e)
    {
        _page = 0;
        ShowPlays();
    }
    private void CheckChanged(object? sender, RoutedEventArgs e)
    {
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
