using CommandMiCorp;
using CommandMiCorp.Commands;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using Windows.Graphics;
using Windows.System;

namespace CommandeConsole.WinUI;

public sealed partial class MainWindow : Window
{
    private const int InitialWindowHeight = 96;
    private const int WindowMargin = 12;
    private const int MaxResultsPanelHeight = 320;
    private const int ResultItemHeight = 64;
    private const int ResultsPanelPadding = 16;

    private readonly ObservableCollection<SearchResultItem> _results = [];
    private readonly AppWindow _appWindow;
    private bool _isSearching;
    private bool _resultsPanelExpanded;

    public MainWindow()
    {
        InitializeComponent();

        RootGrid.RequestedTheme = App.StartupTheme;
        ThemeSelector.SelectedIndex = App.StartupTheme == ElementTheme.Dark ? 1 : 0;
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
        if (RootGrid is null || ThemeSelector.SelectedIndex < 0)
        {
            return;
        }

        RootGrid.RequestedTheme = ThemeSelector.SelectedIndex == 1
            ? ElementTheme.Dark
            : ElementTheme.Light;
        ThemeSettings.Save(RootGrid.RequestedTheme);
    }

    private void MinimizeMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _appWindow.Presenter = OverlappedPresenter.Create();
        if (_appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.SetBorderAndTitleBar(false, false);
        }
        _appWindow.Hide();
        // The system taskbar can still restore the window when minimized through its HWND.
        MinimizeWindow();
    }

    private void MinimizeWindow()
    {
        IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        _ = ShowWindow(hwnd, 6);
    }

    private void CloseMenuItem_Click(object sender, RoutedEventArgs e) => Close();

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
        if (_isSearching || string.IsNullOrWhiteSpace(query))
        {
            SearchInput.Focus(FocusState.Programmatic);
            return;
        }

        string searchRoot = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(searchRoot) || !Directory.Exists(searchRoot))
        {
            return;
        }

        _isSearching = true;
        SearchInput.IsEnabled = false;
        LoadingIndicator.IsActive = true;
        LoadingIndicator.Visibility = Visibility.Visible;
        _results.Clear();
        CollapseResultsPanel();

        try
        {
            var engine = new ResearchCommand();
            var consumerTaskSource = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);

            await engine.StartSearch(
                searchRoot,
                query,
                results => consumerTaskSource.TrySetResult(ConsumeResultsAsync(results)),
                new FilterReach((string[]?)null),
                countConsomator: 1);

            if (consumerTaskSource.Task.IsCompleted)
            {
                await await consumerTaskSource.Task;
            }
        }
        catch
        {
            // La barre de recherche reste utilisable même si un dossier est inaccessible.
        }
        finally
        {
            _isSearching = false;
            SearchInput.IsEnabled = true;
            LoadingIndicator.IsActive = false;
            LoadingIndicator.Visibility = Visibility.Collapsed;
            SearchInput.Focus(FocusState.Programmatic);
        }
    }

    private async Task ConsumeResultsAsync(IAsyncEnumerable<string> results)
    {
        var batch = new List<SearchResultItem>(32);

        await foreach (string fullPath in results.ConfigureAwait(false))
        {
            batch.Add(new SearchResultItem(Path.GetFileName(fullPath), fullPath));
            if (batch.Count >= 32)
            {
                EnqueueBatch(batch);
                batch = new List<SearchResultItem>(32);
            }
        }

        if (batch.Count > 0)
        {
            EnqueueBatch(batch);
        }
    }

    private void EnqueueBatch(List<SearchResultItem> batch)
    {
        DispatcherQueue?.TryEnqueue(() =>
        {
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

        bool firstExpansion = !_resultsPanelExpanded;
        _resultsPanelExpanded = true;
        ResultsPanel.Visibility = Visibility.Visible;

        if (firstExpansion)
        {
            ResultsPanel.Height = 0;
            ResultsPanel.Opacity = 0;
            ResultsPanel.Height = panelHeight;
            ResultsPanel.Opacity = 1;
            _appWindow.Resize(new SizeInt32(_appWindow.Size.Width, InitialWindowHeight + panelHeight + 8));
            return;
        }

        ResultsPanel.Height = panelHeight;
        _appWindow.Resize(new SizeInt32(_appWindow.Size.Width, InitialWindowHeight + panelHeight + 8));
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

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}

public sealed record SearchResultItem(string FileName, string FullPath);
