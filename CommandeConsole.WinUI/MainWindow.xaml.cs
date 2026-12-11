using CommandMiCorp;
using CommandMiCorp.Commands;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Windows.System;

namespace CommandeConsole.WinUI;

public sealed partial class MainWindow : Window
{
    private const string ZeroDurationFormat = "00:00.000";
    private const string ElapsedTimeFormat = @"mm\:ss\.fff";

    private readonly ObservableCollection<SearchResultItem> _results = [];
    private bool _isSearching;

    public MainWindow()
    {
        InitializeComponent();

        RootGrid.RequestedTheme = App.StartupTheme;
        ThemeSelector.SelectedIndex = App.StartupTheme == ElementTheme.Dark ? 1 : 0;
        LocationText.Text = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        DurationText.Text = ZeroDurationFormat;
        ResultsList.ItemsSource = _results;
    }

    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RootGrid is null || ThemeSelector.SelectedIndex < 0)
        {
            return;
        }

        RootGrid.RequestedTheme = ThemeSelector.SelectedIndex == 1
            ? ElementTheme.Dark
            : ElementTheme.Light;

        ThemeSettings.Save(RootGrid.RequestedTheme);
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        _ = BeginSearchAsync();
    }

    private void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        _ = BeginSearchAsync();
    }

    private async Task BeginSearchAsync()
    {
        string query = SearchBox.Text.Trim();
        if (_isSearching || string.IsNullOrWhiteSpace(query))
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                SearchBox.Focus(FocusState.Programmatic);
            }

            return;
        }

        string searchRoot = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(searchRoot) || !Directory.Exists(searchRoot))
        {
            ShowFailure("Le dossier utilisateur est introuvable.");
            return;
        }

        SetSearchingUiState(isSearching: true, query);

        var stopwatch = Stopwatch.StartNew();
        long resultCount = 0;

        try
        {
            // ResearchCommand owns an async stream per run, so instantiate one per search.
            var engine = new ResearchCommand();
            var consumerStartedOrCompleted = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);

            await engine.StartSearch(
                searchRoot,
                query,
                results =>
                {
                    Task task = ConsumeResultsAsync(results, count => resultCount = count);
                    consumerStartedOrCompleted.TrySetResult(task);
                },
                new FilterReach((string[]?)null),
                countConsomator: 1);

            if (consumerStartedOrCompleted.Task.IsCompleted)
            {
                await await consumerStartedOrCompleted.Task;
            }

            stopwatch.Stop();
            string formattedDuration = stopwatch.Elapsed.ToString(ElapsedTimeFormat, CultureInfo.InvariantCulture);

            DurationText.Text = formattedDuration;
            ResultCountText.Text = resultCount.ToString("N0", CultureInfo.CurrentCulture);
            StatusText.Text = "Terminé";
            ResultsHintText.Text = resultCount == 1
                ? "1 fichier correspondant"
                : $"{resultCount.ToString("N0", CultureInfo.CurrentCulture)} fichiers correspondants";

            if (resultCount == 0)
            {
                EmptyMessage.Visibility = Visibility.Visible;
                EmptyIcon.Glyph = "\uE894";
                EmptyTitle.Text = "Aucun résultat";
                EmptyDescription.Text = $"Aucun fichier contenant « {query} » n'a été trouvé dans votre dossier utilisateur.";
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
            DurationText.Text = stopwatch.Elapsed.ToString(ElapsedTimeFormat, CultureInfo.InvariantCulture);
            ShowFailure($"La recherche a échoué : {ex.Message}");
        }
        finally
        {
            SetSearchingUiState(isSearching: false, query);
            SearchBox.Focus(FocusState.Programmatic);
        }
    }

    private void SetSearchingUiState(bool isSearching, string query)
    {
        _isSearching = isSearching;
        SearchButton.IsEnabled = !isSearching;
        SearchBox.IsEnabled = !isSearching;
        LoadingIndicator.IsActive = isSearching;
        LoadingIndicator.Visibility = isSearching ? Visibility.Visible : Visibility.Collapsed;

        if (!isSearching)
        {
            return;
        }

        _results.Clear();
        ResultCountText.Text = "0";
        DurationText.Text = ZeroDurationFormat;
        StatusText.Text = "Recherche…";
        ResultsHintText.Text = $"Recherche de « {query} »";
        EmptyMessage.Visibility = Visibility.Visible;
        EmptyIcon.Glyph = "\uE721";
        EmptyTitle.Text = "Recherche en cours";
        EmptyDescription.Text = "Analyse du dossier utilisateur en cours…";
        ResultsList.Visibility = Visibility.Collapsed;
    }

    private async Task ConsumeResultsAsync(
        IAsyncEnumerable<string> results,
        Action<long> updateCount)
    {
        long count = 0;
        var batch = new List<SearchResultItem>(32);

        await foreach (string fullPath in results.ConfigureAwait(false))
        {
            count++;
            string fileName = Path.GetFileName(fullPath);
            batch.Add(new SearchResultItem(fileName, fullPath));

            if (batch.Count >= 32)
            {
                List<SearchResultItem> flushBatch = batch;
                long currentCount = count;
                batch = new List<SearchResultItem>(32);

                EnqueueBatch(flushBatch, currentCount);
            }
        }

        if (batch.Count > 0)
        {
            EnqueueBatch(batch, count);
        }

        updateCount(count);
    }

    private void EnqueueBatch(List<SearchResultItem> batch, long currentCount)
    {
        DispatcherQueue?.TryEnqueue(() =>
        {
            foreach (SearchResultItem item in batch)
            {
                _results.Add(item);
            }

            ResultCountText.Text = currentCount.ToString("N0", CultureInfo.CurrentCulture);
            EmptyMessage.Visibility = Visibility.Collapsed;
            ResultsList.Visibility = Visibility.Visible;
        });
    }

    private void ShowFailure(string message)
    {
        StatusText.Text = "Erreur";
        ResultsHintText.Text = "La recherche n'a pas pu aboutir.";
        EmptyMessage.Visibility = Visibility.Visible;
        ResultsList.Visibility = Visibility.Collapsed;
        EmptyIcon.Glyph = "\uE783";
        EmptyTitle.Text = "Une erreur est survenue";
        EmptyDescription.Text = message;
    }
}

public sealed record SearchResultItem(string FileName, string FullPath);