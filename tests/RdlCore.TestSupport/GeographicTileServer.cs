using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using SkiaSharp;

namespace RdlCore.TestSupport;

public sealed class GeographicTileRequest
{
    public string Method { get; init; }
    public string Path { get; init; }
    public Dictionary<string, string> Headers { get; init; }
}

public sealed class GeographicTileServer : IDisposable
{
    private const int TileSize = 256;

    private static readonly double[][] AfricaPolygon =
    {
        new[] { -5.9, 35.8 }, new[] { -5.5, 35.8 }, new[] { -2.0, 35.1 }, new[] { 1.0, 36.5 }, new[] { 5.0, 36.8 },
        new[] { 8.5, 37.1 }, new[] { 10.2, 37.2 }, new[] { 11.0, 36.8 }, new[] { 10.6, 34.5 }, new[] { 10.2, 33.6 },
        new[] { 11.5, 33.2 }, new[] { 13.2, 32.9 }, new[] { 15.2, 32.4 }, new[] { 17.5, 31.0 }, new[] { 20.0, 32.0 },
        new[] { 20.2, 32.8 }, new[] { 22.0, 32.9 }, new[] { 25.0, 31.8 }, new[] { 26.5, 31.4 }, new[] { 29.0, 30.9 },
        new[] { 31.0, 31.5 }, new[] { 32.5, 31.2 }, new[] { 34.0, 31.3 }, new[] { 34.5, 29.5 }, new[] { 34.9, 28.0 },
        new[] { 34.6, 27.5 }, new[] { 35.5, 24.0 }, new[] { 36.8, 22.0 }, new[] { 37.2, 19.5 }, new[] { 38.5, 18.0 },
        new[] { 39.5, 15.5 }, new[] { 41.2, 13.5 }, new[] { 42.7, 12.8 }, new[] { 43.2, 11.5 }, new[] { 44.5, 10.8 },
        new[] { 47.0, 11.2 }, new[] { 51.2, 11.8 }, new[] { 51.3, 10.4 }, new[] { 50.8, 9.0 }, new[] { 49.0, 6.5 },
        new[] { 46.5, 3.5 }, new[] { 43.0, 0.5 }, new[] { 41.5, -1.5 }, new[] { 40.2, -3.0 }, new[] { 39.5, -5.0 },
        new[] { 39.0, -7.0 }, new[] { 40.5, -10.5 }, new[] { 40.6, -15.0 }, new[] { 37.0, -17.0 }, new[] { 35.5, -18.5 },
        new[] { 34.5, -20.0 }, new[] { 33.0, -22.0 }, new[] { 32.5, -25.5 }, new[] { 31.0, -28.0 }, new[] { 30.0, -31.0 },
        new[] { 28.0, -32.8 }, new[] { 25.5, -34.0 }, new[] { 22.0, -34.1 }, new[] { 20.0, -34.8 }, new[] { 18.4, -34.3 },
        new[] { 17.5, -32.5 }, new[] { 16.5, -29.0 }, new[] { 15.0, -26.0 }, new[] { 14.5, -22.5 }, new[] { 13.5, -19.0 },
        new[] { 11.8, -17.0 }, new[] { 12.2, -14.0 }, new[] { 13.4, -12.6 }, new[] { 13.2, -9.0 }, new[] { 12.2, -6.0 },
        new[] { 11.0, -4.0 }, new[] { 9.5, -1.5 }, new[] { 9.3, 0.0 }, new[] { 9.8, 2.5 }, new[] { 9.7, 4.0 },
        new[] { 8.5, 4.6 }, new[] { 6.0, 4.3 }, new[] { 5.0, 4.4 }, new[] { 4.4, 6.4 }, new[] { 2.0, 6.3 },
        new[] { 0.0, 5.5 }, new[] { -2.0, 5.0 }, new[] { -4.0, 5.1 }, new[] { -6.0, 4.8 }, new[] { -7.6, 4.4 },
        new[] { -9.5, 5.5 }, new[] { -11.5, 6.9 }, new[] { -13.5, 8.2 }, new[] { -15.0, 10.0 }, new[] { -16.5, 12.0 },
        new[] { -17.5, 14.7 }, new[] { -16.8, 16.0 }, new[] { -16.2, 19.0 }, new[] { -17.0, 21.0 }, new[] { -16.0, 23.5 },
        new[] { -14.5, 26.0 }, new[] { -13.0, 27.5 }, new[] { -11.0, 28.5 }, new[] { -9.8, 30.0 }, new[] { -9.6, 32.0 },
        new[] { -8.5, 33.3 }, new[] { -6.8, 34.2 },
    };

    private static readonly double[][] MadagascarPolygon =
    {
        new[] { 49.3, -12.0 }, new[] { 50.4, -15.5 }, new[] { 49.8, -18.5 }, new[] { 48.0, -22.0 },
        new[] { 46.5, -25.0 }, new[] { 44.0, -25.5 }, new[] { 43.5, -23.0 }, new[] { 43.2, -20.5 },
        new[] { 44.5, -18.0 }, new[] { 46.0, -15.5 }, new[] { 48.0, -13.2 },
    };

