using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.ReportViewer.DataVisualization.VisualRegressionTests
{
	internal sealed class FakeTileServer : IDisposable
	{
		internal sealed class RecordedRequest
		{
			internal string Method;
			internal string Path;
			internal Dictionary<string, string> Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		}

		private readonly TcpListener listener;
		private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
		private readonly Task acceptLoop;
		private readonly byte[] body;
		private readonly object sync = new object();
		private readonly List<RecordedRequest> requests = new List<RecordedRequest>();

		internal int StatusCode { get; set; } = 200;

		internal int DelayMilliseconds { get; set; }

		internal int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

		internal IReadOnlyList<RecordedRequest> Requests
		{
			get
			{
				lock (sync)
				{
					return requests.ToArray();
				}
			}
		}

		internal FakeTileServer(byte[] body)
		{
			this.body = body ?? Array.Empty<byte>();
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
					byte[] buffer = new byte[8192];
					MemoryStream headerBytes = new MemoryStream();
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
					string headersText = Encoding.ASCII.GetString(headerBytes.ToArray());
					string[] lines = headersText.Split(new[] { "\r\n" }, StringSplitOptions.None);
					string[] requestLine = lines[0].Split(' ');
					RecordedRequest recorded = new RecordedRequest
					{
						Method = requestLine.Length > 0 ? requestLine[0] : "",
						Path = requestLine.Length > 1 ? requestLine[1] : ""
					};
					for (int i = 1; i < lines.Length; i++)
					{
						int colon = lines[i].IndexOf(':');
						if (colon > 0)
						{
							recorded.Headers[lines[i].Substring(0, colon).Trim()] = lines[i].Substring(colon + 1).Trim();
						}
					}
					lock (sync)
					{
						requests.Add(recorded);
					}
					if (DelayMilliseconds > 0)
					{
						await Task.Delay(DelayMilliseconds, cancellation.Token).ConfigureAwait(false);
					}
					if (StatusCode == 200)
					{
						string responseHeaders = $"HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n";
						byte[] headerData = Encoding.ASCII.GetBytes(responseHeaders);
						await stream.WriteAsync(headerData, 0, headerData.Length, cancellation.Token).ConfigureAwait(false);
						await stream.WriteAsync(body, 0, body.Length, cancellation.Token).ConfigureAwait(false);
					}
					else
					{
						string responseHeaders = $"HTTP/1.1 {StatusCode} Error\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
						byte[] headerData = Encoding.ASCII.GetBytes(responseHeaders);
						await stream.WriteAsync(headerData, 0, headerData.Length, cancellation.Token).ConfigureAwait(false);
					}
				}
			}
			catch
			{
			}
		}

		public void Dispose()
		{
			cancellation.Cancel();
			listener.Stop();
			try
			{
				acceptLoop.Wait(1000);
			}
			catch
			{
			}
			cancellation.Dispose();
		}
	}
}
