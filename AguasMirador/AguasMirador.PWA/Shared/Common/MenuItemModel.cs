using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace AguasMirador.PWA.Shared.Common
{
	/// <summary>
	/// Representa un botón de acción en la barra superior del Workspace (ToolbarSuperior).
	/// </summary>
	public class MenuItemModel
	{
		public string Text { get; set; } = string.Empty;
		public string Icon { get; set; } = string.Empty;
		public Color Color { get; set; } = Color.Primary;
		public Variant Variant { get; set; } = Variant.Filled;
		public string? Tooltip { get; set; }
		public EventCallback Action { get; set; }
	}
}
