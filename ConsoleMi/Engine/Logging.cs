using System.Diagnostics;
using ConsoleMi.Corp.Models;

namespace ConsoleMi.Engine;

public class LoggingEngine
{
    public string pathLogging { get; private set; }
    private string Pathpath { get => Path.Combine(AppContext.BaseDirectory, pathLogging); }
    public LoggingEngine(string path = "Logging.txt")
    {
        if (Path.Exists(path))
        {
            if (Path.GetExtension(path) == ".txt")
            {
                pathLogging = path;
            }
            else
            {
                throw new IOException ("le fichier doit etre un fichier text.");
                
            }
        }
        else
        {
            if (path.Trim().EndsWith(".txt"))
            {
                File.Create(path);
                pathLogging = path;
            }
            else
            {
                throw new IOException ("le fichier n'existe pas.");
                
            }
        }
    }
    private bool Change(string path) // experimentale methode
    {
        if (path.EndsWith(".txt"))
        {
            if (Path.Exists(path))
            {
                return false;
            }
            else
            {
                FileMi.RenameFile(Pathpath, Path.Combine(AppContext.BaseDirectory, path));
                return true;
            }
        }
        else
            return false;
    }

    private async Task WriteLog(string text)
    {
        await File.AppendAllTextAsync(pathLogging, text);
        Debug.WriteLine(text);
    }
    public async void WriteError(Exception e)
    {
        string toWrite = $"{DateTime.Now}, [Error ] : {e.Message},{e.Source}";
        await WriteLog(toWrite);
    }
    public async void WriteInfo(string message, string source)
    {
        string toWrite = $"{DateTime.Now}, [Info ] : {message}";
        await WriteLog(toWrite);
    }
    public async void WriteWarning(string message, string source)
    {
        string toWrite = $"{DateTime.Now}, [Warning ] : {message}, {source}";
        await WriteLog(toWrite);
    }
}