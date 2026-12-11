using System.Diagnostics;
using ConsoleMi.ConsoleMiCorps;
class ProgramMi
{
    private static ICommands NavigationMiCommand = NavigationMi.Take();
    public static void Main(string[] args)
    {
        try
        {
            Console.Title = "ConsoleMi";
            Console.Clear();
            Console.ResetColor();
        }
        catch (Exception e)
        {
            
        }

        while(true)
        {
            try
            {
                var shell = Console.ReadLine();
            }
            catch (KeyNotFoundException)
            {
            }
        }
    }
}
