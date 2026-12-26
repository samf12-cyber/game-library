namespace GameShelf.Infrastructure.Persistence;

public sealed class AppSetting
{
    public required string Key { get; set; }
    public required string Value { get; set; }
}
