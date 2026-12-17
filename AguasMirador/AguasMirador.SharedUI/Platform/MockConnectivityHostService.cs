using AguasMirador.SharedUI.Abstractions;

namespace AguasMirador.SharedUI.Platform;

/// <summary>Conectividad mock (modo Sierra = offline).</summary>
public sealed class MockConnectivityHostService : IConnectivityHostService
{
	/// <inheritdoc />
	public bool EstaEnLinea { get; set; } = true;

	/// <inheritdoc />
	public string EtiquetaEstado => EstaEnLinea ? "4G EN LÍNEA" : "SIN RED · Cola Offline";
}
