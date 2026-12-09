using System.IO;
using System.Net.Sockets;
using Newtonsoft.Json;
using ConsoleMi;
using ConsoleMi.Models;
namespace ConsoleMi.ConsoleMiCorps;

public class NavigationMi
{
    private static Action<Task<Exception>>? DirectExceptionAction = null;
    private string FolderActuel { get; set; } = Infomations.FoldersUser.Home;

    public string ActuFolder { get => FolderActuel; set
        {
            if(ValidFolder(value))
                _ = SyncInAsync(FolderActuel);
        }
    }
    private string GetString() => "Mi " + ActuFolder + " : ";
    public string Marquage { get => GetString(); }
    internal NavigationMi()
    {
        string folderActuel = SyncOutAsync().GetAwaiter().GetResult();
        ValidFolder(folderActuel);
    }

    private bool ValidFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            FolderActuel = folder;
            return true;
        }
        else FolderActuel??= Infomations.FoldersUser.Home;
        return false;
    }
    static async Task<string> SyncOutAsync()
    {
        string jsonPath = Path.Combine(AppContext.BaseDirectory, "pathActuel.json");
        if (File.Exists(jsonPath))
        {
            string json = File.ReadAllText(jsonPath);
            try
            {
                var folder = JsonConvert.DeserializeObject<FolderMi>(json);
                if (folder == null || string.IsNullOrWhiteSpace(folder.Folder))
                    return "";
                else
                    return folder.Folder;
            }
            catch (Exception e)
            {
                await DirectExceptionAction?.Invoke(e);
                return " ";
            }

        }
        return "";
    }

    static async Task SyncInAsync(string folderpath)
    {
        FolderMi folder = new(folderpath);
        var json = JsonConvert.SerializeObject(folder);
        string jsonPath = Path.Combine(AppContext.BaseDirectory, "pathActuel.json");
        await File.WriteAllTextAsync(jsonPath, json);
    }
}
