# Glass Design System — Integration Guide

This guide explains how to move the glass visual system from
`prototypes/glass-variants` into the production GameShelf application later.
Nothing has been copied into production yet.

The prototype is built around three layers:

1. **Tokens** — spacing, corner radii, typography, dimensions and decorative brushes.
   Shared by every theme.
2. **Components** — reusable WPF controls with default styles
   (`GlassPanel`, `GlassCard`, `GlassFloatingPanel`, `GlassButton`,
   `GlassNavigationItem`, `GlassSearchBox`, `GlassGameCard`).
3. **Themes** — interchangeable dictionaries that provide the same 42 resource keys
   with different palettes, glass material, artwork brushes and elevation.
   Soft Glass and Liquid Glass differ only in these dictionaries.

---

## 1. Files to transfer

### 1.1 Resource dictionaries (transfer all)

```text
GlassVariants/Resources/
├─ Shared.xaml
├─ Tokens/
│  ├─ Spacing.xaml
│  ├─ CornerRadii.xaml
│  ├─ Typography.xaml
│  ├─ Dimensions.xaml
│  └─ Decor.xaml
├─ Components/
│  ├─ Icons.xaml
│  ├─ Surfaces.xaml
│  ├─ Buttons.xaml
│  ├─ Navigation.xaml
│  ├─ Inputs.xaml
│  └─ Cards.xaml
└─ Themes/
   ├─ SoftGlass.xaml
   └─ LiquidGlass.xaml
```

`Shared.xaml` is the aggregator for the theme-neutral layer (tokens + components).
Each component dictionary also merges the token dictionaries it depends on, so a
component dictionary can be pulled into a production view on its own if needed.

### 1.2 Controls and supporting code (transfer all)

```text
GlassVariants/Controls/
├─ GlassPanel.cs
├─ GlassCard.cs
├─ GlassFloatingPanel.cs
├─ GlassButton.cs
├─ GlassNavigationItem.cs
├─ GlassSearchBox.cs
└─ GlassGameCard.cs

GlassVariants/Theme/ThemeManager.cs
GlassVariants/GlassVariant.cs
GlassVariants/Helpers/WindowTheme.cs
```

`GlassVariant.cs` contains the `GlassVariant` enum, the `--variant` parser used by
the prototype and display/resource-name helpers. In production, keep the enum and
helpers (or map them to an existing settings enum) and drop the CLI parser if the
app does not need it.

`WindowTheme.cs` is optional. It applies the dark DWM title bar and degrades
gracefully; see section 6.

---

## 2. Files that are prototype-specific and must NOT be transferred

| File / folder | Reason |
| --- | --- |
| `GlassVariants/App.xaml`, `App.xaml.cs` | Prototype bootstrap and startup argument handling. Production has its own `App`. |
| `GlassVariants/MainWindow.xaml`, `MainWindow.xaml.cs` | Mock library screen with hard-coded sample data. Production screens keep their own layout and view models. |
| `GlassVariants/GlassVariants.csproj` | Prototype project file. Production references its own project. |
| `bin/`, `obj/` | Build outputs. |
| `run-soft.ps1`, `run-liquid.ps1` | Prototype launch scripts. |
| `scripts/capture-screenshots.ps1` | Prototype screenshot tooling. |
| `screenshots/` | Reference images for the prototype review. |
| `README.md`, `COMPARISON.md`, `INTEGRATION.md` | Prototype documentation. Carry decisions into production docs if useful. |

---

## 3. Required namespaces and project configuration

### 3.1 C# namespaces

As shipped in the prototype:

| Namespace | Contents |
| --- | --- |
| `GlassVariants.Controls` | All seven glass controls and their enums (`GlassButtonAppearance`, `GlassGameCardLayout`). |
| `GlassVariants.Theme` | `ThemeManager`. |
| `GlassVariants` | `GlassVariant` and `GlassVariantParser` / extension helpers. |
| `GlassVariants.Helpers` | `WindowTheme`. |

When integrating, you may rename these to match production conventions
(for example `GameShelf.App.Controls.Glass` and `GameShelf.App.Theme`).
If you do, update:

- every `xmlns:controls="clr-namespace:..."` in the component dictionaries and views,
- `ThemeManager`'s `Resources/Themes/...` URI if the dictionary path changes,
- any C# `using GlassVariants...` directives.

XAML usage example:

```xml
xmlns:controls="clr-namespace:GlassVariants.Controls"
```

### 3.2 Project configuration

The prototype project only needs the standard WPF settings:

```xml
<PropertyGroup>
  <OutputType>WinExe</OutputType>
  <TargetFramework>net10.0-windows</TargetFramework>
  <UseWPF>true</UseWPF>
  <EnableWindowsTargeting>true</EnableWindowsTargeting>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup>
```

- No NuGet packages are required.
- The control classes use nullable annotations (`Effect?`, `Geometry?`, `Brush?`),
  so keep `<Nullable>enable</Nullable>` (or add `#nullable enable`).
