using Avalonia.Controls;
using System;
using Avalonia.Interactivity;
using System.Collections.Generic;
using System.Linq;

namespace OsuChokeTracker;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
    private List<Play> _allPlays = new List<Play>();
    private int _page = 0;
    private async void SubmitButton_Click(object? sender, RoutedEventArgs e)
    {
        OutputText.Text = PpCalculator.CalculateSs(@"C:\Projects\GameCalc\5682373.osu", new[] { "HR" }).ToString();
        return;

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
            string? id = Environment.GetEnvironmentVariable("OSU_CLIENT_ID");
            string? secret = Environment.GetEnvironmentVariable("OSU_CLIENT_SECRET");
            string token = await api.GetTokenAsync(id, secret);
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
        string text = "";
        foreach (Play play in shown)
        {
            text += $"{play.MapSet.Title} [{play.Map.Version}] {play.Accuracy * 100:F2}% {play.Statistics.CountMiss} miss {play.Pp:F3}pp\n";
        }
        OutputText.Text = "Plays Shown: " + filtered.Count + "\n\n" + text;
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

}
