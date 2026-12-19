using System.Net;
using System.Security.Cryptography;
using System.Text;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Downloads;

public sealed class VerifiedDownloaderTests : IDisposable
{
    private const string Url = "https://example.test/files/nvidia_cudnn_cu13-9.29.0.40-py3-none-manylinux_2_27_x86_64.whl";
    private const string FileName = "nvidia_cudnn_cu13-9.29.0.40-py3-none-manylinux_2_27_x86_64.whl";

    private readonly TempFolder _temp = new();
    private readonly StubHttpHandler _handler = new();
    private readonly RecordingConsole _console = new();
    private readonly SetupOptions _options = new();
    private readonly byte[] _body = Encoding.UTF8.GetBytes("the wheel's bytes");

    public void Dispose() => _temp.Dispose();

    private string Destination => Path.Combine(_temp.Path, FileName);

    private string BodyHash => Convert.ToHexStringLower(SHA256.HashData(_body));

    [Fact]
    public async Task A_matching_file_is_kept()
    {
        _handler.Add(Url, _body);

        var ok = await Downloader(_handler).DownloadAsync(new Uri(Url), BodyHash, Destination, CancellationToken.None);

        Assert.True(ok);
        Assert.Equal(_body, File.ReadAllBytes(Destination));
        Assert.Contains(_console.Lines, line => line.StartsWith("info: downloading " + FileName, StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_uppercase_expected_hash_still_matches()
    {
        _handler.Add(Url, _body);

        Assert.True(await Downloader(_handler).DownloadAsync(new Uri(Url), BodyHash.ToUpperInvariant(), Destination, CancellationToken.None));
    }

    [Fact]
    public async Task A_checksum_mismatch_deletes_the_file_and_names_both_hashes()
    {
        _handler.Add(Url, _body);
        var expected = new string('0', 64);

        var ok = await Downloader(_handler).DownloadAsync(new Uri(Url), expected, Destination, CancellationToken.None);

        Assert.False(ok);
        Assert.False(File.Exists(Destination));
        Assert.Contains($"warn: checksum mismatch for {FileName} (got {BodyHash}, expected {expected})", _console.Lines);
        Assert.Equal(1, _handler.RequestsTo(Url));
    }

    [Fact]
    public async Task A_dropped_connection_is_retried()
    {
        _handler.Add(Url, _body);
        _handler.FailFirst = 1;

        var ok = await Downloader(_handler).DownloadAsync(new Uri(Url), BodyHash, Destination, CancellationToken.None);

        Assert.True(ok);
        Assert.Equal(2, _handler.RequestsTo(Url));
        Assert.Equal(_body, File.ReadAllBytes(Destination));
    }

    [Fact]
    public async Task It_gives_up_after_three_attempts()
    {
        _handler.Add(Url, _body);
        _handler.FailFirst = 10;

        var ok = await Downloader(_handler).DownloadAsync(new Uri(Url), BodyHash, Destination, CancellationToken.None);

        Assert.False(ok);
        Assert.Equal(3, _handler.RequestsTo(Url));
        Assert.False(File.Exists(Destination));
        Assert.Contains(_console.Lines, line => line.StartsWith("warn: could not download " + FileName, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_404_is_not_retried()
    {
        var ok = await Downloader(_handler).DownloadAsync(new Uri(Url), BodyHash, Destination, CancellationToken.None);

        Assert.False(ok);
        Assert.Equal(1, _handler.RequestsTo(Url));
        Assert.False(File.Exists(Destination));
    }

    [Fact]
    public async Task A_server_error_is_retried()
    {
        _handler.Add(Url, HttpStatusCode.BadGateway, []);

        Assert.False(await Downloader(_handler).DownloadAsync(new Uri(Url), BodyHash, Destination, CancellationToken.None));
        Assert.Equal(3, _handler.RequestsTo(Url));
    }

    [Fact]
    public async Task A_stalled_download_is_retried()
    {
        _options.DownloadStallTimeout = TimeSpan.FromMilliseconds(200);
        var stalling = new StallingHandler();

        var ok = await Downloader(stalling).DownloadAsync(new Uri(Url), BodyHash, Destination, CancellationToken.None);

        Assert.False(ok);
        Assert.Equal(3, stalling.Requests);
        Assert.False(File.Exists(Destination));
    }

    [Fact]
    public async Task No_checksum_skips_the_check()
    {
        _handler.Add(Url, _body);

        Assert.True(await Downloader(_handler).DownloadAsync(new Uri(Url), null, Destination, CancellationToken.None));
        Assert.Equal(_body, File.ReadAllBytes(Destination));
    }

    [Fact]
    public async Task Cancelling_throws_and_leaves_no_file()
    {
        using var cancel = new CancellationTokenSource();
        var stalling = new StallingHandler(onFirstByte: cancel.Cancel);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Downloader(stalling).DownloadAsync(new Uri(Url), BodyHash, Destination, cancel.Token));
        Assert.False(File.Exists(Destination));
        Assert.Equal(1, stalling.Requests);
    }

    private VerifiedDownloader Downloader(HttpMessageHandler handler) => new(new HttpClient(handler), _console, _options);

    /// <summary>Answers 200 with one byte, then a body that never sends another until cancelled.</summary>
    private sealed class StallingHandler(Action? onFirstByte = null) : HttpMessageHandler
    {
        private readonly Action? _onFirstByte = onFirstByte;

        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new StallingStream(_onFirstByte)),
                RequestMessage = request,
            });
        }
    }

    /// <summary>A read-only stream that returns one byte, then waits until its read is cancelled.</summary>
    private sealed class StallingStream(Action? onFirstByte) : Stream
    {
        private readonly Action? _onFirstByte = onFirstByte;
        private bool _sentFirst;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_sentFirst)
            {
                _sentFirst = true;
                buffer.Span[0] = 1;
                _onFirstByte?.Invoke();
                return 1;
            }
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
