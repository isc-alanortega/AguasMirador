namespace AguasMirador.SharedUI.Abstractions;

/// <summary>Cámara de evidencias (foto merma, fachada, refrigerador). Mock: nombre de archivo placeholder.</summary>
public interface IEvidenceCameraService
{
	/// <summary>
	/// Captura evidencia. En mock siempre "toma" una foto con nombre generado.
	/// </summary>
	/// <param name="contexto">Contexto (MERMA, FACHADA, REFRI, ESPACIO_REFRI).</param>
	/// <returns>Nombre/etiqueta del archivo capturado.</returns>
	Task<string> CapturarEvidenciaAsync(string contexto);
}
