using CommandMiCorp;
using CommandMiCorp.Commands;

internal class Program
{
    static long co = 0;

    // Ancien mode console conservé, mais non lancé par l'interface WPF.
    private static async Task RunConsoleAsync(string[] args)
    {
        string path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] filterex = [".pdf", ".exe"];
        while(true)
        {
            Console.Write("Ecrit : ");
            var quest = Console.ReadLine();

            if (quest == null) continue;
            if (quest == "exit") break;

            Console.WriteLine($"Recherche de {quest} dans {path} : ");
            var t = DateTime.Now;
            co = 0;
            Console.WriteLine(DateTime.Now);
            await new ResearchCommand().StartSearch(path, quest, Show, new(null), 5);
            await Task.WhenAll(Shower);
            Shower = [];
            Console.WriteLine(DateTime.Now);
            Console.WriteLine(t-DateTime.Now);
            Console.WriteLine(co);
        }
    }

    public static IEnumerable<Task> Shower = [];

    public static async Task Show(string f)
    {
        Shower = Shower.Append(Taf(f));
    }

    private static async Task Taf(string f)
    {
        co++;
        Console.WriteLine(f);
    }

    public static async void ShowSync(IAsyncEnumerable<string> f)
    {
        await foreach(var p in f)
        {
            _ = Show(p);
        }
    }
}