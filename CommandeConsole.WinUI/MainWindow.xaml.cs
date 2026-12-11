using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using Windows.System;

namespace CommandeConsole.WinUI;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        RootGrid.RequestedTheme = App.StartupTheme;
        ThemeSelector.SelectedIndex = App.StartupTheme == ElementTheme.Dark ? 1 : 0;
        LocationText.Text = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }

    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RootGrid is null || ThemeSelector.SelectedIndex < 0) return;

        RootGrid.RequestedTheme = ThemeSelector.SelectedIndex == 1
            ? ElementTheme.Dark
            : ElementTheme.Light;
        ThemeSettings.Save(RootGrid.RequestedTheme);
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e) => BeginSearch();

    private void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            BeginSearch();
            e.Handled = true;
        }
    }

    private void BeginSearch()
    {
        string query = SearchBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            SearchBox.Focus(FocusState.Programmatic);
            return;
        }

        StatusText.Text = "À connecter";
        EmptyState.Visibility = Visibility.Visible;
        // Le branchement au moteur ResearchCommand sera fait dans l'étape d'intégration.
    }
}