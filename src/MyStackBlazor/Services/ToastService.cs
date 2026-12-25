namespace MyStackBlazor;

/// <summary>
/// Holds the toasts that <c>StackToaster</c> shows. Auto-dismiss timers pause while the
/// pointer or keyboard focus is on a toast, so people get the time they need to read or act
/// (WCAG 2.2.1 Timing Adjustable).
/// </summary>
public class ToastService
{
    private readonly object _gate = new();
    private readonly List<ToastMessage> _toasts = [];
    private readonly Dictionary<string, ToastTimer> _timers = [];
    private readonly TimeProvider _time;
    private bool _paused;

    public ToastService() : this(TimeProvider.System) { }

    public ToastService(TimeProvider timeProvider) => _time = timeProvider;

    /// <summary>A snapshot of the current toasts. Safe to read while timers fire.</summary>
    public IReadOnlyList<ToastMessage> Toasts
    {
        get { lock (_gate) return _toasts.ToArray(); }
    }

    /// <summary>True while auto-dismiss timers are paused.</summary>
    public bool IsPaused
    {
        get { lock (_gate) return _paused; }
    }

    /// <summary>
    /// Raised when a toast is added or removed. It can be raised from a timer thread, so a
    /// component handler should marshal with <c>InvokeAsync</c>.
    /// </summary>
    public event Action? OnChanged;

    public void Show(string message, string? title = null, string variant = "default", int duration = 5000)
    {
        var toast = new ToastMessage(Guid.NewGuid().ToString("N"), message, title, variant, duration);
        lock (_gate)
        {
            _toasts.Add(toast);
            if (duration > 0)
            {
                var timer = new ToastTimer(TimeSpan.FromMilliseconds(duration));
                _timers[toast.Id] = timer;
                if (!_paused) StartTimer(toast.Id, timer);
            }
        }
        OnChanged?.Invoke();
    }

    public void Remove(string id)
    {
        bool removed;
        lock (_gate)
        {
            removed = _toasts.RemoveAll(t => t.Id == id) > 0;
            if (_timers.Remove(id, out var timer)) timer.Cancel();
        }
        if (removed) OnChanged?.Invoke();
    }

    /// <summary>Stops every auto-dismiss countdown, keeping the time each toast has left.</summary>
    public void Pause()
    {
        lock (_gate)
        {
            if (_paused) return;
            _paused = true;
            foreach (var timer in _timers.Values)
            {
                if (!timer.Running) continue;
                timer.Cancel();
                var left = timer.Remaining - _time.GetElapsedTime(timer.StartedAt);
                timer.Remaining = left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }
    }

    /// <summary>Restarts the countdowns that <see cref="Pause"/> stopped.</summary>
    public void Resume()
    {
        lock (_gate)
        {
            if (!_paused) return;
            _paused = false;
            foreach (var (id, timer) in _timers) StartTimer(id, timer);
        }
    }

    public void Success(string message, string? title = null) => Show(message, title, "success");
    public void Error(string message, string? title = null) => Show(message, title, "destructive");
    public void Warning(string message, string? title = null) => Show(message, title, "warning");
    public void Info(string message, string? title = null) => Show(message, title, "default");

    // Call with _gate held.
    private void StartTimer(string id, ToastTimer timer)
    {
        timer.StartedAt = _time.GetTimestamp();
        var cts = timer.Restart();
        _ = ExpireAsync(id, timer.Remaining, cts.Token);
    }

    private async Task ExpireAsync(string id, TimeSpan delay, CancellationToken token)
    {
        try
        {
            await Task.Delay(delay, _time, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        Remove(id);
    }

    private sealed class ToastTimer(TimeSpan remaining)
    {
        private CancellationTokenSource? _cts;

        public TimeSpan Remaining { get; set; } = remaining;
        public long StartedAt { get; set; }
        public bool Running => _cts is { IsCancellationRequested: false };

        public CancellationTokenSource Restart()
        {
            Cancel();
            return _cts = new CancellationTokenSource();
        }

        public void Cancel()
        {
            if (_cts is null) return;
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }
    }
}

public record ToastMessage(string Id, string Message, string? Title, string Variant, int Duration);
