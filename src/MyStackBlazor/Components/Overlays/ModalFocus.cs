using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace MyStackBlazor.Components.Overlays;

/// <summary>
/// Focus handling shared by every modal (see dialog.js): focus moves in on open, Tab stays inside, and focus goes
/// back on close. Modals may be nested; only the top one has the focus and the Escape key.
/// </summary>
internal sealed class ModalFocus(IJSRuntime js) : IAsyncDisposable
{
    private readonly string _id = Guid.NewGuid().ToString("N");
    private IJSObjectReference? _module;
    private bool _active;

    /// <summary>Call after every render.</summary>
    public async Task SyncAsync(bool open, ElementReference panel)
    {
        if (open == _active) return;
        _active = open;
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./_content/MyStackBlazor/js/dialog.js");
            if (open) await _module.InvokeVoidAsync("activate", _id, panel);
            else await _module.InvokeVoidAsync("deactivate", _id);
        }
        catch (JSDisconnectedException) { }
    }

    /// <summary>Whether an Escape press is for this modal, not for one above it or for a menu open inside it.</summary>
    public async Task<bool> OwnsEscapeAsync() =>
        _module is not null && await _module.InvokeAsync<bool>("isTop", _id);

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_module is null) return;
            await _module.InvokeVoidAsync("deactivate", _id);
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException) { }
    }
}
