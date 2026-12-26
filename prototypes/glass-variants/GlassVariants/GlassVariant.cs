namespace GlassVariants;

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

    private static GlassVariant FromName(string value) =>
        value.Equals("liquid", StringComparison.OrdinalIgnoreCase)
            ? GlassVariant.Liquid
            : GlassVariant.Soft;
}
