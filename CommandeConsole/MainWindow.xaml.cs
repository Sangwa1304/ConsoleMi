using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace CommandeConsole;

public partial class MainWindow : Window
{
    private const double MaxResultsPanelHeight = 320;
    private const double ResultItemHeight = 64;
    private const double ResultsPanelPadding = 16;
    private const double CollapsedWindowHeight = 96;

    public ObservableCollection<SearchResultItem> SearchResults { get; } = [];

    private bool _resultsPanelExpanded;
    private bool _showResultsForSubmittedQuery;
    private string? _submittedQuery;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        Width = Math.Min(760, Math.Max(360, SystemParameters.WorkArea.Width * 0.58));
        Program.SearchResultFound += OnSearchResultFound;
        Program.SearchCompleted += OnSearchCompleted;

        Loaded += (_, _) => SearchInput.Focus();
        Closed += (_, _) =>
        {
            Program.SearchResultFound -= OnSearchResultFound;
            Program.SearchCompleted -= OnSearchCompleted;
        };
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

        if (!string.Equals(SearchInput.Text.Trim(), _submittedQuery, StringComparison.Ordinal))
        {
            _showResultsForSubmittedQuery = false;

            if (SearchResults.Count > 0 || _resultsPanelExpanded)
            {
                SearchResults.Clear();
                CollapseResultsPanel();
            }
        }
    }

    private void OnSearchResultFound(string query, string fullPath)
    {
        // BeginInvoke place simplement la mise à jour dans la file du Dispatcher.
        // Le worker de recherche repart immédiatement sans attendre le rendu WPF.
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
            return;

        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (!_showResultsForSubmittedQuery ||
                !string.Equals(query, _submittedQuery, StringComparison.Ordinal))
            {
                return;
            }

            SearchResults.Add(new SearchResultItem(Path.GetFileName(fullPath), fullPath));
            UpdateResultsPanelSize();
        }));
    }

    private void UpdateResultsPanelSize()
    {
        double targetPanelHeight = Math.Min(
            MaxResultsPanelHeight,
            SearchResults.Count * ResultItemHeight + ResultsPanelPadding);

        bool isFirstExpansion = !_resultsPanelExpanded;
        _resultsPanelExpanded = true;
        ResultsPanel.Visibility = Visibility.Visible;

        if (isFirstExpansion)
        {
            ResultsPanel.BeginAnimation(HeightProperty, new DoubleAnimation
            {
                To = targetPanelHeight,
                Duration = TimeSpan.FromMilliseconds(220),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });

            BeginAnimation(HeightProperty, new DoubleAnimation
            {
                To = CollapsedWindowHeight + targetPanelHeight + 8,
                Duration = TimeSpan.FromMilliseconds(220),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });

            ResultsPanel.BeginAnimation(
                OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)));
            return;
        }

        // Ne redémarre pas une animation à chaque fichier : cela empêchait le
        // panneau de suivre un flux de résultats rapide.
        ResultsPanel.BeginAnimation(HeightProperty, null);
        BeginAnimation(HeightProperty, null);
        ResultsPanel.Height = targetPanelHeight;
        Height = CollapsedWindowHeight + targetPanelHeight + 8;
    }

    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;

        if (isLoading)
        {
            LoadingRotation.BeginAnimation(
                System.Windows.Media.RotateTransform.AngleProperty,
                new DoubleAnimation
                {
                    From = 0,
                    To = 360,
                    Duration = TimeSpan.FromMilliseconds(900),
                    RepeatBehavior = RepeatBehavior.Forever
                });
        }
        else
        {
            LoadingRotation.BeginAnimation(
                System.Windows.Media.RotateTransform.AngleProperty,
                null);
            LoadingRotation.Angle = 0;
        }
    }

    private void OnSearchCompleted(string query)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
            return;

        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (!string.Equals(query, _submittedQuery, StringComparison.Ordinal))
                return;

            SetLoading(false);

            if (SearchResults.Count == 0)
                CollapseResultsPanel();
        }));
    }

    private async void SearchInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        string query = SearchInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(query))
            return;

        if (Program.IsSearching)
            return;

        _submittedQuery = query;
        _showResultsForSubmittedQuery = true;

        SearchResults.Clear();
        CollapseResultsPanel();
        SetLoading(true);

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