    private static readonly double[][][] LakePolygons =
    {
        new[]
        {
            new[] { 31.7, -0.3 }, new[] { 31.8, 0.5 }, new[] { 32.5, 1.0 }, new[] { 33.5, 1.1 },
            new[] { 34.2, 0.3 }, new[] { 33.9, -0.6 }, new[] { 33.0, -1.3 }, new[] { 32.0, -1.2 },
        },
        new[]
        {
            new[] { 29.2, -3.3 }, new[] { 29.5, -4.5 }, new[] { 30.0, -6.0 }, new[] { 30.5, -7.5 },
            new[] { 30.8, -8.8 }, new[] { 30.4, -9.0 }, new[] { 30.0, -8.0 }, new[] { 29.6, -6.5 },
            new[] { 29.1, -5.0 }, new[] { 29.0, -3.8 },
        },
        new[]
        {
            new[] { 34.0, -9.5 }, new[] { 34.3, -10.5 }, new[] { 34.7, -12.0 }, new[] { 35.0, -13.5 },
            new[] { 35.3, -14.5 }, new[] { 34.9, -14.8 }, new[] { 34.4, -13.5 }, new[] { 34.0, -12.0 },
            new[] { 33.8, -10.5 },
        },
        new[]
        {
            new[] { 13.5, 12.5 }, new[] { 14.0, 13.5 }, new[] { 14.5, 13.2 }, new[] { 14.2, 12.4 },
            new[] { 13.8, 12.3 },
        },
    };

    private static readonly double[][][] RiverLines =
    {
        new[]
        {
            new[] { 32.9, 0.3 }, new[] { 32.5, 2.0 }, new[] { 31.6, 3.8 }, new[] { 31.5, 5.5 },
            new[] { 32.0, 8.0 }, new[] { 32.5, 10.5 }, new[] { 32.9, 12.5 }, new[] { 32.5, 15.5 },
            new[] { 33.0, 18.0 }, new[] { 32.6, 20.0 }, new[] { 32.5, 22.0 }, new[] { 32.9, 24.0 },
            new[] { 32.8, 26.0 }, new[] { 31.2, 29.0 }, new[] { 31.2, 30.0 }, new[] { 31.2, 31.2 },
        },
        new[]
        {
            new[] { 25.5, -6.5 }, new[] { 25.2, -4.5 }, new[] { 23.5, -2.5 }, new[] { 21.0, -1.5 },
            new[] { 19.0, 0.0 }, new[] { 18.0, 2.0 }, new[] { 17.5, 4.0 }, new[] { 16.5, 4.5 },
            new[] { 18.5, 4.5 }, new[] { 20.5, 5.0 }, new[] { 22.5, 5.0 }, new[] { 24.5, 5.5 },
            new[] { 25.5, 4.0 }, new[] { 26.5, 2.0 }, new[] { 27.5, 0.5 }, new[] { 28.5, -2.0 },
        },
    };

    private readonly TcpListener listener;
    private readonly CancellationTokenSource cancellation = new();
    private readonly ConcurrentDictionary<string, byte[]> tileCache = new(StringComparer.Ordinal);
    private readonly object requestLock = new();
    private readonly List<GeographicTileRequest> requests = new();
    private readonly Task acceptLoop;
    private int requestCount;

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    public int RequestCount => Volatile.Read(ref requestCount);

    public int DelayMilliseconds { get; set; }

    public IReadOnlyList<GeographicTileRequest> Requests
    {
        get
        {
            lock (requestLock)
            {
                return requests.ToArray();
            }
        }
    }

    public GeographicTileServer()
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

