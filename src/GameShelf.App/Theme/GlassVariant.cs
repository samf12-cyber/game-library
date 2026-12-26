namespace GameShelf.App.Theme;

public enum GlassVariant
{
    Soft,
    Liquid
}

public static class GlassVariantParser
{
    public static GlassVariant Parse(string[] args)
    {
        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];

            if (argument.Equals("--variant", StringComparison.OrdinalIgnoreCase) &&
                index + 1 < args.Length)
            {
                return FromName(args[++index]);
            }

            if (argument.StartsWith("--variant=", StringComparison.OrdinalIgnoreCase))
            {
                return FromName(argument["--variant=".Length..]);
            }

            if (argument.Equals("soft", StringComparison.OrdinalIgnoreCase) ||
                argument.Equals("liquid", StringComparison.OrdinalIgnoreCase))
            {
                return FromName(argument);
            }
        }

        return GlassVariant.Soft;
    }

    public static bool HasExplicitVariant(string[] args) =>
        args.Any(argument =>
            argument.Equals("--variant", StringComparison.OrdinalIgnoreCase) ||
            argument.StartsWith("--variant=", StringComparison.OrdinalIgnoreCase) ||
            argument.Equals("soft", StringComparison.OrdinalIgnoreCase) ||
            argument.Equals("liquid", StringComparison.OrdinalIgnoreCase));

    public static string DisplayName(this GlassVariant variant) => variant switch
    {
        GlassVariant.Liquid => "Liquid Glass",
        _ => "Soft Glass"
    };

    public static string ResourceName(this GlassVariant variant) => variant switch
    {
        GlassVariant.Liquid => "LiquidGlass",
        _ => "SoftGlass"
    };

    public static GlassVariant Other(this GlassVariant variant) =>
        variant == GlassVariant.Liquid ? GlassVariant.Soft : GlassVariant.Liquid;

    public static bool TryFromName(string? value, out GlassVariant variant)
    {
        if (value?.Equals("liquid", StringComparison.OrdinalIgnoreCase) == true)
        {
            variant = GlassVariant.Liquid;
            return true;
        }

        if (value?.Equals("soft", StringComparison.OrdinalIgnoreCase) == true)
        {
            variant = GlassVariant.Soft;
            return true;
        }

        variant = GlassVariant.Soft;
        return false;
    }

    public static string SettingName(this GlassVariant variant) =>
        variant == GlassVariant.Liquid ? "liquid" : "soft";

    private static GlassVariant FromName(string value) =>
        TryFromName(value, out var variant) ? variant : GlassVariant.Soft;
}
