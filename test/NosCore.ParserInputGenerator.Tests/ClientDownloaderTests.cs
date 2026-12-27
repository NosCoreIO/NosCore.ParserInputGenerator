using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NosCore.ParserInputGenerator.Downloader;
using NosCore.Shared.Enumerations;

namespace NosCore.ParserInputGenerator.Tests;

[TestClass]
public class ClientDownloaderTests
{
    private static readonly byte[] Content = [1, 2, 3, 4];

    [TestMethod]
    public async Task ARefusedManifestIsReportedAsSuch()
    {
        var downloader = Downloader(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("{}") });

        var error = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => downloader.DownloadManifestAsync(RegionType.EN));

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, error.StatusCode);
    }

    [TestMethod]
    [Timeout(30000, CooperativeCancellation = false)]
    public async Task AStalledDownloadIsStartedAgain()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var downloader = Downloader(
                new HttpResponseMessage { Content = new StreamContent(new StalledStream()) },
                new HttpResponseMessage { Content = new ByteArrayContent(Content) });

            await downloader.DownloadClientAsync(Manifest(), folder.FullName);

            CollectionAssert.AreEqual(Content, await File.ReadAllBytesAsync(Path.Combine(folder.FullName, "data.NOS")));
        }
        finally
        {
            folder.Delete(true);
        }
    }

    private static ClientManifest Manifest() => new()
    {
        Entries = [new Entry { File = "data.NOS", Path = "data", Sha1 = Convert.ToHexString(SHA1.HashData(Content)).ToLowerInvariant() }]
    };

    private static ClientDownloader Downloader(params HttpResponseMessage[] answers)
        => new(new Factory(new Answers(answers)), NullLogger<ClientDownloader>.Instance) { StallTimeout = TimeSpan.FromMilliseconds(200) };

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, false);
    }

    private sealed class Answers(HttpResponseMessage[] answers) : HttpMessageHandler
    {
        private readonly ConcurrentQueue<HttpResponseMessage> _answers = new(answers);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _answers.TryDequeue(out var answer)
                ? Task.FromResult(answer)
                : throw new InvalidOperationException("No answer left.");
    }

    private sealed class StalledStream : MemoryStream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }
}
