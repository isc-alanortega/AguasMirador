using AguasMirador.SharedUI.Models;

namespace AguasMirador.SharedUI.Services;

/// <summary>
/// Sesión del repartidor en la app móvil mock (PIN, cliente en visita, simulador de campo).
/// Notifica a layout/páginas para que el cierre de sesión oculte la barra inferior.
/// </summary>
public sealed class MovilSessionState
{
	/// <summary>Se dispara al iniciar o cerrar sesión.</summary>
	public event Action? OnSessionChanged;

	/// <summary>Id del usuario REPARTIDOR autenticado; 0 = sin sesión.</summary>
	public int IdRepartidorActivo { get; private set; }

	/// <summary>Nombre mostrado en barra de estado.</summary>
	public string NombreRepartidor { get; private set; } = string.Empty;

	/// <summary>Cliente con check-in válido en curso.</summary>
	public ClienteOperativoMock? ClienteEnVisita { get; set; }

	/// <summary>True cuando el usuario ya pasó el login PIN.</summary>
	public bool Autenticado => IdRepartidorActivo > 0;

	/// <summary>Inicia sesión local del repartidor.</summary>
	public void IniciarSesion(int idUsuario, string nombre)
	{
		IdRepartidorActivo = idUsuario;
		NombreRepartidor = nombre ?? string.Empty;
		ClienteEnVisita = null;
		OnSessionChanged?.Invoke();
	}

	/// <summary>Cierra sesión local y limpia visita en curso.</summary>
	public void CerrarSesion()
	{
		IdRepartidorActivo = 0;
		NombreRepartidor = string.Empty;
		ClienteEnVisita = null;
		OnSessionChanged?.Invoke();
	}
}
