namespace AguasMirador.Share.Objects.Clientes
{
	/// <summary>
	/// Respuesta al asignar o limpiar manualmente el giro comercial de un cliente en TAMIA.ClienteSegmento (TAMIA.spSaveClienteGiro).
	/// </summary>
	public class ClienteGiroResult
	{
		public int iIdCliente { get; set; }
		public string vchGiro { get; set; } = string.Empty;
		public bool bTieneGiroManual { get; set; }
	}
}
