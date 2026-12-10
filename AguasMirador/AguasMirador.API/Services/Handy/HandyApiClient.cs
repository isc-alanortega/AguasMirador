using System.Globalization;
using System.Net;
using System.Text.Json;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Error HTTP de la API Handy (404 sin format=json, 401 token, etc.).
/// </summary>
public sealed class HandyApiException : Exception
{
	/// <summary>Código HTTP de la respuesta.</summary>
	public int StatusCode { get; }

	/// <summary>URL que falló.</summary>
	public string Url { get; }

	/// <summary>Crea la excepción con status, URL y cuerpo recortado.</summary>
	public HandyApiException(int statusCode, string url, string body)
		: base($"Handy HTTP {statusCode} en {url}: {TrimBody(body)}")
	{
		StatusCode = statusCode;
		Url = url;
	}

	private static string TrimBody(string body)
	{
		if (string.IsNullOrWhiteSpace(body)) return "(sin cuerpo)";
		body = body.Trim();
		return body.Length <= 400 ? body : body[..400] + "…";
	}
}

/// <summary>
/// Cliente HTTP para Handy REST API v2 (Bearer + <c>format=json</c> + paginación + rate limit 429).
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
	/// Quita el prefijo <c>Bearer </c> si el usuario lo pegó en la API key (evita Authorization doble).
	/// </summary>
	public static string NormalizeBearerToken(string? raw)
	{
		var t = (raw ?? string.Empty).Trim();
		if (t.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
		{
			t = t["Bearer ".Length..].Trim();
		}

		return t;
	}

	/// <summary>
	/// Descarga todas las páginas de un recurso Handy y devuelve los elementos del arreglo raíz.
	/// Siempre agrega <c>format=json</c> (requerido en hub.handy.la; sin él responde 404).
	/// </summary>
	/// <param name="baseUrl">Ej. https://hub.handy.la/api/v2</param>
	/// <param name="bearerToken">API token Handy (con o sin prefijo Bearer).</param>
	/// <param name="relativePath">Ej. salesOrder, customer, product, route.</param>
	/// <param name="arrayPropertyName">Nombre del arreglo en JSON (salesOrders, customers…).</param>
	/// <param name="query">Query string (valores crudos). Se fuerza format=json.</param>
	/// <param name="ct">Cancelación.</param>
	/// <exception cref="HandyApiException">Si Handy responde distinto de 2xx (tras reintentos 429).</exception>
	public async Task<IReadOnlyList<JsonElement>> FetchAllAsync(
		string baseUrl,
		string bearerToken,
		string relativePath,
		string arrayPropertyName,
		IDictionary<string, string?>? query,
		CancellationToken ct)
	{
		var token = NormalizeBearerToken(bearerToken);
		if (string.IsNullOrWhiteSpace(token))
		{
			throw new HandyApiException(401, relativePath, "Token Handy vacío.");
		}

		var items = new List<JsonElement>();
		var root = baseUrl.TrimEnd('/');
		// Preferir path sin .json: format=json funciona en todos los recursos (route.json da 404).
		var url = BuildUrl($"{root}/{relativePath.TrimStart('/')}", WithFormatJson(query));

		while (!string.IsNullOrWhiteSpace(url))
		{
			ct.ThrowIfCancellationRequested();
			using var doc = await GetJsonDocumentAsync(url, token, ct);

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
				// Detección flexible si el plural no coincide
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
					url = EnsureFormatJsonOnUrl(nextUrl);
				}
			}
		}

		return items;
	}

	/// <summary>Formatea fecha Handy <c>dd/MM/yyyy HH:mm:ss</c>.</summary>
	public static string FormatHandyDate(DateTime utcOrLocal) =>
		utcOrLocal.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

	private async Task<JsonDocument> GetJsonDocumentAsync(string url, string bearerToken, CancellationToken ct)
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
				throw new HandyApiException(0, url, ex.Message);
			}

			if (response.StatusCode == (HttpStatusCode)429)
			{
				_logger.LogWarning("Handy rate limit 429; waiting 60s (attempt {Attempt})", attempt + 1);
				await Task.Delay(TimeSpan.FromSeconds(60), ct);
				continue;
			}

			var body = await response.Content.ReadAsStringAsync(ct);
			if (!response.IsSuccessStatusCode)
			{
				_logger.LogError("Handy {Status} on {Url}: {Body}", (int)response.StatusCode, url, body);
				throw new HandyApiException((int)response.StatusCode, url, body);
			}

			return JsonDocument.Parse(body);
		}

		throw new HandyApiException(429, url, "Rate limit Handy agotó reintentos.");
	}

	private static Dictionary<string, string?> WithFormatJson(IDictionary<string, string?>? query)
	{
		var dict = query is null
			? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
			: new Dictionary<string, string?>(query, StringComparer.OrdinalIgnoreCase);
		dict["format"] = "json";
		return dict;
	}

	private static string EnsureFormatJsonOnUrl(string url)
	{
		if (url.Contains("format=", StringComparison.OrdinalIgnoreCase))
		{
			return url;
		}

		return url.Contains('?', StringComparison.Ordinal)
			? url + "&format=json"
			: url + "?format=json";
	}

	private static string BuildUrl(string path, IDictionary<string, string?> query)
	{
		var parts = query
			.Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
			.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}");
		return path + "?" + string.Join("&", parts);
	}
}
