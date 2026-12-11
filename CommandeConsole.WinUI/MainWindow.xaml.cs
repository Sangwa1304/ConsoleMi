using CommandMiCorp;
using CommandMiCorp.Commands;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Windows.System;

namespace CommandeConsole.WinUI;

public sealed partial class MainWindow : Window
{
    private readonly ObservableCollection<SearchResultItem> _results = [];
    private bool _isSearching;

    public MainWindow()
    {
        InitializeComponent();

        RootGrid.RequestedTheme = App.StartupTheme;
        ThemeSelector.SelectedIndex = App.StartupTheme == ElementTheme.Dark ? 1 : 0;
        LocationText.Text = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        ResultsList.ItemsSource = _results;
    }

    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RootGrid is null || ThemeSelector.SelectedIndex < 0)
            return;

        RootGrid.RequestedTheme = ThemeSelector.SelectedIndex == 1
            ? ElementTheme.Dark
            : ElementTheme.Light;
        ThemeSettings.Save(RootGrid.RequestedTheme);
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e) => _ = BeginSearchAsync();

    private void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
            return;

        e.Handled = true;
        _ = BeginSearchAsync();
    }

    private async Task BeginSearchAsync()
    {
        string query = SearchBox.Text.Trim();
        if (_isSearching || string.IsNullOrWhiteSpace(query))
        {
            if (string.IsNullOrWhiteSpace(query))
                SearchBox.Focus(FocusState.Programmatic);

            return;
        }

        string searchRoot = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Directory.Exists(searchRoot))
        {
            ShowFailure("Le dossier utilisateur est introuvable.");
            return;
        }

        _isSearching = true;
        SearchButton.IsEnabled = false;
        SearchBox.IsEnabled = false;
        LoadingIndicator.IsActive = true;
        LoadingIndicator.Visibility = Visibility.Visible;

        _results.Clear();
        ResultCountText.Text = "0";
        DurationText.Text = "00:00,000";
        StatusText.Text = "Recherche…";
        ResultsHintText.Text = $"Recherche de « {query} »";
        EmptyMessage.Visibility = Visibility.Visible;
        EmptyIcon.Glyph = "\uE721";
        EmptyTitle.Text = "Recherche en cours";
        EmptyDescription.Text = "Le moteur parcourt votre dossier utilisateur. Les fichiers trouvés apparaîtront ici.";
        ResultsList.Visibility = Visibility.Collapsed;

        var stopwatch = Stopwatch.StartNew();
        long resultCount = 0;

        try
        {
            // ResearchCommand is the existing engine used by the console application.
            // A fresh instance is created for each search because it owns its async stream.
            var engine = new ResearchCommand();
            Task consumerTask = Task.CompletedTask;

            await engine.StartSearch(
                searchRoot,
                query,
                results =>
                {
                    consumerTask = ConsumeResultsAsync(results, count =>
                    {
                        resultCount = count;
                    });
                },
                new FilterReach((string[]?)null),
                countConsomator: 1);

            await consumerTask;
            stopwatch.Stop();

            DurationText.Text = stopwatch.Elapsed.ToString(@"mm\:ss\.fff");
            ResultCountText.Text = resultCount.ToString("N0");
            StatusText.Text = "Terminé";
            ResultsHintText.Text = resultCount == 1
                ? "1 fichier correspondant"
                : $"{resultCount:N0} fichiers correspondants";

            if (resultCount == 0)
            {
                EmptyMessage.Visibility = Visibility.Visible;
                EmptyIcon.Glyph = "\uE894";
                EmptyTitle.Text = "Aucun résultat";
                EmptyDescription.Text = $"Aucun fichier contenant « {query} » n’a été trouvé dans votre dossier utilisateur.";
                ResultsList.Visibility = Visibility.Collapsed;
            }
            else
            {
                EmptyMessage.Visibility = Visibility.Collapsed;
                ResultsList.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            DurationText.Text = stopwatch.Elapsed.ToString(@"mm\:ss\.fff");
            ShowFailure($"La recherche a échoué : {ex.Message}");
        }
        finally
        {
            _isSearching = false;
            SearchButton.IsEnabled = true;
            SearchBox.IsEnabled = true;
            LoadingIndicator.IsActive = false;
            LoadingIndicator.Visibility = Visibility.Collapsed;
        }
    }

    private async Task ConsumeResultsAsync(
        IAsyncEnumerable<string> results,
        Action<long> updateCount)
    {
        long count = 0;

        await foreach (string fullPath in results.ConfigureAwait(false))
        {
            count++;
            long currentCount = count;
            string fileName = Path.GetFileName(fullPath);

            DispatcherQueue.TryEnqueue(() =>
            {
                _results.Add(new SearchResultItem(fileName, fullPath));
                ResultCountText.Text = currentCount.ToString("N0");
                EmptyMessage.Visibility = Visibility.Collapsed;
                ResultsList.Visibility = Visibility.Visible;
            });
        }

        updateCount(count);
    }

    private void ShowFailure(string message)
    {
        StatusText.Text = "Erreur";
        ResultsHintText.Text = "La recherche n’a pas pu aboutir.";
        EmptyMessage.Visibility = Visibility.Visible;
        ResultsList.Visibility = Visibility.Collapsed;
        EmptyIcon.Glyph = "\uE783";
        EmptyTitle.Text = "Une erreur est survenue";
        EmptyDescription.Text = message;
    }
}

public sealed record SearchResultItem(string FileName, string FullPath);