using AguasMirador.SharedUI.Abstractions;

namespace AguasMirador.SharedUI.Platform;

/// <summary>GPS mock configurable (misma lógica que el simulador del preview PWA).</summary>
public sealed class MockGpsHostService : IGpsHostService
{
	/// <inheritdoc />
	public int DistanciaMetros { get; set; } = 12;

	/// <inheritdoc />
	public int PrecisionMetros { get; set; } = 6;

	/// <inheritdoc />
	public bool EsFakeGps { get; set; }

	/// <inheritdoc />
	public bool PermisoUbicacionTodoElTiempo => true;

	/// <inheritdoc />
	public bool GpsSegundoPlanoActivo { get; set; } = true;
}
