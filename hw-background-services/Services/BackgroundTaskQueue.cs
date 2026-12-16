using System.Threading.Channels;

namespace NotificationsDemo.Services;

public interface IBackgroundTaskQueue
{
    int Count { get; }
    int Capacity { get; }
    bool TryEnqueue(Func<IServiceProvider, CancellationToken, Task> task);

    ValueTask EnqueueAsync(Func<IServiceProvider, CancellationToken, Task> task,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<Func<IServiceProvider, CancellationToken, Task>> ReadAllAsync(
        CancellationToken cancellationToken);
}

public class BackgroundTaskQueue : IBackgroundTaskQueue
{
    private readonly Channel<Func<IServiceProvider, CancellationToken, Task>> _channel;
    private readonly int _capacity;

    public BackgroundTaskQueue(int capacity = 100)
    {
        _capacity = capacity;
        _channel = Channel.CreateBounded<Func<IServiceProvider, CancellationToken, Task>>(
            new BoundedChannelOptions(capacity)
            {
                // Черга повна: той, хто додає, асинхронно чекає на місце
                FullMode = BoundedChannelFullMode.Wait
            });
    }

    public int Count => _channel.Reader.Count;
    public int Capacity => _capacity;

    public ValueTask EnqueueAsync(Func<IServiceProvider, CancellationToken, Task> task,
        CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(task, cancellationToken);

    public IAsyncEnumerable<Func<IServiceProvider, CancellationToken, Task>> ReadAllAsync(
        CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);

    public bool TryEnqueue(Func<IServiceProvider, CancellationToken, Task> task)
    {
        return _channel.Writer.TryWrite(task);
    }
}
