using System.Net;
using System.Security.Cryptography;
using System.Text.Json;

namespace SimBoost.Core;

/// <summary>Una versione pubblicata: solo ciò che serve per scaricarla e controllarla.</summary>
public sealed record Release(Version Version, Uri Url, string Sha256, long Size);

public static class Updates
{
    public const string Latest = "https://api.github.com/repos/pitti89017-alt/simboost/releases/latest";
    private const string Downloads = "https://github.com/pitti89017-alt/simboost/releases/download/";
    private const string Installer = "SimBoost-Setup.exe";
    private const long MaxSize = 300 * 1024 * 1024;

    /// <summary>Nulla se la risposta non è esattamente quella attesa.</summary>
    public static Release? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            bool Flag(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
            if (Flag("draft") || Flag("prerelease")) return null;
            if (!Version.TryParse(root.GetProperty("tag_name").GetString()?.TrimStart('v'), out var version) || version.Build < 0)
                return null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                if (asset.GetProperty("name").GetString() != Installer) continue;
                var digest = asset.GetProperty("digest").GetString() ?? "";
                var size = asset.GetProperty("size").GetInt64();
                // AbsoluteUri risolve i "..": il controllo vale sull'indirizzo che si scarica davvero.
                if (!Uri.TryCreate(asset.GetProperty("browser_download_url").GetString(), UriKind.Absolute, out var url)
                    || !url.AbsoluteUri.StartsWith(Downloads, StringComparison.Ordinal)
                    || !digest.StartsWith("sha256:", StringComparison.Ordinal) || digest.Length != 7 + 64
                    || !digest[7..].All(char.IsAsciiHexDigit) || size is <= 0 or > MaxSize)
                    return null;
                return new(version, url, digest[7..].ToLowerInvariant(), size);
            }
            return null;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    public static bool IsNewer(Release release, Version current) =>
        release.Version > new Version(current.Major, current.Minor, Math.Max(0, current.Build));

    /// <summary>Se un'installazione non è andata a buon fine, non si ripete da sola all'infinito.</summary>
    public static bool MayInstallAlone(Release release, string? lastAttempted) =>
        release.Version.ToString() != lastAttempted;
}

public sealed class UpdateClient : IDisposable
{
    private readonly HttpClient _http;

    public UpdateClient(HttpMessageHandler? handler = null)
    {
        _http = handler is null ? new() : new(handler);
        _http.Timeout = TimeSpan.FromMinutes(10);
        // GitHub la richiede; non contiene nulla dell'utente.
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SimBoost");
    }

    public async Task<Release?> LatestAsync(CancellationToken cancel)
    {
        using var answer = await _http.GetAsync(Updates.Latest, cancel);
        if (answer.StatusCode == HttpStatusCode.NotFound) return null;
        answer.EnsureSuccessStatusCode();
        return Updates.Parse(await answer.Content.ReadAsStringAsync(cancel));
    }

    public async Task<string> DownloadAsync(Release release, string folder, CancellationToken cancel)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"SimBoost-Setup-{release.Version}.exe");
        using var answer = await _http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, cancel);
        answer.EnsureSuccessStatusCode();
        var good = false;
        try
        {
            await using (var file = File.Create(path))
            await using (var body = await answer.Content.ReadAsStreamAsync(cancel))
            {
                var buffer = new byte[81920];
                long total = 0;
                int read;
                while ((read = await body.ReadAsync(buffer, cancel)) > 0)
                {
                    if ((total += read) > release.Size) break;
                    await file.WriteAsync(buffer.AsMemory(0, read), cancel);
                }
                good = total == release.Size;
            }
            if (good)
                await using (var written = File.OpenRead(path))
                    good = Convert.ToHexString(await SHA256.HashDataAsync(written, cancel))
                        .Equals(release.Sha256, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (!good) File.Delete(path);
        }
        return good ? path : throw new InvalidDataException("Il file scaricato non corrisponde a quello pubblicato.");
    }

    public void Dispose() => _http.Dispose();
}
