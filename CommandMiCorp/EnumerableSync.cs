using System.Collections;
using System.Collections.Concurrent;

namespace CommandMiCorp;

public class EnumerableSync<T> : IAsyncEnumerable<T>, IEnumerable<T>
{
    private readonly ConcurrentQueue<T> _collection = new();
    private readonly object _gate = new();
    private TaskCompletionSource<bool> _changed = CreateSignal();
    private bool _isCompleted;

    public void Add(T item)
    {
        TaskCompletionSource<bool> signal;

        lock (_gate)
        {
            if (_isCompleted)
                throw new InvalidOperationException("La collection est déjà terminée.");

            _collection.Enqueue(item);
            signal = _changed;
            _changed = CreateSignal();
        }

        signal.TrySetResult(true);
    }

    internal void CompleteAdding()
    {
        TaskCompletionSource<bool> signal;

        lock (_gate)
        {
            if (_isCompleted)
                return;

            _isCompleted = true;
            signal = _changed;
            _changed = CreateSignal();
        }

        signal.TrySetResult(true);
    }

    private async IAsyncEnumerable<T> GetCollectionAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (true)
        {
            if (_collection.TryDequeue(out T? item))
            {
                yield return item;
                continue;
            }

            Task waitTask;
            bool completed;

            lock (_gate)
            {
                completed = _collection.IsEmpty && _isCompleted;
                waitTask = _changed.Task;
            }

            if (completed)
                yield break;

            await waitTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        => GetCollectionAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);

    public IEnumerator<T> GetEnumerator()
        => _collection.ToArray().AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static TaskCompletionSource<bool> CreateSignal()
        => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
