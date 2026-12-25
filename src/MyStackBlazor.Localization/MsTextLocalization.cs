using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace MyStackBlazor.Localization;

/// <summary>Builds the <see cref="MsText"/> that components use for their built-in words from your .resx files.</summary>
public static class MsTextLocalization
{
    private static readonly PropertyInfo[] TextProperties = typeof(MsText)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.PropertyType == typeof(string) && p.CanWrite)
        .ToArray();

    /// <summary>
    /// Reads each <see cref="MsText"/> property name (Close, Next, Loading...) as a resource key.
    /// Keys the localizer doesn't have keep the text from <paramref name="fallback"/>, or English.
    /// </summary>
    public static MsText ToMsText(this IStringLocalizer localizer, MsText? fallback = null)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        var text = (fallback ?? MsText.Default) with { };
        foreach (var property in TextProperties)
        {
            var value = localizer[property.Name];
            if (!value.ResourceNotFound && !string.IsNullOrEmpty(value.Value))
                property.SetValue(text, value.Value);
        }
        return text;
    }

    /// <summary>
    /// Cascades translated built-in words to every MyStackBlazor component, read from the .resx
    /// files of <typeparamref name="TResource"/> in the current UI culture.
    /// Call in Program.cs: <c>builder.Services.AddMyStackBlazorText&lt;SharedResources&gt;()</c>
    /// </summary>
    public static IServiceCollection AddMyStackBlazorText<TResource>(this IServiceCollection services)
    {
        services.AddLocalization();
        services.AddCascadingValue(sp => sp.GetRequiredService<IStringLocalizer<TResource>>().ToMsText());
        return services;
    }
}
