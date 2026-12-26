# GameShelf Glass Prototype

A standalone WPF prototype for comparing two visual directions before integrating them into the
production GameShelf application:

- **Soft Glass** — restrained translucency, cleaner surfaces and quieter depth.
- **Liquid Glass** — stronger layered glass, brighter reflections and richer lighting.

Both variants share one layout, one set of design tokens and one set of components. Only the theme
dictionary (palette, glass material, artwork brushes and elevation) changes, so the comparison is
fair. The active theme can also be switched at runtime from the sidebar.

## Requirements

- Windows 10 or Windows 11
- .NET 10 SDK
- No NuGet packages are required

## Run

From this folder:

```powershell
dotnet run --project .\GlassVariants\GlassVariants.csproj -- --variant soft
dotnet run --project .\GlassVariants\GlassVariants.csproj -- --variant liquid
```

On this machine the SDK is installed at `D:\apps\dotnet`, so the explicit command is:

```powershell
D:\apps\dotnet\dotnet.exe run --project .\GlassVariants\GlassVariants.csproj -- --variant soft
D:\apps\dotnet\dotnet.exe run --project .\GlassVariants\GlassVariants.csproj -- --variant liquid
```

The convenience scripts launch each variant independently:

```powershell
.\run-soft.ps1 -DotnetPath D:\apps\dotnet\dotnet.exe
.\run-liquid.ps1 -DotnetPath D:\apps\dotnet\dotnet.exe
```

If PowerShell blocks local scripts, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\run-soft.ps1 -DotnetPath D:\apps\dotnet\dotnet.exe
```

The default variant is Soft Glass when no argument is supplied. `--variant=soft` and
`--variant=liquid` are also accepted. Once running, the **Switch to … Glass** button in the
sidebar swaps the theme at runtime without restarting or reloading the layout.

## Screenshots

### Soft Glass

![Soft Glass variant](screenshots/soft-glass.png)

### Liquid Glass

![Liquid Glass variant](screenshots/liquid-glass.png)

The screenshots were captured from the running application at 1600 × 1025 pixels (125% DPI).

To recapture them:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\capture-screenshots.ps1 -DotnetPath D:\apps\dotnet\dotnet.exe
```

## Structure

```text
glass-variants/
├─ GlassVariants/
│  ├─ App.xaml / App.xaml.cs
│  ├─ MainWindow.xaml / MainWindow.xaml.cs
│  ├─ GlassVariant.cs
│  ├─ Controls/
│  │  ├─ GlassPanel.cs
│  │  ├─ GlassCard.cs
│  │  ├─ GlassFloatingPanel.cs
│  │  ├─ GlassButton.cs
│  │  ├─ GlassNavigationItem.cs
│  │  ├─ GlassSearchBox.cs
│  │  └─ GlassGameCard.cs
│  ├─ Theme/ThemeManager.cs
│  ├─ Helpers/WindowTheme.cs
│  └─ Resources/
│     ├─ Shared.xaml                 (merges tokens + components)
│     ├─ Tokens/
│     │  ├─ Spacing.xaml
│     │  ├─ CornerRadii.xaml
│     │  ├─ Typography.xaml
│     │  ├─ Dimensions.xaml
│     │  └─ Decor.xaml
│     ├─ Components/
│     │  ├─ Icons.xaml
│     │  ├─ Surfaces.xaml
│     │  ├─ Buttons.xaml
│     │  ├─ Navigation.xaml
│     │  ├─ Inputs.xaml
│     │  └─ Cards.xaml
│     └─ Themes/
│        ├─ SoftGlass.xaml
│        └─ LiquidGlass.xaml
├─ screenshots/
├─ scripts/capture-screenshots.ps1
├─ run-soft.ps1
├─ run-liquid.ps1
├─ README.md
├─ COMPARISON.md
└─ INTEGRATION.md
```

### Design system layers

1. **Tokens** — theme-neutral spacing, corner radii, typography, dimensions and decorative brushes.
2. **Components** — reusable controls (`GlassPanel`, `GlassCard`, `GlassFloatingPanel`,
   `GlassButton`, `GlassNavigationItem`, `GlassSearchBox`, `GlassGameCard`) with default styles,
   hover/pressed/disabled/selected states and keyboard focus rings. Styles bind to theme brushes
   with `DynamicResource` and to tokens with `StaticResource`.
3. **Themes** — `SoftGlass.xaml` and `LiquidGlass.xaml` define the same 42 resource keys.
   `ThemeManager.Apply(variant, resources)` swaps the active theme dictionary at runtime.

`MainWindow.xaml` is only a mock library screen composed from these controls and tokens; see
[INTEGRATION.md](INTEGRATION.md) for what to transfer and what to leave behind.

## Design notes

- Glass is rendered with layered translucency, gradients, thin highlight borders and soft
  shadows. No real-time blur shader is used, which keeps the prototype lightweight and avoids
  GPU-heavy effects.
- The prototype does not depend on an OS-level blur API. If the native dark title bar is
  unavailable, the standard Windows frame is used and the application remains fully usable.
- All backgrounds and highlights are static gradients. There are no animations, particles or
  expensive blur passes.
- The window is resizable (`MinWidth=1180`, `MinHeight=800`); the header shrinks the search box
  before anything can overlap.
- Text uses high-contrast foreground tokens on dark translucent surfaces. Muted text stays above
  a 5:1 contrast ratio on the primary surfaces in both themes.
- The data is mock content; no production services, storage or game detection are involved.

## Scope

This folder is intentionally isolated from the production application:

- No production view, view model, startup, backend or project file was modified.
- The prototype is not added to `GameShelf.sln`.
- It can be reviewed and deleted independently.

See [COMPARISON.md](COMPARISON.md) for the strengths and weaknesses of each variant and
[INTEGRATION.md](INTEGRATION.md) for the production integration guide.