- `.xaml` files must be compiled as WPF `Page` resources (the default with
  `UseWPF` SDK globbing).
- Application startup merges `Resources/Shared.xaml`; see `GlassVariants/App.xaml`
  for the exact pattern:

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="Resources/Shared.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

### 3.3 Key collisions with the existing production dictionaries

The current production app already defines these keys
(`src/GameShelf.App/Resources/Themes/Colors.xaml`,
`Typography.xaml`, `Styles/Controls.xaml`):

```text
AppFontFamily
SurfaceBrush
TextPrimaryBrush
TextSecondaryBrush
TextMutedBrush
AccentBrush
NavSelectedBrush
PageTitleTextStyle
BodyTextStyle
PageSubtitleTextStyle
SectionLabelTextStyle
```

These also exist in the glass system. Because all dictionaries are merged into the
same `Application.Resources` scope, the last merged dictionary wins, which would
silently change either the existing production UI or the glass controls.

Recommended resolution before integration:

1. **Prefix glass keys** during the port (for example `GlassSurfaceBrush`,
   `GlassTextPrimaryBrush`, `GlassAccentBrush`, `GlassPageTitleTextStyle`) and update
   references in tokens/components/themes; **or**
2. merge the glass dictionaries only inside the glass-themed views instead of
   globally, **or**
3. deliberately replace the production tokens with the glass ones and verify every
   existing view.

The prototype has not applied any renaming, and no production file has been changed.

---

## 4. How to switch themes

### Startup

`Shared.xaml` must be merged once (tokens + components). The active theme dictionary
is then added to `Application.Current.Resources`:

```csharp
using GlassVariants.Theme;

var variant = GlassVariantParser.Parse(e.Args); // or from app settings
ThemeManager.Apply(variant, Resources);
```

`ThemeManager.Apply` adds `Resources/Themes/SoftGlass.xaml` or
`Resources/Themes/LiquidGlass.xaml` and removes the previously applied theme
dictionary. Shared dictionaries are never reloaded.

### Runtime

```csharp
ThemeManager.Apply(GlassVariant.Liquid, Application.Current.Resources);
```

Only theme tokens change: palette, glass material brushes, artwork gradients and
elevation effects. Layout, typography, spacing, corner radii and control templates
remain identical, so the switch is a resource swap with no layout work.

The prototype wires this to the sidebar **"Switch to … Glass"** button. The
production app can bind it to a settings toggle and persist the chosen variant.

### Theme key contract

Both theme dictionaries must define the same keys. The prototype checks this in
review; currently both contain **42 identical keys** in these groups:

- Window backdrop: `WindowBackgroundBrush`, `WindowOverlayBrush`, `Aurora*Brush`
- Sidebar: `SidebarBrush`, `SidebarBorderBrush`
- Surfaces: `Surface*Brush`, `Card*Brush`, `Nav*Brush`, `DividerBrush`
- Glass material: `GlassHighlightBrush`, `GlassReflectionBrush`, `GlassSheenBrush`
- Accent & text: `Accent*Brush`, `Text*Brush`, `Badge*Brush`, `GoldBrush`,
  `MintBrush`, `FocusRingBrush`, `AvatarBrush`
- Artwork: `CoverInitialsBrush`, `CoverGradientA`–`D`, `HeroArtworkBrush`
- Elevation: `PanelShadow`, `CardShadow`, `FloatingShadow`, `ButtonShadow`

Component dictionaries reference these only through `DynamicResource`, so swapping
the theme dictionary updates every control at runtime.

---

## 5. Component reference

| Control | Base | Key properties | Notes |
| --- | --- | --- | --- |
| `GlassPanel` | `ContentControl` | `CornerRadius`, `Shadow`, inherited `Padding` | Base glass surface. One shared template (`GlassSurfaceTemplate`). |
| `GlassCard` | `GlassPanel` | inherits | Denser card surface with card radius/shadow. |
| `GlassFloatingPanel` | `GlassPanel` | inherits | Stronger elevation for rail or overlay content. |
| `GlassButton` | `Button` | `Appearance` (`Primary`, `Ghost`, `Icon`, `Link`), `Shadow` | Single template, appearance triggers, focus ring, disabled/pressed states. |
| `GlassNavigationItem` | `Button` | `Text`, `Icon`, `IconFilled`, `IsSelected`, `TrailingText`, `DotBrush` | Replaces the old `Tag="Selected"` hack with a real `IsSelected` property. |
| `GlassSearchBox` | `TextBox` | `Placeholder`, `ShortcutText` | Exposes `PART_ContentHost`; placeholder shows only when empty and unfocused. |
| `GlassGameCard` | `Button` | `Title`, `Subtitle`, `CoverText`, `BadgeText`, `Progress`, `CoverBrush`, `Layout` (`Horizontal`/`Vertical`), `Shadow` | Two templates selected by `Layout`; `Progress = -1` hides the bar. |

