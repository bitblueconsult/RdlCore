using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Microsoft.Reporting.Map.WebForms
{
	/// <summary>
	/// Optional XYZ (slippy-map / OSM-style) tile provider. Offline/static/embedded tiles remain the
	/// default; set a provider with a URL template such as
	/// <c>https://tile.openstreetmap.org/{z}/{x}/{y}.png</c> (or a self-hosted
	/// <c>https://tiles.example.com/{z}/{x}/{y}.png</c>) to fetch network tiles. Requests may carry
	/// a <see cref="UserAgent"/>, custom headers, and basic/bearer authentication, are bounded by
	/// <see cref="TimeoutMilliseconds"/>, and use an in-memory and optional on-disk cache. Failures
	/// are reported through the tile error area rather than thrown. When using a public tile service
	/// such as OpenStreetMap, supply a valid identifying User-Agent and display the provider's
	/// required attribution in the report/application; check the provider's usage policy and prefer
	/// self-hosted tiles for production or high-volume rendering.
	/// </summary>
	public sealed class MapTileProvider
	{
		private static readonly HttpClient Http = new HttpClient();

		private readonly ConcurrentDictionary<string, byte[]> memoryCache = new ConcurrentDictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

		private readonly object memoryCacheLock = new object();

		public static MapTileProvider Default { get; set; }

		public string UrlTemplate { get; set; } = string.Empty;

		public IDictionary<string, string> Headers { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		public string UserAgent { get; set; }

		public string UserName { get; set; }

		public string Password { get; set; }

		public string BearerToken { get; set; }

		public int TimeoutMilliseconds { get; set; } = 10000;

		public string CacheDirectory { get; set; }

		public int MaxMemoryCacheEntries { get; set; } = 512;

		public string Subdomains { get; set; } = "abc";

		public bool IsConfigured => !string.IsNullOrWhiteSpace(UrlTemplate);

		internal string ResolveUrl(int z, int x, int y)
		{
			string url = UrlTemplate ?? string.Empty;
			url = url.Replace("{z}", z.ToString(CultureInfo.InvariantCulture));
			url = url.Replace("{x}", x.ToString(CultureInfo.InvariantCulture));
			url = url.Replace("{y}", y.ToString(CultureInfo.InvariantCulture));
			long invertedY = (1L << z) - 1L - y;
			url = url.Replace("{-y}", invertedY.ToString(CultureInfo.InvariantCulture));
			if (url.IndexOf("{s}", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				string subdomains = string.IsNullOrEmpty(Subdomains) ? "a" : Subdomains;
				char subdomain = subdomains[Math.Abs(x + y) % subdomains.Length];
				url = url.Replace("{s}", subdomain.ToString());
			}
			return url;
		}

		internal byte[] FetchTile(int z, int x, int y, out string error)
		{
			error = null;
			string url = ResolveUrl(z, x, y);
			if (memoryCache.TryGetValue(url, out byte[] cached))
			{
				return cached;
			}
			if (TryReadDiskCache(url, out byte[] diskData))
			{
				StoreMemory(url, diskData);
				return diskData;
			}
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
			foreach (KeyValuePair<string, string> header in Headers)
			{
				request.Headers.TryAddWithoutValidation(header.Key, header.Value);
			}
			if (!string.IsNullOrWhiteSpace(UserAgent))
			{
				request.Headers.Remove("User-Agent");
				request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
			}
			if (!string.IsNullOrEmpty(BearerToken))
			{
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", BearerToken);
			}
			else if (!string.IsNullOrEmpty(UserName))
			{
				string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(UserName + ":" + (Password ?? string.Empty)));
				request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
			}
			int timeout = TimeoutMilliseconds > 0 ? TimeoutMilliseconds : 10000;
			try
			{
				using CancellationTokenSource cancellation = new CancellationTokenSource(timeout);
				using HttpResponseMessage response = Http.Send(request, HttpCompletionOption.ResponseHeadersRead, cancellation.Token);
				if (!response.IsSuccessStatusCode)
				{
					error = $"Tile server returned {(int)response.StatusCode} {response.ReasonPhrase}.";
					return null;
				}
				using Stream stream = response.Content.ReadAsStream(cancellation.Token);
				using MemoryStream memory = new MemoryStream();
				stream.CopyTo(memory);
				byte[] data = memory.ToArray();
				StoreMemory(url, data);
				WriteDiskCache(url, data);
				return data;
			}
			catch (OperationCanceledException)
			{
				error = $"Tile request timed out after {timeout} ms.";
				return null;
			}
			catch (Exception ex)
			{
				error = ex.Message;
				return null;
			}
		}

		private void StoreMemory(string url, byte[] data)
		{
			int maxEntries = MaxMemoryCacheEntries > 0 ? MaxMemoryCacheEntries : 512;
			if (memoryCache.Count >= maxEntries && !memoryCache.ContainsKey(url))
			{
				int toRemove = Math.Max(1, memoryCache.Count / 4);
				foreach (string key in memoryCache.Keys)
				{
					memoryCache.TryRemove(key, out _);
					if (--toRemove <= 0)
					{
						break;
					}
				}
			}
			memoryCache[url] = data;
		}

		private string GetCacheFilePath(string url)
		{
			if (string.IsNullOrEmpty(CacheDirectory))
			{
				return null;
			}
			using SHA256 sha = SHA256.Create();
			byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(url));
			StringBuilder builder = new StringBuilder(hash.Length * 2);
			for (int i = 0; i < hash.Length; i++)
			{
				builder.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
			}
			return System.IO.Path.Combine(CacheDirectory, builder.ToString() + ".tile");
		}

		private bool TryReadDiskCache(string url, out byte[] data)
		{
			data = null;
			try
			{
				string path = GetCacheFilePath(url);
				if (path != null && File.Exists(path))
				{
					data = File.ReadAllBytes(path);
					return data.Length > 0;
				}
			}
			catch (Exception)
			{
			}
			return false;
		}

		private void WriteDiskCache(string url, byte[] data)
		{
			try
			{
				string path = GetCacheFilePath(url);
				if (path != null && data != null && data.Length > 0)
				{
					Directory.CreateDirectory(CacheDirectory);
					lock (memoryCacheLock)
					{
						File.WriteAllBytes(path, data);
					}
				}
			}
			catch (Exception)
			{
			}
		}
	}
}
