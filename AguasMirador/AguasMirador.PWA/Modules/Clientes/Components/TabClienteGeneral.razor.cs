using System.Globalization;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Components;

using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.PWA.Modules.Clientes.Components
{
	/// <summary>
	/// Sub-tab General del Expediente del Cliente: Ficha comercial, edición de giro en TAMIA.ClienteSegmento,
	/// logística de atención (repartidor, días L..D, efectividad de visitas) y mapa interactivo Leaflet.
	/// </summary>
	public partial class TabClienteGeneral : ComponentBase
	{
		private static readonly string[] DefaultGirosSugeridos =
		[
			"Restaurantes",
			"Gorditas / Taquerías",
			"Loncherías / Cenadurías",
			"Abarrotes / Misceláneas",
			"Escuelas / Cafeterías",
			"Hoteles",
			"Carnicerías / Comida",
			"Particular"
		];

		private ClienteMapaLeaflet? _mapaRef;
		private bool _editandoGiro;
		private bool _guardandoGiro;
		private string _giroCapturado = string.Empty;

		/// <summary>Fila FICHA del expediente del cliente.</summary>
		[Parameter, EditorRequired] public ClienteExpedienteRow Ficha { get; set; } = new();

		/// <summary>Matriz de 7 días (Lunes..Domingo) con conteos de visitas.</summary>
		[Parameter] public IReadOnlyList<ClienteExpedienteRow> DiasSemana { get; set; } = Array.Empty<ClienteExpedienteRow>();

		/// <summary>Desglose de resultados/motivos de visita registrados al cliente.</summary>
		[Parameter] public IReadOnlyList<ClienteExpedienteRow> MotivosVisita { get; set; } = Array.Empty<ClienteExpedienteRow>();

		/// <summary>Catálogo combinado de giros disponibles.</summary>
		[Parameter] public IReadOnlyList<string> CatalogoGiros { get; set; } = Array.Empty<string>();

		/// <summary>Callback para persistir el nuevo giro comercial del cliente.</summary>
		[Parameter] public EventCallback<string> OnGuardarGiro { get; set; }

		/// <summary>Callback para abrir la pestaña de detalle del distribuidor asignado.</summary>
		[Parameter] public EventCallback<(int IdUsuario, string Nombre)> OnAbrirDistribuidor { get; set; }

		private IEnumerable<string> GirosSugeridos =>
			DefaultGirosSugeridos
				.Concat(CatalogoGiros)
				.Where(g => !string.IsNullOrWhiteSpace(g) && !string.Equals(g, "Sin giro", StringComparison.OrdinalIgnoreCase))
				.Distinct(StringComparer.OrdinalIgnoreCase);

		private string DireccionCompleta =>
			string.Join(", ",
				new[] { Ficha.vchDireccion, Ficha.vchColonia, Ficha.vchCiudad, Ficha.vchCodigoPostal }
					.Where(s => !string.IsNullOrWhiteSpace(s)));

		private string WhatsAppUrl
		{
			get
			{
				if (string.IsNullOrWhiteSpace(Ficha.vchTelefono)) return string.Empty;
				var digits = Regex.Replace(Ficha.vchTelefono, @"\D", "");
				if (digits.Length < 10) return string.Empty;
				if (digits.Length == 10) digits = "52" + digits;
				return $"https://wa.me/{digits}";
			}
		}

		private string GoogleMapsUrl =>
			string.Create(CultureInfo.InvariantCulture,
				$"https://www.google.com/maps/search/?api=1&query={Ficha.dcLatitud:F6},{Ficha.dcLongitud:F6}");

		private void ToggleEditarGiro()
		{
			_editandoGiro = !_editandoGiro;
			if (_editandoGiro)
			{
				_giroCapturado = Ficha.vchGiro == "Sin giro" ? string.Empty : Ficha.vchGiro;
			}
		}

		private void CancelarEdicionGiro()
		{
			_editandoGiro = false;
		}

		private async Task GuardarGiroAsync()
		{
			if (!OnGuardarGiro.HasDelegate) return;
			_guardandoGiro = true;
			try
			{
				await OnGuardarGiro.InvokeAsync(_giroCapturado?.Trim() ?? string.Empty);
				_editandoGiro = false;
			}
			finally
			{
				_guardandoGiro = false;
			}
		}

		private async Task RecentrarMapaAsync()
		{
			if (_mapaRef is not null)
			{
				await _mapaRef.RecentrarAsync();
			}
		}
	}
}
