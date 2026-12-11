using System.Windows;
using System.Windows.Controls;

namespace CommandeConsole;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SearchInput.Focus();
    }

    private void SearchInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        Placeholder.Visibility = string.IsNullOrEmpty(SearchInput.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }
}