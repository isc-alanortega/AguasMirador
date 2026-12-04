using System.Globalization;
using System.Net;
using System.Text.Json;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Cliente HTTP para Handy REST API v2 (Bearer + paginación + rate limit 429).
/// </summary>
public sealed class HandyApiClient
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	private readonly IHttpClientFactory _httpClientFactory;
	private readonly ILogger<HandyApiClient> _logger;

	/// <summary>Nombre del HttpClient tipado en DI.</summary>
	public const string HttpClientName = "HandyApi";

	/// <summary>
	/// Inicializa el cliente con factory e logger.
	/// </summary>
	public HandyApiClient(IHttpClientFactory httpClientFactory, ILogger<HandyApiClient> logger)
	{
		_httpClientFactory = httpClientFactory;
		_logger = logger;
	}

	/// <summary>
	/// Descarga todas las páginas de un recurso Handy y devuelve los elementos del arreglo raíz.
	/// </summary>
	/// <param name="baseUrl">Ej. https://hub.handy.la/api/v2</param>
	/// <param name="bearerToken">API token Handy.</param>
	/// <param name="relativePath">Ej. salesOrder, customer, product.</param>
	/// <param name="arrayPropertyName">Nombre del arreglo en JSON (salesOrders, customers…).</param>
	/// <param name="query">Query string sin encode (valores crudos).</param>
	/// <param name="ct">Cancelación.</param>
	public async Task<IReadOnlyList<JsonElement>> FetchAllAsync(
		string baseUrl,
		string bearerToken,
		string relativePath,
		string arrayPropertyName,
		IDictionary<string, string?>? query,
		CancellationToken ct)
	{
		var items = new List<JsonElement>();
		var root = baseUrl.TrimEnd('/');
		var url = BuildUrl($"{root}/{relativePath.TrimStart('/')}", query);

		while (!string.IsNullOrWhiteSpace(url))
		{
			ct.ThrowIfCancellationRequested();
			using var doc = await GetJsonDocumentAsync(url, bearerToken, ct);
			if (doc is null)
			{
				break;
			}

			var rootEl = doc.RootElement;
			if (rootEl.TryGetProperty(arrayPropertyName, out var arr) && arr.ValueKind == JsonValueKind.Array)
			{
				foreach (var el in arr.EnumerateArray())
				{
					items.Add(el.Clone());
				}
			}
			else
			{
				// Algunos listados usan el plural del path; intentar detección flexible
				foreach (var prop in rootEl.EnumerateObject())
				{
					if (prop.Value.ValueKind == JsonValueKind.Array
						&& !string.Equals(prop.Name, "pagination", StringComparison.OrdinalIgnoreCase))
					{
						foreach (var el in prop.Value.EnumerateArray())
						{
							items.Add(el.Clone());
						}

						break;
					}
				}
			}

			url = null;
			if (rootEl.TryGetProperty("pagination", out var pagination)
				&& pagination.TryGetProperty("nextPage", out var next)
				&& next.ValueKind == JsonValueKind.String)
			{
				var nextUrl = next.GetString();
				if (!string.IsNullOrWhiteSpace(nextUrl))
				{
					url = nextUrl;
				}
			}
		}

		return items;
	}

	/// <summary>Formatea fecha Handy <c>dd/MM/yyyy HH:mm:ss</c>.</summary>
	public static string FormatHandyDate(DateTime utcOrLocal) =>
		utcOrLocal.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

	private async Task<JsonDocument?> GetJsonDocumentAsync(string url, string bearerToken, CancellationToken ct)
	{
		const int maxRetries = 3;
		for (var attempt = 0; attempt < maxRetries; attempt++)
		{
			var client = _httpClientFactory.CreateClient(HttpClientName);
			using var request = new HttpRequestMessage(HttpMethod.Get, url);
			request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
			request.Headers.Accept.ParseAdd("application/json");

			HttpResponseMessage response;
			try
			{
				response = await client.SendAsync(request, ct);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Handy HTTP error calling {Url}", url);
				return null;
			}

			if (response.StatusCode == (HttpStatusCode)429)
			{
				_logger.LogWarning("Handy rate limit 429; waiting 60s (attempt {Attempt})", attempt + 1);
				await Task.Delay(TimeSpan.FromSeconds(60), ct);
				continue;
			}

			if (!response.IsSuccessStatusCode)
			{
				var body = await response.Content.ReadAsStringAsync(ct);
				_logger.LogError("Handy {Status} on {Url}: {Body}", (int)response.StatusCode, url, body);
				return null;
			}

			await using var stream = await response.Content.ReadAsStreamAsync(ct);
			return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
		}

		return null;
	}

	private static string BuildUrl(string path, IDictionary<string, string?>? query)
	{
		if (query is null || query.Count == 0)
		{
			return path;
		}

		var parts = query
			.Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
			.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}");
		return path + "?" + string.Join("&", parts);
	}
}
