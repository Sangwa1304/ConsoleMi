using System.Collections;

namespace CommandMiCorp;

public class EnumerableSync<T> :IAsyncEnumerable<T>, IEnumerable<T>
{
    readonly List<T> Collection = [];
    bool _IsCompleted = false;
    bool IsCompleted {get => _IsCompleted; set
    {
        if(value && !IsCompleted)
            {
                _IsCompleted = true;
            }
    }}
    public void Add(T item)
    {
        if(IsCompleted) throw new Exception();
        Collection.Add(item);
    }
    string locking = "lock";
    async IAsyncEnumerable<T> GetCollectionAsync()
    {
        while(Collection.Count != 0 || !IsCompleted)
        {
            T f;
            if (Collection.Count == 0)
            {
                await Task.Delay(10);
                continue;
            }
            try
            {
                locking = "you";
                lock (locking)
                {
                    f= Collection[0];
                    Collection.Remove(f);
                }
            }
            catch(Exception)
            {
                continue;
            }
            yield return f;
        }
    }
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        return GetCollectionAsync().GetAsyncEnumerator(cancellationToken);
    }
    public IEnumerator<T> GetEnumerator()
    {
       return Collection.GetEnumerator();
    }

    internal void CompleteAdding()
    {
        IsCompleted = true;
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
