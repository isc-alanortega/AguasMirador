namespace AguasMirador.API.Services.Handy;

/// <summary>Resultado HTTP de un GET de probe (sin excepción).</summary>
public sealed class HandyProbeHttpResult
{
	/// <summary>URL final llamada.</summary>
	public string Url { get; init; } = string.Empty;

	/// <summary>Código HTTP (0 = error de red).</summary>
	public int StatusCode { get; init; }

	/// <summary>Filas detectadas en el arreglo (o 1 si es objeto con datos).</summary>
	public int RowCount { get; init; }

	/// <summary>Mensaje de error si falló.</summary>
	public string Error { get; init; } = string.Empty;

	/// <summary>Muestra JSON (hasta N ítems).</summary>
	public string SampleJson { get; init; } = string.Empty;

	/// <summary>Campos no vacíos del primer ítem (csv).</summary>
	public string PopulatedFields { get; init; } = string.Empty;

	/// <summary>True si HTTP 2xx y hay al menos una fila/dato.</summary>
	public bool HasData => StatusCode is >= 200 and < 300 && RowCount > 0;
}
