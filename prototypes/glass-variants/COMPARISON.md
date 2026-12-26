# Soft Glass vs Liquid Glass

Both variants use the same layout, typography, spacing, components, corner-radii tokens and
dimensions. The differences are limited to the theme dictionary: surface opacity, reflections,
borders, shadows, accent colors and background lighting (42 identical keys in `SoftGlass.xaml`
and `LiquidGlass.xaml`). Switching at runtime only swaps that dictionary, so the two variants can
be compared side by side in the same window.

## At a glance

| Criterion | Soft Glass | Liquid Glass |
| --- | --- | --- |
| Transparency | Restrained; surfaces stay fairly opaque | Stronger; more of the background shows through |
| Reflections | Subtle top highlight and faint sheen | Brighter layered reflections and a diagonal sheen |
| Depth | Soft, quiet shadows | Deeper shadows and more pronounced panel separation |
| Lighting | Muted blue accent and low-key aurora | Cyan accent with stronger blue/violet lighting |
| Readability | Very stable; text sits on calm surfaces | Still readable, but more background variation |
| Visual noise | Low | Moderate by design |
| Performance profile | Lightweight | Lightweight, but more layered surfaces to composite |
| Best for | Long sessions, productivity, understated desktop tools | Showcase screens, marketing material, a bolder identity |

## Soft Glass

### Strengths

- Keeps the focus on game art, titles and actions rather than the chrome.
- Very stable contrast because surfaces are more opaque.
- Feels calm and professional during long library sessions.
- Less likely to compete with colorful game covers.
- The quiet shadows and thin borders scale well to dense information layouts.

### Weaknesses

- The glass effect is less immediately obvious.
- Can feel conservative or flat next to a more expressive visual direction.
- Offers less visual separation between adjacent surfaces in a busy background.

## Liquid Glass

### Strengths

- Stronger first impression and a clearer sense of material and depth.
- The brighter sheen and reflections make panels feel layered and premium.
- The cyan accent gives actions and selected states a distinctive identity.
- More dramatic lighting works well for a hero panel, featured game or showcase screen.
- Still practical because text remains high-contrast and the layout is unchanged.

### Weaknesses

- More visual noise can distract from game artwork and metadata.
- Stronger transparency makes readability more dependent on what is behind a panel.
- The effect can feel excessive if used across every surface and every screen.
- More layered compositing may matter on low-end GPUs or remote desktop sessions.

## Recommendation

Start with **Soft Glass** as the production default. It is the safer choice for a library that
users will keep open for long sessions, and it preserves readability across different
backgrounds and display settings.

Use **Liquid Glass** selectively for high-impact moments: a featured game panel, onboarding,
store-style browsing, or a dedicated showcase mode. A hybrid approach is also reasonable:
Soft Glass surfaces with a slightly stronger Liquid-style highlight on the primary hero panel.

The final decision should be based on a review of both screenshots and a short hands-on run on
the target Windows 10/11 hardware.
