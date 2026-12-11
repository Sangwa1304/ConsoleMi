using System.Collections.Concurrent;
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

    private static async Task<long> ConsumeResultsAsync(
        string query,
        IAsyncEnumerable<string> results)
    {
        long count = 0;

        await foreach (string file in results.ConfigureAwait(false))
        {
            
            _=InformeFast(query, file);
            count++;
        }

        return count;
    }

    private async static Task InformeFast(string query, string file)
    {
        Console.WriteLine(file);
        SearchResultFound?.Invoke(query, file);
    }

    /// <summary>
    /// Lance la recherche et consomme chaque flux sur un worker indépendant.
    /// Le callback de ResearchCommand ne fait que planifier le consommateur puis retourne.
    /// </summary>
    public static async Task<bool> StartSearchAsync(string query)
    {
        if (Interlocked.CompareExchange(ref _isSearching, 1, 0) != 0)
        {
            Console.WriteLine("Une recherche est déjà en cours. Attendez sa fin avant d'en lancer une autre.");
            return false;
        }

        try
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var consumers = new ConcurrentBag<Task<long>>();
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
                results => consumers.Add(Task.Run(() => ConsumeResultsAsync(query, results))),
                new FilterReach(null),
                5);

            long[] workerCounts = await Task.WhenAll(consumers);
            long resultCount = workerCounts.Sum();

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