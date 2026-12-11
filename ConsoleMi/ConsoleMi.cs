using System.IO;
using System.Net.Sockets;
using Newtonsoft.Json;
using ConsoleMi;
using ConsoleMi.Models;
namespace ConsoleMi.ConsoleMiCorps;

public class NavigationMi : ICommands
{
    Task ICommands.RunCommandAsync(CancellationToken token)
    {
        throw new NotImplementedException();
    }

    Task<object> ICommands.RunWaitCommandAsync(CancellationToken token)
    {
        throw new NotImplementedException();
    }

    void ICommands.RunCommand()
    {
        throw new NotImplementedException();
    }

    object ICommands.RunWaitCommand()
    {
        throw new NotImplementedException();
    }

    object ICommands.TryConevert(object result)
    {
        throw new NotImplementedException();
    }

    public static ICommands Take(params IEnumerable<object>? parameters)
    {
        return new NavigationMi();
    }
}
