namespace AguasMirador.SharedUI.Abstractions;

/// <summary>
/// Abstracción de GPS/check-in. Sin #if ANDROID en Razor; hosts registran la implementación.
/// </summary>
public interface IGpsHostService
{
	/// <summary>Distancia simulada o medida en metros al cliente actual.</summary>
	int DistanciaMetros { get; set; }

	/// <summary>Precisión estimada del fix GPS en metros.</summary>
	int PrecisionMetros { get; set; }

	/// <summary>True si el dispositivo reporta Mock Location / GPS falso.</summary>
	bool EsFakeGps { get; set; }

	/// <summary>Indica si el permiso de ubicación “todo el tiempo” está concedido (mock: siempre true).</summary>
	bool PermisoUbicacionTodoElTiempo { get; }

	/// <summary>Indica si el foreground GPS de jornada está activo (mock: true tras login).</summary>
	bool GpsSegundoPlanoActivo { get; set; }
}
