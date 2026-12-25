using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MyStackBlazor.Components;

/// <summary>
/// Left and Right follow what the reader sees. In a right-to-left page the "next" item sits to
/// the left, so components mirror the two keys before handling them (WAI-ARIA APG keyboard
/// guidance for bidirectional text).
/// </summary>
internal static class RtlKeys
{
    public static bool IsHorizontalArrow(string? key) => key is "ArrowLeft" or "ArrowRight";

    /// <summary>True when the element's computed direction is rtl. False if it can't be read.</summary>
    public static async ValueTask<bool> DetectAsync(IJSRuntime js, ElementReference element)
    {
        // Best effort: prerendering, a missing script or a lost circuit all mean "assume left to right".
        try { return await js.InvokeAsync<bool>("MyStackBlazor.isRtl", element); }
        catch (Exception) { return false; }
    }

    /// <summary>The same key press with ArrowLeft and ArrowRight swapped.</summary>
    public static KeyboardEventArgs Mirror(KeyboardEventArgs e) => new()
    {
        Key = e.Key switch { "ArrowLeft" => "ArrowRight", "ArrowRight" => "ArrowLeft", _ => e.Key },
        Code = e.Code switch { "ArrowLeft" => "ArrowRight", "ArrowRight" => "ArrowLeft", _ => e.Code },
        Location = e.Location,
        Repeat = e.Repeat,
        CtrlKey = e.CtrlKey,
        ShiftKey = e.ShiftKey,
        AltKey = e.AltKey,
        MetaKey = e.MetaKey,
        Type = e.Type,
        IsComposing = e.IsComposing,
    };
}
