using System.Net;
using System.Net.Http.Headers;

namespace RdpBotManager.Core;

/// <summary>HTTP downloads with a timeout and clear errors.</summary>
internal static class Downloader
{
    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(90) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("RdpBotManager", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
        return client;
    }

    public static async Task DownloadFileAsync(string url, string destination, IProgress<string>? progress, CancellationToken token)
    {
        progress?.Report($"Downloading: {url}");
        using var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();

        var temp = destination + ".part";
        await using (var file = File.Create(temp))
        {
            await response.Content.CopyToAsync(file, token);
        }

        var length = new FileInfo(temp).Length;
        if (length == 0)
        {
            File.Delete(temp);
            throw new InvalidDataException("The server returned an empty file.");
        }

        File.Move(temp, destination, overwrite: true);
        progress?.Report($"Saved: {destination} ({length / 1024} KB)");
    }

    public static async Task<string> DownloadStringAsync(string url, CancellationToken token)
    {
        using var response = await Client.GetAsync(url, token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(token);
    }
}
