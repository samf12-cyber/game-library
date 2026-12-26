using GameShelf.Infrastructure.Updates;
using Xunit;

namespace GameShelf.Tests.Unit;

public sealed class UpdateServiceTests
{
    private const string Release = """
        {"tag_name":"v0.8.0","name":"GameShelf 0.8","body":"New stuff","html_url":"https://example.com/r",
         "assets":[{"browser_download_url":"https://example.com/GameShelf-0.8.0.zip"}]}
        """;

    [Fact] public void ParseRelease_NewerVersion_ReturnsUpdate()
    {
        var update = GitHubUpdateService.ParseRelease(Release, new Version(0,7,0));
        Assert.NotNull(update);
        Assert.Equal(new Version(0,8,0), update!.LatestVersion);
        Assert.EndsWith(".zip", update.DownloadUrl);
    }

    [Fact] public void ParseRelease_SameVersion_ReturnsNull() =>
        Assert.Null(GitHubUpdateService.ParseRelease(Release, new Version(0,8,0)));

    [Theory]
    [InlineData("v1.2.3", 1, 2, 3)]
    [InlineData("0.7", 0, 7, 0)]
    [InlineData("v2.0.0-beta", 2, 0, 0)]
    public void TryParseVersion_ParsesTags(string tag, int major, int minor, int build)
    {
        Assert.True(GitHubUpdateService.TryParseVersion(tag, out var v));
        Assert.Equal(new Version(major, minor, build), v);
    }
}
