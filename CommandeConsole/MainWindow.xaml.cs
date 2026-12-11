using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace CommandeConsole;

public partial class MainWindow : Window
{
    private const double ResultsPanelHeight = 320;
    private const double CollapsedWindowHeight = 96;
    private const double ExpandedWindowHeight = CollapsedWindowHeight + ResultsPanelHeight + 8;

    public ObservableCollection<SearchResultItem> SearchResults { get; } = [];

    private bool _resultsPanelExpanded;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        Width = Math.Min(760, Math.Max(360, SystemParameters.WorkArea.Width * 0.58));
        Program.SearchResultFound += OnSearchResultFound;

        Loaded += (_, _) => SearchInput.Focus();
        Closed += (_, _) => Program.SearchResultFound -= OnSearchResultFound;
    }

    private void SearchBar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (SearchInput.IsMouseOver)
            return;

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // Le bouton gauche peut avoir été relâché avant le début du déplacement.
        }
    }

    private void MinimizeMenuItem_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void SearchInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        Placeholder.Visibility = string.IsNullOrEmpty(SearchInput.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void OnSearchResultFound(string fullPath)
    {
        Dispatcher.Invoke(() =>
        {
            SearchResults.Add(new SearchResultItem(
                Path.GetFileName(fullPath),
                fullPath));

            if (!_resultsPanelExpanded)
                ExpandResultsPanel();
        });
    }

    private void ExpandResultsPanel()
    {
        _resultsPanelExpanded = true;
        ResultsPanel.Visibility = Visibility.Visible;

        var panelAnimation = new DoubleAnimation
        {
            From = 0,
            To = ResultsPanelHeight,
            Duration = TimeSpan.FromMilliseconds(260),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        var opacityAnimation = new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(190)
        };

        var windowAnimation = new DoubleAnimation
        {
            From = CollapsedWindowHeight,
            To = ExpandedWindowHeight,
            Duration = TimeSpan.FromMilliseconds(260),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        ResultsPanel.BeginAnimation(HeightProperty, panelAnimation);
        ResultsPanel.BeginAnimation(OpacityProperty, opacityAnimation);
        BeginAnimation(HeightProperty, windowAnimation);
    }

    private async void SearchInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        string query = SearchInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(query))
            return;

        SearchInput.Clear();
        SearchInput.Focus();

        SearchResults.Clear();
        CollapseResultsPanel();

        await Program.StartSearchAsync(query);
    }

    private void CollapseResultsPanel()
    {
        if (!_resultsPanelExpanded)
            return;

        _resultsPanelExpanded = false;

        var panelAnimation = new DoubleAnimation
        {
            To = 0,
            Duration = TimeSpan.FromMilliseconds(180),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        panelAnimation.Completed += (_, _) =>
        {
            if (!_resultsPanelExpanded)
                ResultsPanel.Visibility = Visibility.Collapsed;
        };

        ResultsPanel.BeginAnimation(HeightProperty, panelAnimation);
        ResultsPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(130)));
        BeginAnimation(HeightProperty, new DoubleAnimation(CollapsedWindowHeight, TimeSpan.FromMilliseconds(180)));
    }
}

public sealed record SearchResultItem(string FileName, string FullPath);