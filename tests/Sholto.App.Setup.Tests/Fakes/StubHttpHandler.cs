using System.Net;

namespace Sholto.App.Setup.Tests.Fakes;

/// <summary>An <see cref="HttpMessageHandler"/> that answers from a table of URL to status and bytes (404 for any
/// other URL), counts requests per URL, and can throw <see cref="HttpRequestException"/> on the first
/// <see cref="FailFirst"/> requests to simulate a dropped network.</summary>
public sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly Dictionary<string, (HttpStatusCode Status, byte[] Body)> _responses = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
    private int _failuresLeft;

    /// <summary>How many requests, from now, throw before any is answered.</summary>
    public int FailFirst
    {
        get => _failuresLeft;
        set => _failuresLeft = value;
    }

    /// <summary>Every request made, failed ones included.</summary>
    public int TotalRequests { get; private set; }

    /// <summary>Answers <paramref name="url"/> with 200 and <paramref name="body"/>.</summary>
    public void Add(string url, byte[] body) => Add(url, HttpStatusCode.OK, body);

    /// <summary>Answers <paramref name="url"/> with 200 and <paramref name="body"/> as UTF-8.</summary>
    public void Add(string url, string body) => Add(url, HttpStatusCode.OK, System.Text.Encoding.UTF8.GetBytes(body));

    /// <summary>Answers <paramref name="url"/> with <paramref name="status"/> and <paramref name="body"/>.</summary>
    public void Add(string url, HttpStatusCode status, byte[] body) => _responses[url] = (status, body);

    /// <summary>How many requests went to <paramref name="url"/>, failed ones included.</summary>
    public int RequestsTo(string url) => _counts.GetValueOrDefault(url);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var url = request.RequestUri!.ToString();
        TotalRequests++;
        _counts[url] = RequestsTo(url) + 1;

        if (_failuresLeft > 0)
        {
            _failuresLeft--;
            throw new HttpRequestException("Simulated network failure.");
        }

        var (status, body) = _responses.TryGetValue(url, out var response) ? response : (HttpStatusCode.NotFound, []);
        return Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(body), RequestMessage = request });
    }
}
