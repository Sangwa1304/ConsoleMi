using CommandMiCorp;
using CommandMiCorp.Commands;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics;
using Windows.System;

namespace CommandeConsole.WinUI;

public partial class MainWindow : Window
{
    private const int InitialWindowHeight = 96;
    private const int MaxResultsPanelHeight = 320;
    private const int ResultItemHeight = 64;
    private const int ResultsPanelPadding = 16;
    private const int PanelSpacing = 8;
    private const int ShowMinimize = 6;

    private readonly ObservableCollection<SearchResultItem> _results = [];
    private readonly AppWindow _appWindow;
    private readonly object _searchLock = new();

    private CancellationTokenSource? _searchCts;
    private bool _isInitializingTheme = true;
    private bool _resultsPanelExpanded;
    private string? _submittedQuery;

    public MainWindow()
    {
        InitializeComponent();

        RootGrid.RequestedTheme = App.StartupTheme;
        ThemeSelector.SelectedIndex = App.StartupTheme == ElementTheme.Dark ? 1 : 0;
        _isInitializingTheme = false;

        ResultsList.ItemsSource = _results;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(SearchBar);

        _appWindow = AppWindow;
        OverlappedPresenter presenter = OverlappedPresenter.Create();
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.SetBorderAndTitleBar(false, false);
        _appWindow.SetPresenter(presenter);

        int width = Math.Clamp(
            (int)(DisplayArea.Primary.WorkArea.Width * 0.58),
            360,
            760);

        _appWindow.Resize(new SizeInt32(width, InitialWindowHeight));
        CenterWindow(width, InitialWindowHeight);
        Closed += OnWindowClosed;
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        CancelActiveSearch();
    }

    private void CancelActiveSearch()
    {
        lock (_searchLock)
        {
            if (_searchCts is null)
            {
                return;
            }

            _searchCts.Cancel();
            _searchCts.Dispose();
            _searchCts = null;
        }
    }

    private void CenterWindow(int width, int height)
    {
        DisplayArea display = DisplayArea.GetFromWindowId(_appWindow.Id, DisplayAreaFallback.Primary);
        RectInt32 workArea = display.WorkArea;

        _appWindow.Move(new PointInt32(
            workArea.X + Math.Max(0, (workArea.Width - width) / 2),
            workArea.Y + Math.Max(0, (workArea.Height - height) / 2)));
    }

    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingTheme || RootGrid is null || ThemeSelector.SelectedIndex < 0)
        {
            return;
        }

        ElementTheme selectedTheme = ThemeSelector.SelectedIndex == 1
            ? ElementTheme.Dark
            : ElementTheme.Light;

        RootGrid.RequestedTheme = selectedTheme;
        ThemeSettings.Save(selectedTheme);
    }

    private void MinimizeMenuItem_Click(object sender, RoutedEventArgs e)
    {
        MinimizeWindow();
    }

    private void MinimizeWindow()
    {
        IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        _ = ShowWindow(hwnd, ShowMinimize);
    }

    private void CloseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void SearchInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        string currentText = SearchInput.Text.Trim();
        if (_submittedQuery is not null &&
            !string.Equals(currentText, _submittedQuery, StringComparison.Ordinal))
        {
            CancelActiveSearch();
            _submittedQuery = null;
            _results.Clear();
            CollapseResultsPanel();
        }
    }

    private void SearchInput_KeyDown(object sender, KeyRoutedEventArgs e)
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
        string query = SearchInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            SearchInput.Focus(FocusState.Programmatic);
            return;
        }

        string searchRoot = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(searchRoot) || !Directory.Exists(searchRoot))
        {
            return;
        }

        CancelActiveSearch();
        var cts = new CancellationTokenSource();
        lock (_searchLock)
        {
            _searchCts = cts;
        }

        _submittedQuery = query;
        SetSearchUiState(isSearching: true);
        _results.Clear();
        CollapseResultsPanel();

        try
        {
            var engine = new ResearchCommand();
            var consumerTaskSource = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);

            Task searchTask = engine.StartSearch(
                searchRoot,
                query,
                results =>
                {
                    Task consumeTask = ConsumeResultsAsync(results, cts.Token);
                    consumerTaskSource.TrySetResult(consumeTask);
                },
                new FilterReach((string[]?)null),
                countConsomator: 1);

            Task completedOrConsumer = await Task.WhenAny(searchTask, consumerTaskSource.Task).ConfigureAwait(true);

            if (completedOrConsumer == consumerTaskSource.Task)
            {
                Task consumeTask = await consumerTaskSource.Task.ConfigureAwait(true);
                await Task.WhenAll(searchTask, consumeTask).ConfigureAwait(true);
            }
            else
            {
                await searchTask.ConfigureAwait(true);
                if (consumerTaskSource.Task.IsCompleted)
                {
                    await (await consumerTaskSource.Task.ConfigureAwait(true)).ConfigureAwait(true);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Recherche annulée par l'utilisateur ou la fermeture de la fenêtre.
        }
        catch
        {
            // La barre de recherche reste utilisable même si un dossier est inaccessible.
        }
        finally
        {
            lock (_searchLock)
            {
                if (ReferenceEquals(_searchCts, cts))
                {
                    _searchCts.Dispose();
                    _searchCts = null;
                }
            }

            SetSearchUiState(isSearching: false);
            SearchInput.Focus(FocusState.Programmatic);
        }
    }

    private void SetSearchUiState(bool isSearching)
    {
        SearchInput.IsEnabled = !isSearching;
        LoadingIndicator.IsActive = isSearching;
        LoadingIndicator.Visibility = isSearching ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task ConsumeResultsAsync(IAsyncEnumerable<string> results, CancellationToken cancellationToken)
    {
        var batch = new List<SearchResultItem>(32);

        await foreach (string fullPath in results.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string fileName = Path.GetFileName(fullPath);
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = fullPath;
            }

            batch.Add(new SearchResultItem(fileName, fullPath));

            if (batch.Count >= 32)
            {
                EnqueueBatch(batch, cancellationToken);
                batch = new List<SearchResultItem>(32);
            }
        }

        if (batch.Count > 0 && !cancellationToken.IsCancellationRequested)
        {
            EnqueueBatch(batch, cancellationToken);
        }
    }

    private void EnqueueBatch(List<SearchResultItem> batch, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        DispatcherQueue?.TryEnqueue(() =>
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            foreach (SearchResultItem item in batch)
            {
                _results.Add(item);
            }

            UpdateResultsPanelSize();
        });
    }

    private void UpdateResultsPanelSize()
    {
        int panelHeight = Math.Min(
            MaxResultsPanelHeight,
            _results.Count * ResultItemHeight + ResultsPanelPadding);

        _resultsPanelExpanded = true;
        ResultsPanel.Visibility = Visibility.Visible;
        ResultsPanel.Opacity = 1;
        ResultsPanel.Height = panelHeight;

        _appWindow.Resize(new SizeInt32(
            _appWindow.Size.Width,
            InitialWindowHeight + panelHeight + PanelSpacing));
    }

    private void CollapseResultsPanel()
    {
        if (!_resultsPanelExpanded)
        {
            return;
        }

        _resultsPanelExpanded = false;
        ResultsPanel.Height = 0;
        ResultsPanel.Opacity = 0;
        ResultsPanel.Visibility = Visibility.Collapsed;
        _appWindow.Resize(new SizeInt32(_appWindow.Size.Width, InitialWindowHeight));
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(IntPtr hWnd, int nCmdShow);
}

public sealed record SearchResultItem(string FileName, string FullPath);