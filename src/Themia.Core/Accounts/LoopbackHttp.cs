using System.Globalization;
using System.Net.Sockets;
using System.Text;

namespace Themia.Core.Accounts;

/// <summary>
/// [S-527] The one request a browser sends to the sign-in's loopback port, and its answer: the
/// request's first line read (everything the redirect carries is on it), the page written back.
/// The listener itself, its ports and its two addresses are the app's (<c>Loopback</c>).
/// </summary>
public static class LoopbackHttp
{
    /// <summary>The longest request line read.</summary>
    public const int MaxLine = 8192;

    /// <summary>The request line and no further: everything the redirect carries is on it.</summary>
    public static async Task<string> ReadRequestAsync(Stream stream, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var line = new StringBuilder();
        var buffer = new byte[1];

        while (line.Length < MaxLine)
        {
            var read = await stream.ReadAsync(buffer, cancellation).ConfigureAwait(false);
            if (read == 0 || buffer[0] == (byte)'\n')
            {
                break;
            }

            if (buffer[0] != (byte)'\r')
            {
                line.Append((char)buffer[0]);
            }
        }

        return line.ToString();
    }

    /// <summary>Write the answer: its status line, the head and the page (empty for a status alone).</summary>
    public static async Task AnswerAsync(NetworkStream stream, string status, string body, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(body);

        var bytes = Encoding.UTF8.GetBytes(body);
        var head = $"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {bytes.Length.ToString(CultureInfo.InvariantCulture)}\r\nConnection: close\r\n\r\n";

        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), cancellation).ConfigureAwait(false);
        await stream.WriteAsync(bytes, cancellation).ConfigureAwait(false);
        await stream.FlushAsync(cancellation).ConfigureAwait(false);
    }
}
