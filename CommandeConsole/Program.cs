using CommandMiCorp;

internal class Program
{
    static long co = 0;
    private static async Task Main(string[] args)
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
            await new ResearchCommand().StartSearch(path, quest, Show, new(null), 5);
            Console.WriteLine(t-DateTime.Now);
            Console.WriteLine(co);
        }
    }
    
    public async static Task Show(string f) {
        co++; 
        //Console.WriteLine(f);
              }
    public async static void ShowSync(IAsyncEnumerable<string> f)
    {
        await foreach(var p in f)
        {
            
            _ = Show(p);
        }
    }

}
