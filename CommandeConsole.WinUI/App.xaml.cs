using Microsoft.UI.Xaml;
using System;
using System.IO;

namespace CommandeConsole.WinUI;

public partial class App : Application
{
    private Window? _window;
    internal static ElementTheme StartupTheme { get; private set; } = ElementTheme.Dark;

    public App()
    {
        InitializeComponent();

        StartupTheme = ThemeSettings.Load();
        RequestedTheme = StartupTheme == ElementTheme.Dark
            ? ApplicationTheme.Dark
            : ApplicationTheme.Light;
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
            return File.Exists(SettingsPath) &&
                   File.ReadAllText(SettingsPath).Trim().Equals("light", StringComparison.OrdinalIgnoreCase)
                ? ElementTheme.Light
                : ElementTheme.Dark;
        }
        catch
        {
            return ElementTheme.Dark;
        }
    }

    public static void Save(ElementTheme theme)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, theme == ElementTheme.Dark ? "dark" : "light");
        }
        catch
        {
            // A failure to persist a preference must not prevent the app from running.
        }
    }
}