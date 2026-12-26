using CommunityToolkit.Mvvm.ComponentModel;
using GameShelf.Core.Models;

namespace GameShelf.App.ViewModels;

/// <summary>
/// Presentation model for one game in the library grid. It carries the
/// backend fields needed by the v6/v7 card interactions and can be updated in
/// place so running/favorite/cover state survives filtering.
/// </summary>
public sealed partial class GameCardViewModel : ObservableObject
{
    private GameCardViewModel(Game game)
    {
        Id = game.Id;
        Title = game.Title;
        ExecutablePath = game.ExecutablePath;
        InstallDirectory = game.InstallDirectory;
        CoverImagePath = game.CoverImagePath;
        AddedAt = game.AddedAt;
        LastPlayedAt = game.LastPlayedAt;
        TotalPlayTime = game.TotalPlayTime;
        IsFavorite = game.IsFavorite;
        Source = string.IsNullOrWhiteSpace(game.Source) ? "Manual" : game.Source;
        ExternalId = game.ExternalId;
    }

    public Guid Id { get; }

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _executablePath = string.Empty;

    [ObservableProperty]
    private string? _installDirectory;

    [ObservableProperty]
    private string? _coverImagePath;

    /// <summary>
    /// Changes whenever the cover must be reloaded from disk. This is the
    /// cache-busting key for SetCoverAsync when the stored path (same game id
    /// and same extension) does not change.
    /// </summary>
    [ObservableProperty]
    private long _coverCacheKey;

    /// <summary>Backend timestamp, stored in UTC.</summary>
    [ObservableProperty]
    private DateTime _addedAt;

    /// <summary>Backend timestamp, stored in UTC.</summary>
    [ObservableProperty]
    private DateTime? _lastPlayedAt;

    [ObservableProperty]
    private TimeSpan _totalPlayTime;

    [ObservableProperty]
    private bool _isFavorite;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private string _source = "Manual";

    [ObservableProperty]
    private string? _externalId;

    public DateTime AddedAtLocal => AddedAt.ToLocalTime();

    public DateTime? LastPlayedAtLocal => LastPlayedAt?.ToLocalTime();

    public string CoverText => CreateCoverText(Title);

    public string Subtitle => CreateSubtitle();

    public string BadgeText => IsRunning ? "Running" : IsFavorite ? "Favorite" : string.Empty;

    public string FavoriteGlyph => IsFavorite ? "★" : "☆";

    public string PlayButtonText => IsRunning ? "Running" : "Play";

    /// <summary>
    /// Compact store label for detected games. Manual games stay uncluttered;
    /// Steam/Epic/Folder games show their source and store id when known.
    /// </summary>
    public string SourceText =>
        string.IsNullOrWhiteSpace(Source) ||
        Source.Equals("Manual", StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : string.IsNullOrWhiteSpace(ExternalId)
                ? Source
                : $"{Source} • {ExternalId}";

    public bool CanFetchCoverArt =>
        Source.Equals("Steam", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(ExternalId);

    public static GameCardViewModel FromGame(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return new GameCardViewModel(game);
    }

    public void UpdateFromGame(Game game, bool forceCoverReload = false)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (game.Id != Id)
        {
            throw new ArgumentException("Cannot update a card from a different game.", nameof(game));
        }

        Title = game.Title;
        ExecutablePath = game.ExecutablePath;
        InstallDirectory = game.InstallDirectory;
        CoverImagePath = game.CoverImagePath;
        AddedAt = game.AddedAt;
        LastPlayedAt = game.LastPlayedAt;
        TotalPlayTime = game.TotalPlayTime;
        IsFavorite = game.IsFavorite;
        Source = string.IsNullOrWhiteSpace(game.Source) ? "Manual" : game.Source;
        ExternalId = game.ExternalId;

        if (forceCoverReload)
        {
            CoverCacheKey++;
        }

        RefreshDerivedProperties();
    }

    public void MarkLaunched(DateTime startedAtUtc)
    {
        IsRunning = true;
        LastPlayedAt = startedAtUtc;
        RefreshDerivedProperties();
    }

    public void MarkExited()
    {
        IsRunning = false;
        RefreshDerivedProperties();
    }

    partial void OnTitleChanged(string value) => RefreshDerivedProperties();

    partial void OnLastPlayedAtChanged(DateTime? value) => RefreshDerivedProperties();

    partial void OnTotalPlayTimeChanged(TimeSpan value) => RefreshDerivedProperties();

    partial void OnIsFavoriteChanged(bool value) => RefreshDerivedProperties();

    partial void OnIsRunningChanged(bool value) => RefreshDerivedProperties();

    partial void OnSourceChanged(string value) => RefreshDerivedProperties();

    partial void OnExternalIdChanged(string? value) => RefreshDerivedProperties();

    private void RefreshDerivedProperties()
    {
        OnPropertyChanged(nameof(AddedAtLocal));
        OnPropertyChanged(nameof(LastPlayedAtLocal));
        OnPropertyChanged(nameof(CoverText));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(BadgeText));
        OnPropertyChanged(nameof(FavoriteGlyph));
        OnPropertyChanged(nameof(PlayButtonText));
        OnPropertyChanged(nameof(SourceText));
        OnPropertyChanged(nameof(CanFetchCoverArt));
    }

    private string CreateSubtitle()
    {
        var playTime = TotalPlayTime > TimeSpan.Zero
            ? $"{FormatPlayTime(TotalPlayTime)} played"
            : "Not played yet";

        return LastPlayedAtLocal is { } lastPlayedAt
            ? $"{playTime} • Last played {lastPlayedAt:yyyy-MM-dd HH:mm}"
            : playTime;
    }

    private static string FormatPlayTime(TimeSpan playTime)
    {
        if (playTime.TotalHours >= 1)
        {
            var hours = (int)playTime.TotalHours;
            return playTime.Minutes > 0
                ? $"{hours}h {playTime.Minutes}m"
                : $"{hours}h";
        }

        return playTime.TotalMinutes >= 1
            ? $"{(int)playTime.TotalMinutes}m"
            : "Less than 1m";
    }

    private static string CreateCoverText(string title)
    {
        var initials = title
            .Split([' ', '-', '_'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => word.FirstOrDefault(char.IsLetterOrDigit))
            .Where(character => character != default)
            .Take(2)
            .Select(char.ToUpperInvariant)
            .ToArray();

        return initials.Length > 0 ? new string(initials) : "?";
    }
}
