using System.Globalization;
using System.Net.Sockets;
using System.Text;

namespace Themia.Core.Accounts;

/// <summary>
/// [S-527] The one request a browser sends to the sign-in's loopback port, and its answer. The
/// listener itself, its ports and its two addresses are the app's (<c>Loopback</c>).
/// <para>
/// [S-19501] The request is read whole before it is answered, and the connection is ended in order:
/// the page, the end of sending, then the browser's own close. A connection closed with the
/// browser's headers still unread is reset by Windows instead, and a reset throws away what the
/// browser had not yet read: it then shows "This site can't be reached" for a sign-in that went
/// through (owner, 2026-12-17: "it just shows a site cant be reached page").
/// </para>
/// </summary>
public static class LoopbackHttp
{
    /// <summary>The longest request line kept; everything the redirect carries is on it.</summary>
    public const int MaxLine = 8192;

    /// <summary>The most of a request's head that is read before it is answered whatever follows.</summary>
    public const int MaxHead = 64 * 1024;

    /// <summary>
    /// Read the request's head to its empty line (or <see cref="MaxHead"/>, or the connection's end)
    /// and give back its first line, cut at <see cref="MaxLine"/>.
    /// </summary>
    public static async Task<string> ReadRequestAsync(Stream stream, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var first = new StringBuilder();
        var buffer = new byte[4096];
        var onFirstLine = true;
        var lineLength = 0;
        var total = 0;

        while (total < MaxHead)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, MaxHead - total)), cancellation).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            total += read;

            for (var i = 0; i < read; i++)
            {
                var value = buffer[i];
                if (value == (byte)'\n')
                {
                    if (lineLength == 0 && !onFirstLine)
                    {
                        // The empty line: the head is read. A GET has no body to follow it.
                        return first.ToString();
                    }

                    onFirstLine = false;
                    lineLength = 0;
                }
                else if (value != (byte)'\r')
                {
                    lineLength++;
                    if (onFirstLine && first.Length < MaxLine)
                    {
                        first.Append((char)value);
                    }
                }
            }
        }

        return first.ToString();
    }

    /// <summary>
    /// Write the answer (its status line, the head, the page: empty for a status alone), end the
    /// sending side, and wait for the browser to close its own, <paramref name="closeWait"/> at most.
    /// What the browser still sends meanwhile is read and dropped, so the close that follows is a
    /// close and never a reset.
    /// </summary>
    public static async Task AnswerAsync(NetworkStream stream, string status, string body, TimeSpan closeWait, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(body);

        var bytes = Encoding.UTF8.GetBytes(body);
        var head = $"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {bytes.Length.ToString(CultureInfo.InvariantCulture)}\r\nConnection: close\r\n\r\n";

        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), cancellation).ConfigureAwait(false);
        await stream.WriteAsync(bytes, cancellation).ConfigureAwait(false);
        await stream.FlushAsync(cancellation).ConfigureAwait(false);

        stream.Socket.Shutdown(SocketShutdown.Send);

        using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        wait.CancelAfter(closeWait);
        var rest = new byte[1024];

        try
        {
            while (await stream.ReadAsync(rest, wait.Token).ConfigureAwait(false) > 0)
            {
                // Read and dropped: unread, it would turn the close into a reset.
            }
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            // ignore: the browser kept its side open past the wait; it has had the page and its end.
        }
        catch (Exception ex) when (ex is IOException or SocketException)
        {
            // ignore: the browser ended the connection its own way; the page was sent before it did.
        }
    }
}
