using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;

namespace AguasMirador.PWA.Shared.Workspace
{
	/// <summary>
	/// Representa una pestaña abierta en el espacio de trabajo dinámico de la PWA.
	/// </summary>
	public class WorkspaceTab
	{
		public Guid Id { get; set; } = Guid.NewGuid();
		public string Icono { get; set; } = string.Empty;
		public string Text { get; set; } = string.Empty;

		/// <summary>
		/// Iniciales cortas (ej. "JM" para Jonathan Mora) que se muestran en móvil en pestañas de detalle.
		/// Vive en WorkspaceTab y nunca dentro de Parameters (regla AGENTS.md).
		/// </summary>
		public string? InicialesMovil { get; set; }

		public Type TipoControl { get; set; } = default!;

		/// <summary>
		/// Only keys that match [Parameter] properties on TipoControl. Do not put tab-identity flags here.
		/// </summary>
		public Dictionary<string, object> Parameters { get; set; } = new();

		public TipoEstadoControl EstadoControl { get; set; }

		/// <summary>Used for tab dedupe (not passed to DynamicComponent).</summary>
		public object? EntityId { get; set; }

		/// <summary>When true, always open a new tab instance.</summary>
		public bool ForceNewTab { get; set; }

		/// <summary>Referencia a DynamicComponent en MainLayout para sincronizar ToolbarSuperior al cambiar de pestaña.</summary>
		public DynamicComponent? DynamicRef { get; set; }

		/// <summary>
		/// Identity used to dedupe tabs: TipoControl | EntityId | mode.
		/// </summary>
		public string GetIdentityKey()
		{
			if (ForceNewTab)
			{
				return Id.ToString();
			}

			var typeName = TipoControl?.FullName ?? string.Empty;
			var entityId = EntityId?.ToString() ?? string.Empty;
			var mode = EstadoControl.ToString();

			if (Parameters != null
				&& Parameters.TryGetValue("EstadoControl", out var estadoParam)
				&& estadoParam != null)
			{
				mode = estadoParam.ToString() ?? mode;
			}

			return $"{typeName}|{entityId}|{mode}";
		}

		/// <summary>
		/// Genera las iniciales en mayúsculas (máx. 2 letras) a partir de un nombre (ej. "Jonathan Mora" → "JM").
		/// </summary>
		public static string CalcularIniciales(string? nombre)
		{
			if (string.IsNullOrWhiteSpace(nombre))
			{
				return "DT";
			}

			var partes = nombre
				.Trim()
				.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.Where(p => char.IsLetterOrDigit(p[0]))
				.ToArray();

			if (partes.Length == 0)
			{
				return "DT";
			}

			if (partes.Length == 1)
			{
				var palabra = partes[0];
				return palabra.Length >= 2
					? palabra[..2].ToUpperInvariant()
					: palabra.ToUpperInvariant();
			}

			return string.Concat(char.ToUpperInvariant(partes[0][0]), char.ToUpperInvariant(partes[1][0]));
		}
	}
}
