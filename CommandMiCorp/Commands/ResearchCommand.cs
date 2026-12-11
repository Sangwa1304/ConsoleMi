using System.Collections.Concurrent;
using static System.Net.WebRequestMethods;

namespace CommandMiCorp.Commands;
// cette classe connait une optimisation importante avec un record de :
//un temps record de 00:00:00.7028860
//et un resultat de 1106 fichiers trouver avec pour dossier d'origine C:/user/.../
public class ResearchCommand 
{
    readonly EnumerableSync<IEnumerable<string>> Collection = [];
    readonly string[] PaternStart = ["."];
    readonly string[] PaternContains =["AppData"];
    Task? Tak = null;

    private async IAsyncEnumerable<string> Research(string path, string context, FilterReach filter)
    {
        WhenAction = [];
        Tak = null;
        if (Path.Exists(path))
        {
            string target = Directory.Exists(path) ? path :
                Path.GetDirectoryName(path) ?? throw new ArgumentException(null, nameof(path));
            Tak ??= Task.Run(async ()=>
            {
                Reaserch(target, context);
                while(true)
                {
                    var f = WhenAction.Count;
                    await Task.Delay(100);
                    if (f == WhenAction.Count) break;
                }
                await Task.WhenAll(WhenAction);
                Collection.CompleteAdding();
            });
            await foreach (var d in Collection)
            {
                await foreach (var file in filter.Filter(d))
                {
                    yield return file;
                }
            }
        }
    }
    /// <summary>
    /// Recherche avec retour en mode persistant, liberer la fonction "consomator" 
    /// pour n'est pas friser la recherche.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="context"></param>
    /// <param name="consomator"></param>
    /// <param name="countConsomator"></param>
    /// <param name="filterExtention"></param>
    /// <returns></returns>
    public async Task StartSearch(string path,string context, Action<IAsyncEnumerable<string>> consomator, FilterReach filter, int countConsomator = 4)
    {
        
        ConcurrentBag<Task> span = [];
        for (int i = 0; i < countConsomator; i++)
        {
            span.Add(Search(path, context, filter, consomator));
            await Task.Delay(2);
        }
        await Task.WhenAll(span);
    }
    /// <summary>
    /// Recherche avec retour en mode detacher, 
    /// la fonction "consomator" est ignore, alors eviter des longs traitement dans cette fonction.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="context"></param>
    /// <param name="consomator"></param>
    /// <param name="countConsomator"></param>
    /// <param name="filterExtention"></param>
    /// <returns></returns>
    public async Task StartSearch(string path, string context, Func<string,Task> consomator, FilterReach filter, int countConsomator = 4)
    {
        ConcurrentBag<Task> span = [];
        for (int i = 0; i < countConsomator; i++)
        {
            span.Add(Search(path, context, filter, consomator));
            await Task.Delay(2);
        }
        await Task.WhenAll(span);
    }
    private async Task Search(string path,string context, FilterReach filter, Action<IAsyncEnumerable<string>> consomator)
    {
        await Task.Delay(1);
        consomator.Invoke(Research(path,context, filter));
    }
    private async Task Search(string path, string context, FilterReach filter, Func<string, Task> consomator)
    {
        await Task.Delay(1);
       await foreach( var p in Research(path, context, filter))
        {
            _=consomator.Invoke(p);
        }
    }
    public ConcurrentBag<Task> WhenAction = [];
    async void Reaserch(string path, string context, int profondeur = 0)
    {
        try
        {
            Collection.Add(Directory.EnumerateFiles(path, $"*{context}*",SearchOption.TopDirectoryOnly));
            await Task.Delay(1);
            if (profondeur > 9)
            {
                return;
            }
            foreach (var dir in Directory.EnumerateDirectories(path))
            {
                if (PaternStart.Any(p => Path.GetFileName(dir).StartsWith(p))) continue;
                else if (PaternContains.Any(p => dir.Contains(p, StringComparison.CurrentCultureIgnoreCase))) continue;
                WhenAction.Add(RelanceReaserch(dir, context, profondeur + 1));
                
            }
        }
        catch (Exception)
        {
            return;
        }
    }
    private async Task RelanceReaserch(string dir, string context,  int profondeur)
    {
        Reaserch(dir, context, profondeur + 1);
    }
}
