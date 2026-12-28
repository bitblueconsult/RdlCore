using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace RdlCore.ComparisonHarness;

public sealed class OfflineTileServer : IDisposable
{
    private const string TilePngBase64 = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAAuSURBVDhPYwhY8OE/PiwXsAUvZkDXgI7RNaDjUQMGhQHoAugY3UB0PGrAsDAAAPcegB8ttwu7AAAAAElFTkSuQmCC";

    private readonly TcpListener listener;
    private readonly CancellationTokenSource cancellation = new();
    private readonly byte[] body = Convert.FromBase64String(TilePngBase64);
    private readonly Task acceptLoop;
    private int requestCount;

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    public int RequestCount => Volatile.Read(ref requestCount);

    public OfflineTileServer()
    {
        listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        acceptLoop = Task.Run(AcceptLoopAsync);
    }

    private async Task AcceptLoopAsync()
    {
        while (!cancellation.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(cancellation.Token).ConfigureAwait(false);
            }
            catch
            {
                break;
            }
            _ = Task.Run(() => HandleAsync(client));
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        try
        {
            using (client)
            {
                NetworkStream stream = client.GetStream();
                byte[] buffer = new byte[4096];
                using var headerBytes = new MemoryStream();
                while (true)
                {
                    int read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellation.Token).ConfigureAwait(false);
                    if (read <= 0)
                    {
                        return;
                    }
                    headerBytes.Write(buffer, 0, read);
                    string current = Encoding.ASCII.GetString(headerBytes.ToArray());
                    if (current.Contains("\r\n\r\n", StringComparison.Ordinal))
                    {
                        break;
                    }
                }
                Interlocked.Increment(ref requestCount);
                string headers = $"HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n";
                byte[] headerData = Encoding.ASCII.GetBytes(headers);
                await stream.WriteAsync(headerData, cancellation.Token).ConfigureAwait(false);
                await stream.WriteAsync(body, cancellation.Token).ConfigureAwait(false);
                await stream.FlushAsync(cancellation.Token).ConfigureAwait(false);
            }
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        cancellation.Cancel();
        try
        {
            listener.Stop();
        }
        catch
        {
        }
        try
        {
            acceptLoop.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
        }
        cancellation.Dispose();
    }
}
