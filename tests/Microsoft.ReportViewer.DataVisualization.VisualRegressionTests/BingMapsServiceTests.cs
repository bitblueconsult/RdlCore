using System;
using System.Text;
using System.Threading;
using Microsoft.Reporting.Map.WebForms.BingMaps;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.DataVisualization.VisualRegressionTests
{
	[TestClass]
	public class BingMapsServiceTests
	{
		private const string MetadataJson = "{\"copyright\":\"Test copyright\",\"statusCode\":200,\"statusDescription\":\"OK\",\"authenticationResultCode\":\"ValidCredentials\",\"resourceSets\":[{\"estimatedTotal\":1,\"resources\":[{\"__type\":\"ImageryMetadata:http://schemas.microsoft.com/search/local/ws/rest/v1\",\"imageHeight\":256,\"imageWidth\":256,\"imageUrl\":\"http://example.invalid/tiles/{subdomain}/{quadkey}.png\",\"imageUrlSubdomains\":[\"t0\"],\"zoomMax\":21,\"zoomMin\":1}]}]}";

		[TestMethod]
		public void GetImageryMetadata_UsesHttpClientAndParsesResponse()
		{
			byte[] body = Encoding.UTF8.GetBytes(MetadataJson);
			using var server = new FakeTileServer(body);
			string previousBaseUrl = ImageryMetadataRequest.BaseUrl;
			try
			{
				ImageryMetadataRequest.BaseUrl = $"http://127.0.0.1:{server.Port}/";
				var request = new ImageryMetadataRequest
				{
					BingMapsKey = "test-key",
					ImagerySet = ImageryMetadataRequest.ImageryType.Road,
					IncludeImageryProviders = true,
					UseHTTPS = true
				};

				Response response = BingMapsService.GetImageryMetadata(request);

				Assert.IsNotNull(response);
				Assert.AreEqual("Test copyright", response.Copyright);
				Assert.AreEqual(200, response.StatusCode);
				Assert.IsNotNull(response.ResourceSets);
				Assert.AreEqual(1, response.ResourceSets.Length);
				Assert.AreEqual("http://example.invalid/tiles/{subdomain}/{quadkey}.png", response.ResourceSets[0].Resources[0] is ImageryMetadata metadata ? metadata.ImageUrl : null);
				Assert.AreEqual(1, server.Requests.Count);
				StringAssert.StartsWith(server.Requests[0].Path, "/Road?");
				StringAssert.Contains(server.Requests[0].Path, "key=test-key");
				StringAssert.Contains(server.Requests[0].Path, "clientApi=SSRS");
			}
			finally
			{
				ImageryMetadataRequest.BaseUrl = previousBaseUrl;
			}
		}

		[TestMethod]
		public void GetImageryMetadataAsync_UsesHttpClientAndInvokesCallback()
		{
			byte[] body = Encoding.UTF8.GetBytes(MetadataJson);
			using var server = new FakeTileServer(body);
			string previousBaseUrl = ImageryMetadataRequest.BaseUrl;
			try
			{
				ImageryMetadataRequest.BaseUrl = $"http://127.0.0.1:{server.Port}/";
				var request = new ImageryMetadataRequest
				{
					BingMapsKey = "async-key",
					ImagerySet = ImageryMetadataRequest.ImageryType.Road
				};
				using var completed = new ManualResetEventSlim();
				Response received = null;
				Exception error = null;

				IAsyncResult asyncResult = BingMapsService.GetImageryMetadataAsync(request, response =>
				{
					received = response;
					completed.Set();
				}, exception =>
				{
					error = exception;
					completed.Set();
				});

				Assert.IsNotNull(asyncResult);
				Assert.IsTrue(completed.Wait(TimeSpan.FromSeconds(10)), "Async metadata callback should complete.");
				Assert.IsNull(error);
				Assert.IsNotNull(received);
				Assert.AreEqual("Test copyright", received.Copyright);
				Assert.AreEqual(1, server.Requests.Count);
				StringAssert.Contains(server.Requests[0].Path, "key=async-key");
			}
			finally
			{
				ImageryMetadataRequest.BaseUrl = previousBaseUrl;
			}
		}

		[TestMethod]
		public void GetImageryMetadataAsync_NonOkStatusInvokesErrorCallback()
		{
			using var server = new FakeTileServer(Array.Empty<byte>()) { StatusCode = 503 };
			string previousBaseUrl = ImageryMetadataRequest.BaseUrl;
			try
			{
				ImageryMetadataRequest.BaseUrl = $"http://127.0.0.1:{server.Port}/";
				var request = new ImageryMetadataRequest
				{
					BingMapsKey = "error-key",
					ImagerySet = ImageryMetadataRequest.ImageryType.Road
				};
				using var completed = new ManualResetEventSlim();
				Exception error = null;

				BingMapsService.GetImageryMetadataAsync(request, _ => completed.Set(), exception =>
				{
					error = exception;
					completed.Set();
				});

				Assert.IsTrue(completed.Wait(TimeSpan.FromSeconds(10)), "Async metadata error callback should complete.");
				Assert.IsNotNull(error);
				StringAssert.Contains(error.Message, "Error parsing Bing Maps Response");
			}
			finally
			{
				ImageryMetadataRequest.BaseUrl = previousBaseUrl;
			}
		}
	}
}
