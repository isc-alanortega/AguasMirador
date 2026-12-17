namespace AguasMirador.SharedUI.Abstractions;

/// <summary>Conectividad de red (online / modo Sierra offline).</summary>
public interface IConnectivityHostService
{
	/// <summary>True si hay red utilizable.</summary>
	bool EstaEnLinea { get; set; }

	/// <summary>Etiqueta corta para UI (ej. "4G EN LÍNEA", "SIN RED").</summary>
	string EtiquetaEstado { get; }
}
