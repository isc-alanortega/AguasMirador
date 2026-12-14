using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Results;
using EngramaCoreStandar.Servicios;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

using AguasMirador.PWA.Shared.Common;
using AguasMirador.Share.DtoModels.Reportes;
using AguasMirador.Share.Objects.Reportes;

namespace AguasMirador.PWA.Shared.Reportes
{
	/// <summary>
	/// Servicio cliente Engrama (Main*) para generar y descargar reportes ejecutivos (PDF / Excel)
	/// y preparar el envío por correo desde la barra de acciones (<c>ToolbarSuperior</c>).
	/// </summary>
	public class MainReportes
	{
		private const string Url = "api/Reportes";

		private readonly IHttpService _httpService;
		private readonly IValidaServicioService _validaServicioService;

		/// <summary>Último archivo generado por PostGenerar.</summary>
		public ReporteArchivoResult? UltimoArchivo { get; private set; }

		/// <summary>Última respuesta de PostEnviarCorreo.</summary>
		public ReporteCorreoResult? UltimoCorreo { get; private set; }

		/// <summary>Inicializa el servicio de reportes.</summary>
		public MainReportes(IHttpService httpService, IValidaServicioService validaServicioService)
		{
			_httpService = httpService;
			_validaServicioService = validaServicioService;
		}

		/// <summary>Solicita a la API la generación de un reporte PDF o Excel.</summary>
		public async Task<SeverityMessage> PostGenerar(DtoGenerarReporte dto)
		{
			var response = await _httpService.Post<DtoGenerarReporte, Response<ReporteArchivoResult>>(
				$"{Url}/PostGenerar", dto);

			UltimoArchivo = null;
			return _validaServicioService.ValidadionServicio(response,
				onSuccess: data => UltimoArchivo = data);
		}

		/// <summary>Solicita a la API el envío por correo electrónico del reporte en PDF, Excel o ambos.</summary>
		public async Task<SeverityMessage> PostEnviarCorreo(DtoEnviarReporteCorreo dto)
		{
			var response = await _httpService.Post<DtoEnviarReporteCorreo, Response<ReporteCorreoResult>>(
				$"{Url}/PostEnviarCorreo", dto);

			UltimoCorreo = null;
			return _validaServicioService.ValidadionServicio(response,
				onSuccess: data => UltimoCorreo = data);
		}

		/// <summary>
		/// Genera el archivo en 1 clic (PDF o Excel) y dispara la descarga nativa en el navegador.
		/// </summary>
		public async Task DescargarEnUnClicAsync(
			DtoGenerarReporte dto,
			string formato,
			IJSRuntime js,
			Helpers.LoadingState loading,
			ISnackbar snackbar)
		{
			dto.vchFormato = formato;
			loading.Show();
			try
			{
				var msg = await PostGenerar(dto);
				if (msg.Severity == SeverityTag.Error || UltimoArchivo is null || string.IsNullOrWhiteSpace(UltimoArchivo.vchBase64))
				{
					snackbar.Add(string.IsNullOrWhiteSpace(msg.vchMessage) ? "No se pudo generar el reporte." : msg.vchMessage, Severity.Error);
					return;
				}

				await js.InvokeVoidAsync(
					"miradorDownloadBase64",
					UltimoArchivo.vchNombreArchivo,
					UltimoArchivo.vchContentType,
					UltimoArchivo.vchBase64);

				snackbar.Add($"Descargado: {UltimoArchivo.vchNombreArchivo}", Severity.Success);
			}
			finally
			{
				loading.Hide();
			}
		}

		/// <summary>
		/// Abre el diálogo preparado para enviar el reporte por correo electrónico (con adjuntos PDF, Excel o ambos).
		/// </summary>
		public static async Task AbrirDialogoCorreoAsync(
			IDialogService dialogService,
			DtoGenerarReporte dto,
			string tituloReporte,
			string? correoSugerido = null)
		{
			var parameters = new DialogParameters<EnviarReporteCorreoDialog>
			{
				{ x => x.Reporte, dto },
				{ x => x.TituloReporte, tituloReporte },
				{ x => x.CorreoSugerido, correoSugerido }
			};

			var options = new DialogOptions
			{
				CloseOnEscapeKey = true,
				NoHeader = true,
				MaxWidth = MaxWidth.Small,
				FullWidth = true,
				BackgroundClass = "mirador-hub-backdrop"
			};

			await dialogService.ShowAsync<EnviarReporteCorreoDialog>(string.Empty, parameters, options);
		}

		/// <summary>
		/// Construye los 3 botones estándar para la barra de acciones (<c>ToolbarSuperior</c>):
		/// 1) Descargar PDF (1 clic), 2) Descargar Excel (1 clic) y 3) Enviar correo.
		/// </summary>
		public static List<MenuItemModel> CrearBotonesBarraAcciones(
			object receptor,
			Func<Task> onDescargarPdf,
			Func<Task> onDescargarExcel,
			Func<Task> onAbrirCorreo,
			string nombreContexto)
		{
			return
			[
				new MenuItemModel
				{
					Text = "Descargar PDF",
					Tooltip = $"Descargar {nombreContexto} en PDF ejecutivo (1 clic)",
					Icon = Icons.Material.Rounded.PictureAsPdf,
					Color = Color.Tertiary,
					Variant = Variant.Filled,
					Action = EventCallback.Factory.Create(receptor, onDescargarPdf)
				},
				new MenuItemModel
				{
					Text = "Descargar Excel",
					Tooltip = $"Descargar {nombreContexto} en Excel (.xlsx) multi-hoja (1 clic)",
					Icon = Icons.Material.Rounded.TableView,
					Color = Color.Success,
					Variant = Variant.Filled,
					Action = EventCallback.Factory.Create(receptor, onDescargarExcel)
				},
				new MenuItemModel
				{
					Text = "Enviar correo",
					Tooltip = $"Preparar envío de {nombreContexto} por correo electrónico",
					Icon = Icons.Material.Rounded.ForwardToInbox,
					Color = Color.Primary,
					Variant = Variant.Outlined,
					Action = EventCallback.Factory.Create(receptor, onAbrirCorreo)
				}
			];
		}
	}
}
