using Microsoft.UI.Xaml;
using System.IO;

namespace CommandeConsole.WinUI;

public partial class App : Application
{
    private Window? _window;
    internal static ElementTheme StartupTheme { get; private set; } = ElementTheme.Default;

    public App()
    {
        StartupTheme = ThemeSettings.Load();
        RequestedTheme = StartupTheme switch
        {
            ElementTheme.Light => ApplicationTheme.Light,
            ElementTheme.Dark => ApplicationTheme.Dark,
            _ => ApplicationTheme.Light
        };

        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();
    }
}

internal static class ThemeSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CommandeConsole", "settings.txt");

    public static ElementTheme Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return ElementTheme.Default;
            return File.ReadAllText(SettingsPath).Trim().ToLowerInvariant() switch
            {
                "light" => ElementTheme.Light,
                "dark" => ElementTheme.Dark,
                _ => ElementTheme.Default
            };
        }
        catch
        {
            return ElementTheme.Default;
        }
    }

    public static void Save(ElementTheme theme)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, theme switch
            {
                ElementTheme.Light => "light",
                ElementTheme.Dark => "dark",
                _ => "system"
            });
        }
        catch
        {
            // A failure to persist a preference must not prevent the app from running.
        }
    }
}