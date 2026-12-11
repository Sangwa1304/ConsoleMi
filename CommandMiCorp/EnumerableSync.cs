using System.Collections;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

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
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (true)
        {
            T item = default!;
            Task waitTask;
            bool hasItem;
            bool completed;

            // La lecture et la vérification du signal partagent le même verrou
            // que Add : aucun élément ne peut arriver entre le test et l'attente.
            lock (_gate)
            {
                hasItem = _collection.TryDequeue(out item!);
                completed = !hasItem && _isCompleted;
                waitTask = _changed.Task;
            }

            if (hasItem)
            {
                yield return item;
                continue;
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
