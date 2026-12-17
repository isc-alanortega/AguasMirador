using AguasMirador.PWA.Shared.Common;
using System;
using System.Collections.Generic;

namespace AguasMirador.PWA.Shared.Workspace
{
    public class WorkspaceService
    {
        public event Action<WorkspaceTab> OnMenuTabSelected;
        public void AddComponenteTab(WorkspaceTab tab)
        {
            OnMenuTabSelected?.Invoke(tab);
        }

        public event Action MenuChanged;
        private List<MenuItemModel> _currentMenuItems = new List<MenuItemModel>();
        public IReadOnlyList<MenuItemModel> CurrentMenuItems => _currentMenuItems;
        
        public void SetMenuItems(List<MenuItemModel> menuItems)
        {
            _currentMenuItems = menuItems;
            MenuChanged?.Invoke();
        }

        public event Action<string, string> TabNameChanged;
        public void SetCurrentTabName(string tabName, string iconText)
        {
            TabNameChanged?.Invoke(tabName, iconText);
        }

        public event Action<TipoEstadoControl> TabStateChanged;
        public void SetCurrentTabState(TipoEstadoControl tabState)
        {
            TabStateChanged?.Invoke(tabState);
        }

        public event Action<bool> CloseCurrentTab;
        public void SetCloseCurrentTab(bool withWarning = false)
        {
            CloseCurrentTab?.Invoke(withWarning);
        }

        /// <summary>Evento para solicitar abrir el módulo de Inteligencia Comercial en el Workspace.</summary>
        public event Action? OnInteligenciaComercialRequest;

        /// <summary>Solicita abrir o enfocar la pestaña de Inteligencia Comercial.</summary>
        public void RequestInteligenciaComercial() => OnInteligenciaComercialRequest?.Invoke();

        /// <summary>Evento para solicitar abrir el módulo de Distribuidores y Rutas en el Workspace.</summary>
        public event Action? OnDistribuidoresRutasRequest;

        /// <summary>Solicita abrir o enfocar la pestaña de Distribuidores y Rutas.</summary>
        public void RequestDistribuidoresRutas() => OnDistribuidoresRutasRequest?.Invoke();

        /// <summary>Evento para solicitar abrir el catálogo/galería de Clientes en el Workspace.</summary>
        public event Action? OnClientesRequest;

        /// <summary>Solicita abrir o enfocar la pestaña de Galería de Clientes.</summary>
        public void RequestClientes() => OnClientesRequest?.Invoke();

        /// <summary>Evento para solicitar abrir el expediente individual de un cliente en nueva pestaña.</summary>
        public event Action<int, string>? OnClienteExpedienteRequest;

        /// <summary>Solicita abrir o enfocar la pestaña del Expediente Completo de un cliente.</summary>
        public void RequestClienteExpediente(int iIdCliente, string vchNombre) =>
            OnClienteExpedienteRequest?.Invoke(iIdCliente, vchNombre);

        /// <summary>Evento para volver a la portada principal conservando las pestañas activas.</summary>
        public event Action? OnHomeRequest;

        /// <summary>Solicita mostrar la portada de Inicio.</summary>
        public void RequestHome() => OnHomeRequest?.Invoke();

        /// <summary>Evento para solicitar abrir el diálogo flotante de Módulos del Sistema desde cualquier vista.</summary>
        public event Action? OnOpenMenuHubRequest;

        /// <summary>Solicita abrir el diálogo flotante de Módulos del Sistema.</summary>
        public void RequestOpenMenuHub() => OnOpenMenuHubRequest?.Invoke();

        // === Eventos de Módulos Operativos Fase 2 (Mocks Reemplazo Handy — Sección 8) ===
        public event Action? OnAdministracionOperativaRequest;
        public void RequestAdministracionOperativa() => OnAdministracionOperativaRequest?.Invoke();

        public event Action? OnAlmacenCargasRequest;
        public void RequestAlmacenCargas() => OnAlmacenCargasRequest?.Invoke();

        public event Action? OnAppMovilRepartidorRequest;
        public void RequestAppMovilRepartidor() => OnAppMovilRepartidorRequest?.Invoke();

        public event Action? OnOptimizadorRutasRequest;
        public void RequestOptimizadorRutas() => OnOptimizadorRutasRequest?.Invoke();

        public event Action? OnCreditoCobranzaRequest;
        public void RequestCreditoCobranza() => OnCreditoCobranzaRequest?.Invoke();

        public event Action? OnProduccionIaRequest;
        public void RequestProduccionIa() => OnProduccionIaRequest?.Invoke();

        public event Action? OnActivosComodatoRequest;
        public void RequestActivosComodato() => OnActivosComodatoRequest?.Invoke();
    }
}
