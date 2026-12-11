public  interface ICommands
{
    public Task RunCommandAsync(CancellationToken token);
    public Task<object> RunWaitCommandAsync(CancellationToken token);
    public void RunCommand();
    public object RunWaitCommand();
    public object TryConevert(object result);
    public static abstract ICommands Take(params IEnumerable<object>? parameters);

}