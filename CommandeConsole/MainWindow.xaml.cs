using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace CommandeConsole;

public partial class MainWindow : Window
{
    private const double MaxResultsPanelHeight = 320;
    private const double ResultItemHeight = 64;
    private const double ResultsPanelPadding = 16;
    private const double CollapsedWindowHeight = 96;
    private const double CompactWindowSize = 88;
    private const int ToggleHotKeyId = 0xB001;
    private const int WmHotKey = 0x0312;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkSpace = 0x20;

    private HwndSource? _windowSource;
    private bool _hotKeyRegistered;
    private bool _isCompact;
    private bool _isAdjustingPosition;
    private double _expandedWidth;
    private double _expandedHeight;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public ObservableCollection<SearchResultItem> SearchResults { get; } = [];

    private bool _resultsPanelExpanded;
    private bool _showResultsForSubmittedQuery;
    private string? _submittedQuery;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        Width = Math.Min(760, Math.Max(360, SystemParameters.WorkArea.Width * 0.58));
        _expandedWidth = Width;
        _expandedHeight = Height;
        Program.SearchResultFound += OnSearchResultFound;
        Program.SearchCompleted += OnSearchCompleted;

        SourceInitialized += MainWindow_SourceInitialized;
        LocationChanged += (_, _) => KeepWindowOnScreen();
        SizeChanged += (_, _) => KeepWindowOnScreen();
        Deactivated += Window_Deactivated;
        Closing += Window_Closing;
        Loaded += (_, _) =>
        {
            // La fenêtre reste visible au lancement : le raccourci sert ensuite
            // à la masquer ou à la rappeler depuis n'importe quelle application.
            SearchInput.Focus();
            Keyboard.Focus(SearchInput);
        };
        Closed += (_, _) =>
        {
            if (_hotKeyRegistered)
                UnregisterHotKey(new WindowInteropHelper(this).Handle, ToggleHotKeyId);

            _windowSource?.RemoveHook(WindowMessageHook);
            Program.SearchResultFound -= OnSearchResultFound;
            Program.SearchCompleted -= OnSearchCompleted;
        };
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        _windowSource = HwndSource.FromHwnd(handle);
        _windowSource?.AddHook(WindowMessageHook);

        _hotKeyRegistered = RegisterHotKey(handle, ToggleHotKeyId, ModControl | ModShift | ModNoRepeat, VkSpace);
    }

    private IntPtr WindowMessageHook(
        IntPtr hwnd,
        int message,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (message == WmHotKey && wParam.ToInt32() == ToggleHotKeyId)
        {
            ToggleWindowVisibility();
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void ToggleWindowVisibility()
    {
        if (!IsVisible)
        {
            Show();

            if (_isCompact)
                RestoreExpandedMode();
            else
                Activate();

            SearchInput.Focus();
            Keyboard.Focus(SearchInput);
            return;
        }

        if (_isCompact)
            RestoreExpandedMode();
        else
            EnterCompactMode();
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        EnterCompactMode();
    }

    private void KeepWindowOnScreen()
    {
        if (_isAdjustingPosition || !IsVisible || double.IsNaN(Left) || double.IsNaN(Top))
            return;

        // WorkArea exclut la barre des tâches et les barres d'outils du bureau.
        // On conserve ainsi toute la fenêtre dans la zone réellement disponible.
        Rect workArea = SystemParameters.WorkArea;
        double maxLeft = workArea.Right - ActualWidth;
        double maxTop = workArea.Bottom - ActualHeight;

        double correctedLeft = ActualWidth >= workArea.Width
            ? workArea.Left
            : Math.Clamp(Left, workArea.Left, maxLeft);
        double correctedTop = ActualHeight >= workArea.Height
            ? workArea.Top
            : Math.Clamp(Top, workArea.Top, maxTop);

        if (Math.Abs(correctedLeft - Left) < 0.5 && Math.Abs(correctedTop - Top) < 0.5)
            return;

        _isAdjustingPosition = true;
        try
        {
            Left = correctedLeft;
            Top = correctedTop;
        }
        finally
        {
            _isAdjustingPosition = false;
        }
    }

    private void EnterCompactMode()
    {
        if (_isCompact)
            return;

        _expandedWidth = Width;
        _expandedHeight = Height;

        _isCompact = true;
        WindowContent.Visibility = Visibility.Collapsed;
        CompactBubble.Visibility = Visibility.Visible;

        Left += (_expandedWidth - CompactWindowSize) / 2;
        Top += (_expandedHeight - CompactWindowSize) / 2;
        Width = CompactWindowSize;
        Height = CompactWindowSize;
    }

    private void RestoreExpandedMode()
    {
        if (!_isCompact)
            return;

        Left -= (_expandedWidth - CompactWindowSize) / 2;
        Top -= (_expandedHeight - CompactWindowSize) / 2;
        Width = _expandedWidth;
        Height = _expandedHeight;

        CompactBubble.Visibility = Visibility.Collapsed;
        WindowContent.Visibility = Visibility.Visible;
        _isCompact = false;

        Activate();
        SearchInput.Focus();
        Keyboard.Focus(SearchInput);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;

        e.Handled = true;
        EnterCompactMode();
    }

    private void CompactBubble_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount >= 2)
        {
            e.Handled = true;
            RestoreExpandedMode();
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // Le déplacement peut être interrompu avant le relâchement du bouton.
        }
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

    private void CloseMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // La fermeture de l'interface ne termine pas le processus :
        // le raccourci global reste enregistré pour la rappeler.
        e.Cancel = true;
        Hide();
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