                string headerText = Encoding.ASCII.GetString(headerBytes.ToArray());
                string[] lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
                string[] requestLine = lines.Length > 0 ? lines[0].Split(' ') : Array.Empty<string>();
                string method = requestLine.Length > 0 ? requestLine[0] : string.Empty;
                string path = requestLine.Length > 1 ? requestLine[1] : string.Empty;
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 1; i < lines.Length; i++)
                {
                    int separator = lines[i].IndexOf(':');
                    if (separator > 0)
                    {
                        headers[lines[i].Substring(0, separator).Trim()] = lines[i].Substring(separator + 1).Trim();
                    }
                }
                lock (requestLock)
                {
                    requests.Add(new GeographicTileRequest { Method = method, Path = path, Headers = headers });
                }
                Interlocked.Increment(ref requestCount);
                if (DelayMilliseconds > 0)
                {
                    await Task.Delay(DelayMilliseconds, cancellation.Token).ConfigureAwait(false);
                }

                if (!TryParseTilePath(path, out int z, out int x, out int y) || !IsValidTile(z, x, y))
                {
                    await WriteResponseAsync(stream, "404 Not Found", "text/plain", Array.Empty<byte>()).ConfigureAwait(false);
                    return;
                }
                byte[] tile = tileCache.GetOrAdd($"{z}/{x}/{y}", _ => RenderTile(z, x, y));
                await WriteResponseAsync(stream, "200 OK", "image/png", tile).ConfigureAwait(false);
            }
        }
        catch
        {
        }
    }

    private static async Task WriteResponseAsync(NetworkStream stream, string status, string contentType, byte[] body)
    {
        string headers = $"HTTP/1.1 {status}\r\nContent-Type: {contentType}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n";
        byte[] headerData = Encoding.ASCII.GetBytes(headers);
        await stream.WriteAsync(headerData, 0, headerData.Length).ConfigureAwait(false);
        if (body.Length > 0)
        {
            await stream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
        }
        await stream.FlushAsync().ConfigureAwait(false);
    }

    private static bool TryParseTilePath(string path, out int z, out int x, out int y)
    {
        z = x = y = 0;
        string clean = path;
        int query = clean.IndexOf('?');
        if (query >= 0)
        {
            clean = clean.Substring(0, query);
        }
        string[] parts = clean.Trim('/').Split('/');
        if (parts.Length < 4)
        {
            return false;
        }
        if (!string.Equals(parts[0], "tiles", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        string file = parts[parts.Length - 1];
        if (!file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        string yText = file.Substring(0, file.Length - 4);
        int tileIndex = parts.Length - 3;
        return int.TryParse(parts[tileIndex], NumberStyles.None, CultureInfo.InvariantCulture, out z)
            && int.TryParse(parts[tileIndex + 1], NumberStyles.None, CultureInfo.InvariantCulture, out x)
            && int.TryParse(yText, NumberStyles.None, CultureInfo.InvariantCulture, out y);
    }

    private static bool IsValidTile(int z, int x, int y)
    {
        if (z < 0 || z > 18)
        {
            return false;
        }
        int count = 1 << z;
        return x >= 0 && x < count && y >= 0 && y < count;
    }

    private static byte[] RenderTile(int z, int x, int y)
    {
        using var bitmap = new SKBitmap(TileSize, TileSize, SKColorType.Rgba8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(new SKColor(0xBF, 0xE3, 0xF2));
            double offsetX = x * TileSize;
            double offsetY = y * TileSize;

            using var landFill = new SKPaint { Color = new SKColor(0xF3, 0xE7, 0xCE), IsAntialias = true, Style = SKPaintStyle.Fill };
            using var landBorder = new SKPaint
            {
                Color = new SKColor(0x7A, 0x65, 0x48),
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = z >= 4 ? 1.4f : 1.0f,
            };
            DrawPolygon(canvas, AfricaPolygon, z, offsetX, offsetY, landFill, landBorder);
            DrawPolygon(canvas, MadagascarPolygon, z, offsetX, offsetY, landFill, landBorder);

            using var lakeFill = new SKPaint { Color = new SKColor(0x7C, 0xC4, 0xE8), IsAntialias = true, Style = SKPaintStyle.Fill };
            using var lakeBorder = new SKPaint
            {
                Color = new SKColor(0x3B, 0x82, 0xA6),
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 0.8f,
            };
            foreach (double[][] lake in LakePolygons)
            {
                DrawPolygon(canvas, lake, z, offsetX, offsetY, lakeFill, lakeBorder);
            }

            using var riverPaint = new SKPaint
            {
                Color = new SKColor(0x4A, 0x90, 0xB8),
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = z >= 4 ? 1.6f : 1.1f,
            };
            foreach (double[][] river in RiverLines)
            {
                DrawPolyline(canvas, river, z, offsetX, offsetY, riverPaint);
            }
        }
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static void DrawPolygon(SKCanvas canvas, double[][] points, int zoom, double offsetX, double offsetY, SKPaint fill, SKPaint border)
    {
        using var path = new SKPath();
        for (int i = 0; i < points.Length; i++)
        {
            (double px, double py) = LonLatToPixel(points[i][0], points[i][1], zoom);
            float x = (float)(px - offsetX);
            float y = (float)(py - offsetY);
            if (i == 0)
            {
                path.MoveTo(x, y);
            }
            else
            {
                path.LineTo(x, y);
            }
        }
        path.Close();
        canvas.DrawPath(path, fill);
        canvas.DrawPath(path, border);
    }

    private static void DrawPolyline(SKCanvas canvas, double[][] points, int zoom, double offsetX, double offsetY, SKPaint paint)
    {
        using var path = new SKPath();
        for (int i = 0; i < points.Length; i++)
        {
            (double px, double py) = LonLatToPixel(points[i][0], points[i][1], zoom);
            float x = (float)(px - offsetX);
            float y = (float)(py - offsetY);
            if (i == 0)
            {
                path.MoveTo(x, y);
            }
            else
            {
                path.LineTo(x, y);
            }
        }
        canvas.DrawPath(path, paint);
    }

    private static (double X, double Y) LonLatToPixel(double lon, double lat, int zoom)
    {
        double clampedLat = Math.Max(-85.05112878, Math.Min(85.05112878, lat));
        double world = TileSize * (1L << zoom);
        double x = (lon + 180.0) / 360.0 * world;
        double sinLat = Math.Sin(clampedLat * Math.PI / 180.0);
        double y = (0.5 - Math.Log((1.0 + sinLat) / (1.0 - sinLat)) / (4.0 * Math.PI)) * world;
        return (x, y);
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
