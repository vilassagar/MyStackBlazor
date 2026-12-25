# MyStackBlazor.Localization

Internationalization and right-to-left support for [MyStackBlazor](https://www.nuget.org/packages/MyStackBlazor):

- `MsRtlProvider`: sets `dir="rtl"` for RTL cultures (Arabic, Hebrew, Urdu, Persian...) so every component mirrors correctly
- `MsResources`: resource-based strings for built-in component labels

```bash
dotnet add package MyStackBlazor.Localization
```

```csharp
builder.Services.AddMyStackBlazorLocalization();
```

```razor
@using MyStackBlazor.Localization

<MsRtlProvider Culture="@CultureInfo.CurrentUICulture">
    @Body
</MsRtlProvider>
```

## Translating built-in labels

Components announce a few words of their own: Close, Previous, Next, Loading, Notifications and so on.
They read them from a cascading `MsText`, in English by default. To translate them from your app's .resx
files, add keys named after the `MsText` properties (`Close`, `NextMonth`, `Loading`...) to a resource
class of your own, then register it:

```csharp
builder.Services.AddMyStackBlazorText<SharedResources>();
```

Or set them in code, with no .resx:

```csharp
builder.Services.AddCascadingValue(_ => new MsText { Close = "Fermer", Next = "Suivant" });
```

A component's own label parameter, such as `AriaLabel`, still wins over `MsText`.

- Live demo: https://vilassagar.github.io/MyStackBlazor/
- Source: https://github.com/vilassagar/MyStackBlazor
