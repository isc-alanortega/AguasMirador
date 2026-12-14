namespace AguasMirador.Share.DtoModels.Clientes
{
	/// <summary>
	/// Solicitud para asignar o actualizar el giro comercial de un cliente en TAMIA.ClienteSegmento (TAMIA.spSaveClienteGiro).
	/// </summary>
	public class DtoSaveClienteGiro
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del cliente a clasificar.</summary>
		public int iIdCliente { get; set; }

		/// <summary>Nombre del giro comercial (vacío o 'Sin giro' elimina la clasificación manual).</summary>
		public string vchGiro { get; set; } = string.Empty;

		/// <summary>Canal comercial ('HORECA' por defecto).</summary>
		public string vchCanal { get; set; } = "HORECA";
	}
}
