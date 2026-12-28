using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal sealed class TileLoadResult
	{
		internal IChartImage[,] Images;

		internal string[,] Errors;
	}

	internal sealed class TileCacheEntry
	{
		internal byte[] Data;

		internal string Error;
	}

	internal static class TileHttpLoader
	{
		private static readonly HttpClient Client = new HttpClient();

		internal static byte[] Download(string url, int timeoutMilliseconds, out string error)
		{
			error = null;
			try
			{
				using CancellationTokenSource timeout = new CancellationTokenSource(timeoutMilliseconds > 0 ? timeoutMilliseconds : 10000);
				using HttpResponseMessage response = Client.GetAsync(url, timeout.Token).GetAwaiter().GetResult();
				if (!response.IsSuccessStatusCode)
				{
					error = $"Tile server returned {(int)response.StatusCode} {response.ReasonPhrase}.";
					return null;
				}
				using Stream stream = response.Content.ReadAsStream(timeout.Token);
				using MemoryStream memory = new MemoryStream();
				stream.CopyTo(memory);
				return memory.ToArray();
			}
			catch (OperationCanceledException)
			{
				error = SR.TileServerRequestTimeout(timeoutMilliseconds);
				return null;
			}
			catch (Exception ex)
			{
				error = ex.Message;
				return null;
			}
		}
	}
}
