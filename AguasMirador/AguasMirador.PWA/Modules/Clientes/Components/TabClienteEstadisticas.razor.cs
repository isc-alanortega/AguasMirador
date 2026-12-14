using EngramaCoreStandar.Dapper.Results;
using Microsoft.AspNetCore.Components;
using MudBlazor;

using AguasMirador.PWA.Modules.Clientes.Utiles;
using AguasMirador.PWA.Shared.Common;
using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.PWA.Modules.Clientes.Components
{
	/// <summary>
	/// Sub-tab de Estadísticas y Tendencia del Cliente ("¿Compra más o menos?"):
	/// KPIs vs. periodo previo sin falsos ceros, ciclo de recompra, gráfica temporal y detector de cambios por sabor/presentación.
	/// </summary>
	public partial class TabClienteEstadisticas : EngramaComponent
	{
		[Parameter, EditorRequired] public MainClientes Main { get; set; } = default!;
		[Parameter, EditorRequired] public int IdCliente { get; set; }
		[Parameter] public DateTime FechaInicioInicial { get; set; } = DateTime.Today.AddDays(-29);
		[Parameter] public DateTime FechaFinInicial { get; set; } = DateTime.Today;
		[Parameter] public string PeriodoInicial { get; set; } = "30D";

		private bool _cargando = true;
		private string _periodoClave = "30D";
		private string _agrupacion = "SEMANA";
		private DateTime? _fechaInicio;
		private DateTime? _fechaFin;
		private bool _verEnLitros;

		private ClienteEvolucionRow? _kpi;
		private List<ClienteEvolucionRow> _serie = new();
		private List<ClienteEvolucionRow> _cambiosProducto = new();

		private List<ChartSeries<double>> _chartSeries = new();
		private string[] _chartLabels = Array.Empty<string>();
		private readonly BarChartOptions _chartOptions = new()
		{
			ChartPalette = ["#F27A1A", "#0284C7", "#5E9E28"]
		};

		private string EtiquetaAgrupacion => _agrupacion switch
		{
			"DIA" => "Por día",
			"MES" => "Por mes",
			_ => "Por semana"
		};

		/// <inheritdoc />
		protected override async Task OnInitializedAsync()
		{
			_periodoClave = string.IsNullOrWhiteSpace(PeriodoInicial) ? "30D" : PeriodoInicial;
			_fechaInicio = FechaInicioInicial;
			_fechaFin = FechaFinInicial;
			if (_periodoClave is "ANIO" or "HIST")
			{
				_agrupacion = "MES";
			}

			await CargarEvolucionAsync();
		}

		private Variant PeriodoVariant(string clave) =>
			_periodoClave == clave ? Variant.Filled : Variant.Outlined;

		private Variant AgrupVariant(string clave) =>
			_agrupacion == clave ? Variant.Filled : Variant.Outlined;

		private async Task CambiarPeriodoAsync(string clave)
		{
			_periodoClave = clave;
			var hoy = DateTime.Today;
			switch (clave)
			{
				case "30D":
					_fechaInicio = hoy.AddDays(-29);
					_fechaFin = hoy;
					_agrupacion = "SEMANA";
					break;
				case "TRIM":
					_fechaInicio = hoy.AddDays(-89);
					_fechaFin = hoy;
					_agrupacion = "SEMANA";
					break;
				case "ANIO":
					_fechaInicio = new DateTime(hoy.Year, 1, 1);
					_fechaFin = hoy;
					_agrupacion = "MES";
					break;
				case "HIST":
					_agrupacion = "MES";
					break;
			}

			await CargarEvolucionAsync();
		}

		private async Task CambiarAgrupacionAsync(string agrup)
		{
			if (_agrupacion == agrup) return;
			_agrupacion = agrup;
			await CargarEvolucionAsync();
		}

		private async Task OnInicioChangedAsync(DateTime? fecha)
		{
			_fechaInicio = fecha;
			await CargarEvolucionAsync();
		}

		private async Task OnFinChangedAsync(DateTime? fecha)
		{
			_fechaFin = fecha;
			await CargarEvolucionAsync();
		}

		private void CambiarMetricaGrafica(bool verLitros)
		{
			_verEnLitros = verLitros;
			ConstruirGrafica();
		}

		private async Task CargarEvolucionAsync()
		{
			_cargando = true;
			StateHasChanged();

			var dto = new DtoGetClienteEvolucionYMix
			{
				iIdEmpresa = 1,
				iIdCliente = IdCliente,
				dtFechaInicio = (_fechaInicio ?? DateTime.Today.AddDays(-29)).Date,
				dtFechaFin = (_fechaFin ?? DateTime.Today).Date,
				vchAgrupacion = _agrupacion,
				bHistorico = _periodoClave == "HIST"
			};

			var res = await Main.PostGetEvolucionYMix(dto);
			if (res.Severity == SeverityTag.Error)
			{
				ShowSnake(res);
			}

			_kpi = Main.LstEvolucion.FirstOrDefault(r => r.vchTipoRegistro == "KPI_PERIODO");
			_serie = Main.LstEvolucion.Where(r => r.vchTipoRegistro == "SERIE").OrderBy(r => r.dtFechaBucket).ToList();
			_cambiosProducto = Main.LstEvolucion.Where(r => r.vchTipoRegistro == "CAMBIO_PRODUCTO").ToList();

			ConstruirGrafica();
			_cargando = false;
			StateHasChanged();
		}

		private void ConstruirGrafica()
		{
			_chartLabels = _serie.Select(s => s.vchEtiqueta).ToArray();
			_chartOptions.XAxisLabelRotation = _chartLabels.Length > 8 ? 35 : 0;

			if (_serie.Count == 0)
			{
				_chartSeries = new();
				return;
			}

			_chartSeries =
			[
				new ChartSeries<double>
				{
					Name = _verEnLitros ? "Litros comprados (L)" : "Compra ($)",
					Data = _serie.Select(s => (double)(_verEnLitros ? s.dcLitrosActual : s.mImporteActual)).ToArray(),
					TooltipTitleFormat = "{{X_VALUE}}",
					TooltipSubtitleFormat = _verEnLitros ? "Litros: {{Y_VALUE}} L" : "Compra: ${{Y_VALUE}}",
					TooltipYValueFormat = _verEnLitros ? "N1" : "N0"
				}
			];
		}

		private static Color ColorEstadoCambio(string estado) => estado switch
		{
			"DEJO_DE_PEDIR" => Color.Error,
			"BAJO" => Color.Warning,
			"SUBIO" => Color.Success,
			"NUEVO_SABOR" => Color.Info,
			_ => Color.Default
		};

		private static string TextoEstadoCambio(ClienteEvolucionRow row) => row.vchEstadoCambio switch
		{
			"DEJO_DE_PEDIR" => "Dejó de pedir",
			"BAJO" => row.bTienePeriodoPrevio ? $"Bajó {row.dcVariacionPct:N0}%" : "Bajó",
			"SUBIO" => row.bTienePeriodoPrevio ? $"Subió +{row.dcVariacionPct:N0}%" : "Subió",
			"NUEVO_SABOR" => "Nuevo sabor",
			"IGUAL" => "Igual",
			_ => $"{row.dcParticipacionPct:N0}% del mix"
		};
	}
}
