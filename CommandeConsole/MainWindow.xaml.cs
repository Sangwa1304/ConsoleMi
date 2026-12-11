using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CommandeConsole;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // La largeur suit la résolution disponible, dans une plage confortable.
        Width = Math.Min(760, Math.Max(360, SystemParameters.WorkArea.Width * 0.58));

        Loaded += (_, _) => SearchInput.Focus();
    }

    private void SearchBar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Le champ reste entièrement utilisable pour cliquer, sélectionner et saisir.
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

    private async void SearchInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;

        string query = SearchInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(query))
            return;

        // On conserve la requête avant de vider le champ.
        SearchInput.Clear();
        SearchInput.Focus();

        await Program.StartSearchAsync(query);
    }
}