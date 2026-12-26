using System.Net;
using System.Security.Cryptography;
using System.Text;
using SimBoost.Core;

namespace SimBoost.Core.Tests;

public class UpdateTests
{
    private const string Url = "https://github.com/pitti89017-alt/simboost/releases/download/v1.2.9/SimBoost-Setup.exe";
    private static readonly byte[] File_ = Encoding.ASCII.GetBytes("installer finto");
    private static string Hash => Convert.ToHexString(SHA256.HashData(File_)).ToLowerInvariant();

    private static string Json(string tag = "v1.2.9", string url = Url, string? digest = null, string extra = "") =>
        $$"""{"tag_name":"{{tag}}",{{extra}}"assets":[{"name":"SimBoost-Setup.exe","size":{{File_.Length}},"browser_download_url":"{{url}}","digest":"{{digest ?? "sha256:" + Hash}}"}]}""";

    [Fact]
    public void Parse_ReadsTheRelease()
    {
        var release = Updates.Parse(Json())!;
        Assert.Equal(new Version(1, 2, 9), release.Version);
        Assert.Equal(Url, release.Url.AbsoluteUri);
        Assert.Equal(Hash, release.Sha256);
    }

    [Theory]
    [InlineData("https://example.com/SimBoost-Setup.exe")]
    [InlineData("http://github.com/pitti89017-alt/simboost/releases/download/v1.2.9/SimBoost-Setup.exe")]
    [InlineData("https://github.com/altro/simboost/releases/download/v1.2.9/SimBoost-Setup.exe")]
    [InlineData("https://github.com/pitti89017-alt/simboost/releases/download/../../../altro/x/SimBoost-Setup.exe")]
    public void Parse_RejectsOtherAddresses(string url) => Assert.Null(Updates.Parse(Json(url: url)));

    [Theory]
    [InlineData("")]
    [InlineData("md5:abc")]
    [InlineData("sha256:zz")]
    public void Parse_RejectsMissingFingerprint(string digest) => Assert.Null(Updates.Parse(Json(digest: digest)));

    [Theory]
    [InlineData("\"draft\":true,")]
    [InlineData("\"prerelease\":true,")]
    public void Parse_IgnoresUnfinishedReleases(string extra) => Assert.Null(Updates.Parse(Json(extra: extra)));

    [Theory]
    [InlineData("non è json")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{\"tag_name\":5,\"assets\":{}}")]
    public void Parse_UnreadableAnswerIsNothing(string json) => Assert.Null(Updates.Parse(json));

    [Fact]
    public void IsNewer_ComparesThreeNumbers()
    {
        var release = Updates.Parse(Json())!;
        Assert.True(Updates.IsNewer(release, new Version(1, 2, 8, 0)));
        Assert.False(Updates.IsNewer(release, new Version(1, 2, 9, 0)));
        Assert.False(Updates.IsNewer(release, new Version(1, 3, 0, 0)));
    }

    [Fact]
    public void Automatic_NeverTwiceForTheSameVersion()
    {
        var release = Updates.Parse(Json())!;
        Assert.True(Updates.MayInstallAlone(release, null));
        Assert.True(Updates.MayInstallAlone(release, "1.2.8"));
        Assert.False(Updates.MayInstallAlone(release, "1.2.9"));
    }

    private sealed class Server(Func<Uri, (HttpStatusCode, byte[])> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            var (code, body) = answer(request.RequestUri!);
            Assert.NotEmpty(request.Headers.UserAgent);
            return Task.FromResult(new HttpResponseMessage(code) { Content = new ByteArrayContent(body) });
        }
    }

    private static string Folder() => Directory.CreateTempSubdirectory("simboost-agg").FullName;

    [Fact]
    public async Task Latest_NoReleaseYetIsNothing()
    {
        using var client = new UpdateClient(new Server(_ => (HttpStatusCode.NotFound, [])));
        Assert.Null(await client.LatestAsync(default));
    }

    [Fact]
    public async Task Download_KeepsOnlyTheExactFile()
    {
        using var client = new UpdateClient(new Server(_ => (HttpStatusCode.OK, File_)));
        var path = await client.DownloadAsync(Updates.Parse(Json())!, Folder(), default);
        Assert.Equal(File_, System.IO.File.ReadAllBytes(path));
    }

    [Fact]
    public async Task Download_RejectsAndDeletesADifferentFile()
    {
        using var client = new UpdateClient(new Server(_ => (HttpStatusCode.OK, Encoding.ASCII.GetBytes("installer finta"))));
        var folder = Folder();
        await Assert.ThrowsAsync<InvalidDataException>(() => client.DownloadAsync(Updates.Parse(Json())!, folder, default));
        Assert.Empty(Directory.GetFiles(folder));
    }

    [Fact]
    public async Task Download_RejectsALongerFile()
    {
        using var client = new UpdateClient(new Server(_ => (HttpStatusCode.OK, [.. File_, 0])));
        await Assert.ThrowsAsync<InvalidDataException>(() => client.DownloadAsync(Updates.Parse(Json())!, Folder(), default));
    }

    [Fact]
    public void Import_DoesNotTurnOnUpdates()
    {
        var file = new AppConfig { AutoUpdate = true }.ToJson();
        Assert.Null(AppConfig.Import(file, new AppConfig()).Config.AutoUpdate);
        Assert.False(AppConfig.Import(file, new AppConfig { AutoUpdate = false }).Config.AutoUpdate);
    }
}
