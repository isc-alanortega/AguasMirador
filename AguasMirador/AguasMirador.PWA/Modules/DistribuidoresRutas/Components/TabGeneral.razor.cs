using AguasMirador.Share.Objects.DistribuidoresRutas;

using Microsoft.AspNetCore.Components;

namespace AguasMirador.PWA.Modules.DistribuidoresRutas.Components;

/// <summary>
/// Sub-pestaña 1 del detalle de distribuidor: KPIs ejecutivos de operación y mix de sabores/presentaciones.
/// </summary>
public partial class TabGeneral : ComponentBase
{
	private bool _verTodosProductos;

	/// <summary>Fila resumen PERFIL con los indicadores del distribuidor en el rango activo.</summary>
	[Parameter]
	public DistribuidorPerfilRow? Perfil { get; set; }

	/// <summary>Listado de sabores y presentaciones vendidas en el periodo.</summary>
	[Parameter]
	public IReadOnlyList<DistribuidorPerfilRow> Productos { get; set; } = Array.Empty<DistribuidorPerfilRow>();

	/// <summary>Fecha inicial del periodo consultado.</summary>
	[Parameter]
	public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(-29);

	/// <summary>Fecha final del periodo consultado.</summary>
	[Parameter]
	public DateTime FechaFin { get; set; } = DateTime.Today;

	private int DiasPeriodo => Math.Max(1, (FechaFin.Date - FechaInicio.Date).Days + 1);

	private string RangoAnteriorTexto
	{
		get
		{
			var prevFin = FechaInicio.Date.AddDays(-1);
			var prevIni = FechaInicio.Date.AddDays(-DiasPeriodo);
			return prevIni.Date == prevFin.Date
				? $"{prevIni:dd/MM}"
				: $"{prevIni:dd/MM}–{prevFin:dd/MM}";
		}
	}

	private int SaboresDistintosCount =>
		Productos
			.Select(p => (p.vchSabor ?? string.Empty).Trim())
			.Where(s => !string.IsNullOrWhiteSpace(s))
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.Count();

	private IReadOnlyList<DistribuidorPerfilRow> ProductosOrdenados =>
		Productos
			.OrderByDescending(p => p.mVentaNeta)
			.ThenByDescending(p => p.dcLitros)
			.ToList();

	private void AlternarVerTodos() => _verTodosProductos = !_verTodosProductos;
}
