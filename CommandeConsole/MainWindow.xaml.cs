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
    private bool _showResultsForSubmittedQuery;
    private string? _submittedQuery;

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

        // Dès que le texte diffère de la dernière requête validée, ses résultats
        // deviennent obsolètes. La recherche ne repartira qu'au prochain Enter.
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
        Dispatcher.Invoke(() =>
        {
            // Ignore les résultats d'une ancienne recherche si l'utilisateur a
            // modifié le texte ou validé une autre requête entre-temps.
            if (!_showResultsForSubmittedQuery ||
                !string.Equals(query, _submittedQuery, StringComparison.Ordinal))
            {
                return;
            }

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

        // Le texte reste dans la barre. Enter valide cette version de la requête.
        _submittedQuery = query;
        _showResultsForSubmittedQuery = true;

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