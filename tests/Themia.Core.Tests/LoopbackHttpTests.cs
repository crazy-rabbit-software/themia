using System.Net;
using System.Net.Sockets;
using System.Text;
using Themia.Core.Accounts;
using Xunit;

namespace Themia.Core.Tests;

public sealed class LoopbackHttpTests
{
    /// <summary>The longest a socket test waits on anything: it fails then, it never hangs.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private const string RequestLine = "GET /?code=abc&state=s HTTP/1.1";

    // -----------------------------------------------------------------------------------------
    // The request
    // -----------------------------------------------------------------------------------------

    [Fact]
    public async Task S19501_the_whole_head_is_read_and_its_first_line_given_back()
    {
        var head = RequestLine + "\r\nHost: localhost:50314\r\nAccept: text/html\r\n\r\n";
        using var stream = new TrickleStream(Encoding.ASCII.GetBytes(head + "what follows the head"));

        var line = await LoopbackHttp.ReadRequestAsync(stream, CancellationToken.None);

        Assert.Equal(RequestLine, line);
        Assert.Equal(head.Length, stream.Position);
    }

    [Fact]
    public async Task S19501_a_head_of_bare_line_feeds_ends_at_its_empty_line_too()
    {
        var head = RequestLine + "\nHost: localhost\n\n";
        using var stream = new TrickleStream(Encoding.ASCII.GetBytes(head + "more"));

        var line = await LoopbackHttp.ReadRequestAsync(stream, CancellationToken.None);

        Assert.Equal(RequestLine, line);
        Assert.Equal(head.Length, stream.Position);
    }

    [Fact]
    public async Task S19501_a_head_that_never_ends_is_read_to_its_limit_and_no_further()
    {
        var endless = new StringBuilder(RequestLine + "\r\n");
        while (endless.Length < LoopbackHttp.MaxHead * 2)
        {
            endless.Append("X-Filler: ").Append('v', 80).Append("\r\n");
        }

        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(endless.ToString()));

        var line = await LoopbackHttp.ReadRequestAsync(stream, CancellationToken.None);

        Assert.Equal(RequestLine, line);
        Assert.Equal(LoopbackHttp.MaxHead, stream.Position);
    }

    [Fact]
    public async Task S19501_a_first_line_longer_than_its_limit_is_cut_there()
    {
        var request = "GET /?" + new string('a', LoopbackHttp.MaxLine * 2) + " HTTP/1.1\r\n\r\n";
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(request));

        var line = await LoopbackHttp.ReadRequestAsync(stream, CancellationToken.None);

        Assert.Equal(LoopbackHttp.MaxLine, line.Length);
        Assert.StartsWith("GET /?aaa", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task S19501_a_connection_that_ends_mid_line_gives_what_came()
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes("GET /favicon.ico HT"));

        Assert.Equal("GET /favicon.ico HT", await LoopbackHttp.ReadRequestAsync(stream, CancellationToken.None));
    }

    // -----------------------------------------------------------------------------------------
    // The answer, over a real connection: what a reset does to the page only a socket shows
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// The regression of 2026-12-17: the listener read the request's first line, answered and closed
    /// with the browser's headers unread, Windows reset the connection, and the browser showed "This
    /// site can't be reached" for a sign-in that had gone through.
    /// </summary>
    [Fact]
    public async Task S19501_a_browser_that_reads_only_after_the_answer_was_sent_and_closed_gets_the_whole_page()
    {
        using var patience = new CancellationTokenSource(Patience);
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        var page = "<!doctype html>" + new string('x', 6000);
        var served = ServeOneAsync(listener, page, TimeSpan.FromMilliseconds(200), patience.Token);

        using var browser = new TcpClient();
        await browser.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, patience.Token);
        await browser.GetStream().WriteAsync(Encoding.ASCII.GetBytes(BrowserRequest()), patience.Token);

        // Read, answered and closed before the browser reads a byte: the order that lost the page.
        Assert.Equal(RequestLine, await served.WaitAsync(Patience));

        var answer = await ReadToEndAsync(browser.GetStream(), patience.Token);

        Assert.StartsWith("HTTP/1.1 200 OK\r\n", answer, StringComparison.Ordinal);
        Assert.Contains("\r\nContent-Length: 6015\r\n", answer, StringComparison.Ordinal);
        Assert.EndsWith("\r\n\r\n" + page, answer, StringComparison.Ordinal);
    }

    [Fact]
    public async Task S19501_the_answer_is_done_when_the_browser_closes_not_when_the_wait_runs_out()
    {
        using var patience = new CancellationTokenSource(Patience);
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        // A wait far longer than the test's patience: only the browser's close can end it in time.
        var served = ServeOneAsync(listener, "<p>done</p>", TimeSpan.FromMinutes(10), patience.Token);

        using (var browser = new TcpClient())
        {
            await browser.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, patience.Token);
            await browser.GetStream().WriteAsync(Encoding.ASCII.GetBytes(BrowserRequest()), patience.Token);

            var answer = await ReadToEndAsync(browser.GetStream(), patience.Token);
            Assert.EndsWith("<p>done</p>", answer, StringComparison.Ordinal);
        }

        Assert.Equal(RequestLine, await served.WaitAsync(Patience));
    }

    /// <summary>What the app's listener does with one connection: read, answer, close.</summary>
    private static async Task<string> ServeOneAsync(TcpListener listener, string page, TimeSpan closeWait, CancellationToken cancellation)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellation).ConfigureAwait(false);
        var line = await LoopbackHttp.ReadRequestAsync(client.GetStream(), cancellation).ConfigureAwait(false);
        await LoopbackHttp.AnswerAsync(client.GetStream(), "200 OK", page, closeWait, cancellation).ConfigureAwait(false);
        return line;
    }

    /// <summary>A request the size a browser sends: the line and some twenty headers.</summary>
    private static string BrowserRequest()
    {
        var request = new StringBuilder(RequestLine).Append("\r\nHost: localhost\r\nConnection: keep-alive\r\n");
        for (var i = 0; i < 20; i++)
        {
            request.Append("X-Header-").Append(i).Append(": ").Append('v', 60).Append("\r\n");
        }

        return request.Append("\r\n").ToString();
    }

    private static async Task<string> ReadToEndAsync(NetworkStream stream, CancellationToken cancellation)
    {
        using var all = new MemoryStream();
        var buffer = new byte[4096];
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellation).ConfigureAwait(false)) > 0)
        {
            all.Write(buffer, 0, read);
        }

        return Encoding.Latin1.GetString(all.ToArray());
    }

    /// <summary>A stream that gives one byte a read, as a slow connection may: where a reader stops is then exact.</summary>
    private sealed class TrickleStream(byte[] bytes) : Stream
    {
        private int _at;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => bytes.Length;

        public override long Position
        {
            get => _at;
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (count == 0 || _at >= bytes.Length)
            {
                return 0;
            }

            buffer[offset] = bytes[_at++];
            return 1;
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (buffer.IsEmpty || _at >= bytes.Length)
            {
                return ValueTask.FromResult(0);
            }

            buffer.Span[0] = bytes[_at++];
            return ValueTask.FromResult(1);
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
