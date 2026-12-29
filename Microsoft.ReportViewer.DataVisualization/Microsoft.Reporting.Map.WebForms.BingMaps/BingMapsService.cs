using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization.Json;
using System.Threading.Tasks;

namespace Microsoft.Reporting.Map.WebForms.BingMaps
{
	internal sealed class BingMapsService
	{
		private static readonly HttpClient Http = new HttpClient();

		public static Response GetImageryMetadata(ImageryMetadataRequest imageryRequest)
		{
			using HttpResponseMessage response = Http.GetAsync(imageryRequest.GetRequestUrl()).GetAwaiter().GetResult();
			return ReadResponse(response);
		}

		public static IAsyncResult GetImageryMetadataAsync(ImageryMetadataRequest imageryRequest, Action<Response> clientCallback, Action<Exception> clientErrorCallback)
		{
			return GetImageryMetadataAsyncCore(imageryRequest, clientCallback, clientErrorCallback);
		}

		private static async Task<Response> GetImageryMetadataAsyncCore(ImageryMetadataRequest imageryRequest, Action<Response> clientCallback, Action<Exception> clientErrorCallback)
		{
			try
			{
				using HttpResponseMessage response = await Http.GetAsync(imageryRequest.GetRequestUrl()).ConfigureAwait(continueOnCapturedContext: false);
				Response response2 = ReadResponse(response);
				if (response2 != null)
				{
					clientCallback(response2);
				}
				else
				{
					clientErrorCallback(new Exception("Error parsing Bing Maps Response"));
				}
				return response2;
			}
			catch (Exception ex)
			{
				clientErrorCallback(ex);
				return null;
			}
		}

		private static Response ReadResponse(HttpResponseMessage httpResponse)
		{
			if (httpResponse.StatusCode == HttpStatusCode.OK)
			{
				DataContractJsonSerializer dataContractJsonSerializer = new DataContractJsonSerializer(typeof(Response));
				using Stream stream = httpResponse.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
				return dataContractJsonSerializer.ReadObject(stream) as Response;
			}
			return null;
		}
	}
}
