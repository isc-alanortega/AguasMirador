using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveCliente — upsert de Cliente espejo Handy; resuelve zona/categoría por id Handy.
	/// </summary>
	public class spSaveCliente
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveCliente"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public string vchOwner { get; set; } = string.Empty;
			public string vchDireccion { get; set; } = string.Empty;
			public string vchColonia { get; set; } = string.Empty;
			public string vchCiudad { get; set; } = string.Empty;
			public string vchCodigoPostal { get; set; } = string.Empty;
			public decimal dcLatitud { get; set; }
			public decimal dcLongitud { get; set; }
			public long biIdHandyZona { get; set; }
			public long biIdHandyCategoria { get; set; }
			public decimal mLimiteCredito { get; set; }
			public int iDiasCredito { get; set; }
			public bool bProspecto { get; set; }
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
			/// <summary>Fecha de alta UTC; null => el SP guarda 1900-01-01.</summary>
			public DateTime? dtAltaUtc { get; set; }
			public string vchTelefono { get; set; } = string.Empty;
			public string vchEmail { get; set; } = string.Empty;
			public decimal mSaldo { get; set; }
			public string vchPriceListCode { get; set; } = string.Empty;
			public long biIdHandyPriceList { get; set; }
			public string vchRfc { get; set; } = string.Empty;
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdCliente { get; set; }
		}
	}
}
