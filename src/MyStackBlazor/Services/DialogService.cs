using Microsoft.AspNetCore.Components;

namespace MyStackBlazor;

public class DialogService
{
    private readonly object _gate = new();
    private long _sequence;
    public ConfirmRequest? Current { get; private set; }

    /// <summary>The message box currently shown by <c>StackConfirmDialogHost</c>, if any.</summary>
    public MessageBoxRequest? CurrentMessageBox { get; private set; }

    public event Action? OnChanged;

    /// <summary>
    /// Shows a confirmation dialog. Completes with <c>true</c> when confirmed, or <c>false</c> when cancelled
    /// or replaced by a newer confirmation. Requires <c>&lt;StackConfirmDialogHost /&gt;</c> in the layout.
    /// </summary>
    public Task<bool> ConfirmAsync(string title, string message, string confirmText = "Continue", string cancelText = "Cancel")
    {
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            // A newer confirmation replaces an unanswered one; the old caller gets "cancel".
            Current?.Tcs.TrySetResult(false);
            Current = new ConfirmRequest(title, message, confirmText, cancelText, tcs) { Sequence = ++_sequence };
        }
        OnChanged?.Invoke();
        return tcs.Task;
    }

    /// <summary>As the other overload. The dialog closes and answers <c>false</c> when the token is cancelled.</summary>
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return false;
        var answer = ConfirmAsync(title, message, confirmText, cancelText);
        var request = Current;
        await using var _ = cancellationToken.Register(() => { if (request?.Tcs.Task == answer) Resolve(request, false); });
        return await answer;
    }

    /// <summary>
    /// Shows a message box with up to three buttons. Completes with <c>true</c> (yes), <c>false</c> (no)
    /// or <c>null</c> (cancel / Escape). Requires <c>&lt;StackConfirmDialogHost /&gt;</c> in the layout.
    /// </summary>
    public Task<bool?> ShowMessageBoxAsync(MessageBoxOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var tcs = new TaskCompletionSource<bool?>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            // A newer box replaces an unanswered one; the old caller gets "cancel".
            CurrentMessageBox?.Tcs.TrySetResult(null);
            CurrentMessageBox = new MessageBoxRequest(options, tcs) { Sequence = ++_sequence };
        }
        OnChanged?.Invoke();
        return tcs.Task;
    }

    /// <summary>As the other overload. The box closes and answers <c>null</c> when the token is cancelled.</summary>
    public async Task<bool?> ShowMessageBoxAsync(MessageBoxOptions options, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return null;
        var answer = ShowMessageBoxAsync(options);
        var request = CurrentMessageBox;
        await using var _ = cancellationToken.Register(() => { if (request?.Tcs.Task == answer) ResolveMessageBox(request, null); });
        return await answer;
    }

    /// <inheritdoc cref="ShowMessageBoxAsync(MessageBoxOptions)"/>
    public Task<bool?> ShowMessageBoxAsync(string title, string message, string yesText = "OK", string? noText = null, string? cancelText = null) =>
        ShowMessageBoxAsync(new MessageBoxOptions
        {
            Title = title,
            Message = message,
            YesText = yesText,
            NoText = noText,
            CancelText = cancelText,
        });

    // The request is named, so that a late answer to a replaced dialog can't close its successor.
    internal void Resolve(ConfirmRequest request, bool result)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(Current, request)) return;
            Current = null;
        }
        request.Tcs.TrySetResult(result);
        OnChanged?.Invoke();
    }

    internal void ResolveMessageBox(MessageBoxRequest request, bool? result)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(CurrentMessageBox, request)) return;
            CurrentMessageBox = null;
        }
        request.Tcs.TrySetResult(result);
        OnChanged?.Invoke();
    }
}

public record ConfirmRequest(string Title, string Message, string ConfirmText, string CancelText, TaskCompletionSource<bool> Tcs)
{
    internal long Sequence { get; init; }
}

public record MessageBoxRequest(MessageBoxOptions Options, TaskCompletionSource<bool?> Tcs)
{
    internal long Sequence { get; init; }
}

/// <summary>Options for <see cref="DialogService.ShowMessageBoxAsync(MessageBoxOptions)"/>.</summary>
public sealed class MessageBoxOptions
{
    public string? Title { get; init; }
    public string? Message { get; init; }
    /// <summary>Custom body content (e.g. a list of affected items).</summary>
    public RenderFragment? Content { get; init; }
    public string YesText { get; init; } = "OK";
    /// <summary>Second answer such as "Don't save". Null hides the button.</summary>
    public string? NoText { get; init; }
    /// <summary>Dismiss button. Null hides it (Escape still cancels).</summary>
    public string? CancelText { get; init; }
    public bool Destructive { get; init; }
    public bool CloseOnBackdropClick { get; init; }
}
