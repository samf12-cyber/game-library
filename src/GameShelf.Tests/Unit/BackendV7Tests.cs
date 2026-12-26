using GameShelf.Core.Interfaces;
using GameShelf.Core.Models;
using GameShelf.Core.Services;
using GameShelf.Infrastructure.Discovery;
using Xunit;

namespace GameShelf.Tests.Unit;

public sealed class BackendV7Tests
{
    private static Game G(string title, double hours = 0, bool fav = false, DateTime? last = null) => new()
    {
        Id = Guid.NewGuid(), Title = title, ExecutablePath = $"/games/{title}.exe",
        AddedAt = DateTime.UtcNow, TotalPlayTime = TimeSpan.FromHours(hours),
        IsFavorite = fav, LastPlayedAt = last
    };

    [Fact] public void Sort_MostPlayed_OrdersByPlayTime()
    {
        var sorted = GameSorting.Sort([G("A",1), G("B",5), G("C",3)], GameSort.MostPlayed);
        Assert.Equal(["B","C","A"], sorted.Select(g => g.Title));
    }

    [Fact] public void Sort_FavoritesFirst_PutsFavoritesOnTop()
    {
        var sorted = GameSorting.Sort([G("A"), G("Z",fav:true)], GameSort.FavoritesFirst);
        Assert.Equal("Z", sorted[0].Title);
    }

    [Fact] public void ScanSteam_ParsesManifest()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        var apps = Directory.CreateDirectory(Path.Combine(root.FullName, "steamapps"));
        var install = Directory.CreateDirectory(Path.Combine(apps.FullName, "common", "Hades"));
        File.WriteAllBytes(Path.Combine(install.FullName, "Hades.exe"), new byte[2048]);
        File.WriteAllText(Path.Combine(apps.FullName, "appmanifest_1145360.acf"),
            "\"AppState\" { \"appid\" \"1145360\" \"name\" \"Hades\" \"installdir\" \"Hades\" }");
        var found = GameDiscoveryService.ScanSteam([root.FullName]).ToList();
        Assert.Single(found);
        Assert.Equal("Hades", found[0].Title);
        Assert.Equal("1145360", found[0].ExternalId);
        Assert.Equal("Steam", found[0].Source);
    }

    [Fact] public void ScanEpic_ParsesManifest()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        var install = Directory.CreateDirectory(Path.Combine(dir.FullName, "Celeste"));
        File.WriteAllBytes(Path.Combine(install.FullName, "Celeste.exe"), new byte[2048]);
        File.WriteAllText(Path.Combine(dir.FullName, "abc.item"),
            $$"""{"DisplayName":"Celeste","InstallLocation":"{{install.FullName.Replace("\\","\\\\")}}","LaunchExecutable":"Celeste.exe","CatalogItemId":"xyz"}""");
        var found = GameDiscoveryService.ScanEpic(dir.FullName).ToList();
        Assert.Single(found);
        Assert.Equal("Celeste", found[0].Title);
        Assert.Equal("Epic", found[0].Source);
    }
}
