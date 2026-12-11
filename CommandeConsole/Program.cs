using System.Diagnostics;
using CommandMiCorp;
using CommandMiCorp.Commands;

namespace CommandeConsole;

public static class Program
{
    private static int _isSearching;

    public static bool IsSearching => Volatile.Read(ref _isSearching) == 1;

    public static event Action<string, string>? SearchResultFound;
    public static event Action<string>? SearchCompleted;

    /// <summary>
    /// Lance une recherche. Les résultats sont affichés dans CMD et transmis à l'interface.
    /// </summary>
    public static async Task<bool> StartSearchAsync(string query)
    {
        if (Interlocked.Exchange(ref _isSearching, 1) == 1)
        {
            Console.WriteLine("Une recherche est déjà en cours. Attendez sa fin avant d'en lancer une autre.");
            SearchCompleted?.Invoke(query);
            return false;
        }

        try
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            long resultCount = 0;
            var stopwatch = Stopwatch.StartNew();

            Console.WriteLine();
            Console.WriteLine($"Recherche de \"{query}\" dans : {path}");
            Console.WriteLine($"Début : {DateTime.Now:HH:mm:ss}");
            Console.WriteLine(new string('-', 72));

            // Une instance neuve par recherche, car ResearchCommand conserve son état interne.
            var command = new ResearchCommand();

            await command.StartSearch(
                path,
                query,
                file =>
                {
                    Console.WriteLine(file);
                    Interlocked.Increment(ref resultCount);
                    SearchResultFound?.Invoke(query, file);
                    return Task.CompletedTask;
                },
                new FilterReach(null),
                5);

            stopwatch.Stop();

            Console.WriteLine(new string('-', 72));
            Console.WriteLine($"Recherche terminée : {resultCount} résultat(s)");
            Console.WriteLine($"Durée : {stopwatch.Elapsed}");
            Console.WriteLine($"Fin : {DateTime.Now:HH:mm:ss}");
            Console.WriteLine();

            return true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Erreur pendant la recherche : {ex}");
            return false;
        }
        finally
        {
            Volatile.Write(ref _isSearching, 0);
            SearchCompleted?.Invoke(query);
        }
    }
}