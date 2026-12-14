using EngramaCoreStandar.Dapper.Results;
using Microsoft.AspNetCore.Components;
using MudBlazor;

using AguasMirador.PWA.Modules.Clientes.Utiles;
using AguasMirador.PWA.Modules.DashboardInteligencia.Components;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;
using AguasMirador.PWA.Shared.Common;
using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.PWA.Modules.Clientes.Components
{
	/// <summary>
	/// Sub-tab de Preferencia de Sabores/Presentaciones e Historial Cronológico de Pedidos del Cliente.
	/// </summary>
	public partial class TabClienteHistorial : EngramaComponent
	{
		[Inject] private IDialogService DialogService { get; set; } = default!;

		[Parameter, EditorRequired] public MainClientes Main { get; set; } = default!;
		[Parameter, EditorRequired] public DashboardApiService DashboardApi { get; set; } = default!;
		[Parameter, EditorRequired] public int IdCliente { get; set; }
		[Parameter] public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(-29);
		[Parameter] public DateTime FechaFin { get; set; } = DateTime.Today;

		private bool _cargando = true;
		private bool _verTodoHistorico = true;

		private List<ClienteHistorialRow> _rankingSabores = new();
		private List<ClienteHistorialRow> _pedidos = new();
		private List<ClienteHistorialRow> _visitasSinVenta = new();

		/// <inheritdoc />
		protected override async Task OnInitializedAsync()
		{
			await CargarHistorialAsync();
		}

		private async Task CambiarAlcanceAsync(bool verTodo)
		{
			if (_verTodoHistorico == verTodo) return;
			_verTodoHistorico = verTodo;
			await CargarHistorialAsync();
		}

		private async Task CargarHistorialAsync()
		{
			_cargando = true;
			StateHasChanged();

			var dto = new DtoGetClienteHistorial
			{
				iIdEmpresa = 1,
				iIdCliente = IdCliente,
				dtFechaInicio = _verTodoHistorico ? null : FechaInicio,
				dtFechaFin = _verTodoHistorico ? null : FechaFin,
				iTopPedidos = 150
			};

			var res = await Main.PostGetHistorial(dto);
			if (res.Severity == SeverityTag.Error)
			{
				ShowSnake(res);
			}

			_rankingSabores = Main.LstHistorial.Where(r => r.vchTipoRegistro == "RANKING_SABOR").ToList();
			_pedidos = Main.LstHistorial.Where(r => r.vchTipoRegistro == "PEDIDO").ToList();
			_visitasSinVenta = Main.LstHistorial.Where(r => r.vchTipoRegistro == "VISITA_SIN_VENTA").ToList();

			_cargando = false;
			StateHasChanged();
		}

		private async Task AbrirTicketPedidoAsync(int idPedido)
		{
			if (idPedido <= 0) return;
			var parameters = new DialogParameters<PedidoTicketDialog>
			{
				{ x => x.ApiService, DashboardApi },
				{ x => x.iIdPedido, idPedido }
			};
			await DialogService.ShowAsync<PedidoTicketDialog>(
				$"Ticket #{idPedido}",
				parameters,
				new DialogOptions { MaxWidth = MaxWidth.Medium, FullWidth = true });
		}
	}
}
