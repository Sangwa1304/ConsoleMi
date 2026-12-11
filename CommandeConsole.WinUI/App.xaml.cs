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
        "CommandeConsole",
        "settings.txt");

    public static ElementTheme Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return ElementTheme.Dark;
            }

            string content = File.ReadAllText(SettingsPath).Trim();
            return content.Equals("light", StringComparison.OrdinalIgnoreCase)
                ? ElementTheme.Light
                : ElementTheme.Dark;
        }
        catch (IOException)
        {
            return ElementTheme.Dark;
        }
        catch (UnauthorizedAccessException)
        {
            return ElementTheme.Dark;
        }
    }

    public static void Save(ElementTheme theme)
    {
        try
        {
            string? directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(SettingsPath, theme == ElementTheme.Dark ? "dark" : "light");
        }
        catch (IOException)
        {
            // Ne doit pas bloquer l'application si l'écriture échoue.
        }
        catch (UnauthorizedAccessException)
        {
            // Idem.
        }
    }
}