namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Espejo C# de <c>TAMIA.DTIaHallazgo</c>. El nombre de clase debe coincidir con el UDTT
	/// porque Engrama arma TypeName como <c>{schema}.{elementType.Name}</c>.
	/// </summary>
	public class DTIaHallazgo
	{
		public int iOrden { get; set; }
		public string vchSeccion { get; set; } = string.Empty;
		public string vchSeveridad { get; set; } = string.Empty;
		public string vchCategoria { get; set; } = string.Empty;
		public string vchTexto { get; set; } = string.Empty;
		public string vchEntidadTipo { get; set; } = string.Empty;
		public int iIdEntidad { get; set; }
	}
}