Reusable styles that are not standalone controls: `GlassProgressBarStyle`
(`Inputs.xaml`), badge styles (`Typography.xaml`), icon path styles
(`Icons.xaml`) and shared `PathGeometry` icon resources.

---

## 6. Windows-specific dependencies and graceful fallback

- **WPF / `net10.0-windows`** — the whole prototype is Windows-only WPF.
- **DWM dark title bar** — `Helpers/WindowTheme.cs` calls
  `dwmapi.dll!DwmSetWindowAttribute` with attributes `20` (Windows 10 2004+) and
  `19` (earlier Windows 10). Failures (`DllNotFoundException`,
  `EntryPointNotFoundException`, `COMException`, non-zero HRESULT) are ignored and
  the standard Windows title bar is kept. No custom chrome is required.
- **No native blur/acrylic API** — translucency is simulated with layered
  semi-transparent brushes, gradients and borders. Nothing depends on
  `SetWindowCompositionAttribute`, WinRT acrylic or wallpaper sampling.
- **Fonts** — `Segoe UI Variable Text` with fallback to `Segoe UI`; Windows 10
  falls back automatically.

---

## 7. Limitations and performance considerations

- **Simulated, not refractive, glass.** The backdrop is not blurred; the effect comes
  from translucent surfaces, top highlight gradients, a diagonal sheen, thin borders
  and drop shadows. Content behind the window is not visible/refracted.
- **Drop shadows are the main cost.** Every elevated surface uses a
  `DropShadowEffect` (`RenderingBias="Performance"`, `x:Shared="False"`). Keep the
  number of simultaneously visible elevated surfaces reasonable; prefer
  `GlassCard` for dense lists and avoid stacking shadowed panels deeply.
  If low-end GPU or RDP performance is a concern, consider disabling shadows on
  small controls or reducing `BlurRadius`/`Opacity` in the theme dictionaries.
- **Decorative layers.** Each glass surface renders three non-interactive overlay
  borders (highlight, reflection, sheen). They are static; there are no animations
  or shaders.
- **No data binding yet.** `GlassGameCard` title/subtitle/progress are dependency
  properties intended to be bound to real game data; the prototype sets them with
  literal mock values in `MainWindow.xaml`.
- **Fixed three-column shell.** `MainWindow.xaml` is a mock layout
  (236 / * / 308 DIP). The prototype window is resizable and clamps at
  `MinWidth=1180`, `MinHeight=800`; below that the shell does not reflow. The header
  is responsive so the search box shrinks instead of overlapping the title.
- **Keyboard shortcuts are hints.** The `Ctrl K` label is visual only; no command
  binding is implemented. In production wire `InputBindings`/commands as needed.
- **Accessibility coverage is partial.** Icon-only buttons, navigation items, the
  search box and the theme toggle expose `AutomationProperties.Name`, and
  interactive controls show focus rings. Real command semantics, tab order review
  and screen-reader testing should be completed once wired to production features.
- **Contrast tuning.** `TextMutedBrush` was lightened in both themes relative to the
  first prototype pass. Verify final contrast against real game artwork and target
  display settings.

---

## 8. Proposed production directory structure

Proposed only — no files have been copied or created in production.

```text
src/GameShelf.App/
├─ App.xaml                            (merge Resources/Glass/Shared.xaml)
├─ App.xaml.cs                         (apply theme from settings)
├─ Controls/
│  └─ Glass/
│     ├─ GlassPanel.cs
│     ├─ GlassCard.cs
│     ├─ GlassFloatingPanel.cs
│     ├─ GlassButton.cs
│     ├─ GlassNavigationItem.cs
│     ├─ GlassSearchBox.cs
│     └─ GlassGameCard.cs
├─ Theme/
│  ├─ GlassVariant.cs
│  └─ ThemeManager.cs
├─ Helpers/
│  └─ WindowTheme.cs                   (optional, dark title bar)
└─ Resources/
   └─ Glass/
      ├─ Shared.xaml
      ├─ Tokens/
      │  ├─ Spacing.xaml
      │  ├─ CornerRadii.xaml
      │  ├─ Typography.xaml
      │  ├─ Dimensions.xaml
      │  └─ Decor.xaml
      ├─ Components/
      │  ├─ Icons.xaml
      │  ├─ Surfaces.xaml
      │  ├─ Buttons.xaml
      │  ├─ Navigation.xaml
      │  ├─ Inputs.xaml
      │  └─ Cards.xaml
      └─ Themes/
         ├─ SoftGlass.xaml
         └─ LiquidGlass.xaml
```

### Suggested integration order

1. Port `Resources/Glass/**` and the `Controls/Glass/**` + `Theme/**` code, resolving
   the key collisions from section 3.3 first.
2. Add the `Shared.xaml` merge to production `App.xaml` and call
   `ThemeManager.Apply(...)` from startup.
3. Restyle one production surface (for example the Library shell) using the glass
   controls, then run the existing app and tests.
4. Only then consider replacing legacy production styles or removing old keys.

Keep the prototype folder until the integration is reviewed and accepted.
