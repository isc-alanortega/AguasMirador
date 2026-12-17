using AguasMirador.SharedUI.Models;
using AguasMirador.Share.Objects.DistribuidoresRutas;

namespace AguasMirador.SharedUI.Services;

/// <summary>
/// Motor central de estado y flujos mock en memoria para la Segunda Fase (Sección 8 de PLAN-MAESTRO-002).
/// Conecta de punta a punta el Backoffice PWA y el Simulador de App Móvil sin realizar llamadas HTTP al API ni tocar SQL TAMIA.
/// </summary>
public sealed class MiradorMovilMockService
{
    private const double LatPlantaMirador = 25.0439;
    private const double LngPlantaMirador = -105.4192;

    public event Action? OnStateChanged;

    public ReglasGobiernoMovilMock ReglasMovil { get; } = new();
    public List<UsuarioOperativoMock> Usuarios { get; } = new();
    public List<CamionUnidadMock> Unidades { get; } = new();
    public List<ZonaOperativaMock> Zonas { get; } = new();
    public List<ProductoOperativoMock> Productos { get; } = new();
    public List<MotivoOperativoMock> Motivos { get; } = new();
    public List<KardexMovimientoMock> Kardex { get; } = new();
    public List<RutaCargaCamionMock> CargasRuta { get; } = new();
    public List<ClienteOperativoMock> ClientesRuta { get; } = new();
    public List<CreditoMovimientoMock> MovimientosCredito { get; } = new();
    public List<PinAutorizacionCreditoMock> PinesCredito { get; } = new();
    public List<OperacionColaOfflineMock> ColaOfflineMovil { get; } = new();
    public List<AlertaGpsCampoMock> AlertasGps { get; } = new();
    public List<ProduccionSkuPlanMock> PlanProduccionActual { get; } = new();
    public List<ActivoComodatoMock> ActivosComodato { get; } = new();
    public List<SolicitudComodatoMock> SolicitudesComodato { get; } = new();
    public List<BitacoraFotoComodatoMock> BitacoraFotosComodato { get; } = new();

    // Estado global de Planificación IA y YoY
    public string EscenarioClimaSeleccionado { get; private set; } = "CALOR_31C"; // CALOR_31C | TEMPLADO_24C | FRIO_LLUVIA_15C
    public decimal TempMaxMananaC { get; private set; } = 31.0m;
    public int ProbabilidadLluviaMananaPct { get; private set; } = 10;
    public string EstatusOrdenProduccionManana { get; private set; } = "SUGERIDO_IA"; // SUGERIDO_IA | ORDEN_APROBADA | PRODUCIDO_EN_CAMARA
    public bool HistoricoContable2025Cargado { get; private set; } = true;
    public ModoComparativaTemporal ModoComparativaGlobal { get; private set; } = ModoComparativaTemporal.MismoMesAnioAnteriorYoY;

    public MiradorMovilMockService()
    {
        InicializarDatosSemillaElMirador();
        RecalcularPronosticoProduccionIA(EscenarioClimaSeleccionado);
    }

    private void NotifyChanged() => OnStateChanged?.Invoke();

    public void CambiarModoComparativaGlobal(ModoComparativaTemporal modo)
    {
        ModoComparativaGlobal = modo;
        NotifyChanged();
    }

    public void SimularImportacionHistorico2025(bool cargado)
    {
        HistoricoContable2025Cargado = cargado;
        NotifyChanged();
    }

    // =========================================================================
    // 1. MÓDULO 1: ADMINISTRACIÓN, CATÁLOGOS Y REGLAS OPERATIVAS MÓVILES
    // =========================================================================
    public (bool Ok, string Mensaje) GuardarUsuario(UsuarioOperativoMock draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Nombre))
            return (false, "El nombre completo del usuario es obligatorio.");
        if (string.IsNullOrWhiteSpace(draft.Username))
            return (false, "El usuario de acceso es obligatorio.");
        if (string.IsNullOrWhiteSpace(draft.PinOffline) || draft.PinOffline.Trim().Length != 4 || !draft.PinOffline.All(char.IsDigit))
            return (false, "El PIN offline móvil debe tener exactamente 4 dígitos numéricos.");

        if (draft.IdUsuario <= 0)
        {
            draft.IdUsuario = Usuarios.Count == 0 ? 1 : Usuarios.Max(u => u.IdUsuario) + 1;
            Usuarios.Add(ClonarUsuario(draft));
            NotifyChanged();
            return (true, $"Usuario '{draft.Nombre}' registrado con rol {draft.Rol}.");
        }

        var idx = Usuarios.FindIndex(u => u.IdUsuario == draft.IdUsuario);
        if (idx < 0) return (false, "No se encontró el usuario a editar.");
        Usuarios[idx] = ClonarUsuario(draft);
        NotifyChanged();
        return (true, $"Perfil de '{draft.Nombre}' actualizado.");
    }

    public (bool Ok, string Mensaje) GuardarUnidad(CamionUnidadMock draft)
    {
        if (string.IsNullOrWhiteSpace(draft.NumeroEconomico))
            return (false, "Ingresa el número económico de la unidad (ej. CAM-05).");
        if (string.IsNullOrWhiteSpace(draft.Placas))
            return (false, "Las placas del vehículo son obligatorias.");
        if (draft.CapacidadBotellasEq1L < 50)
            return (false, "La capacidad mínima debe ser al menos de 50 botellas equivalentes.");

        if (draft.IdUnidad <= 0)
        {
            draft.IdUnidad = Unidades.Count == 0 ? 1 : Unidades.Max(u => u.IdUnidad) + 1;
            Unidades.Add(new CamionUnidadMock
            {
                IdUnidad = draft.IdUnidad,
                NumeroEconomico = draft.NumeroEconomico.Trim().ToUpperInvariant(),
                Descripcion = draft.Descripcion.Trim(),
                Placas = draft.Placas.Trim().ToUpperInvariant(),
                CapacidadBotellasEq1L = draft.CapacidadBotellasEq1L,
                IdUsuarioHabitual = draft.IdUsuarioHabitual,
                CajaRefrigerada = draft.CajaRefrigerada,
                Activo = draft.Activo
            });
            NotifyChanged();
            return (true, $"Unidad '{draft.NumeroEconomico}' dada de alta.");
        }

        var existente = Unidades.FirstOrDefault(u => u.IdUnidad == draft.IdUnidad);
        if (existente is null) return (false, "No se encontró la unidad.");
        existente.NumeroEconomico = draft.NumeroEconomico.Trim().ToUpperInvariant();
        existente.Descripcion = draft.Descripcion.Trim();
        existente.Placas = draft.Placas.Trim().ToUpperInvariant();
        existente.CapacidadBotellasEq1L = draft.CapacidadBotellasEq1L;
        existente.IdUsuarioHabitual = draft.IdUsuarioHabitual;
        existente.CajaRefrigerada = draft.CajaRefrigerada;
        existente.Activo = draft.Activo;
        NotifyChanged();
        return (true, $"Unidad '{existente.NumeroEconomico}' actualizada.");
    }

    public (bool Ok, string Mensaje) GuardarZona(ZonaOperativaMock draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Nombre))
            return (false, "El nombre de la zona es obligatorio.");
        if (draft.RadioGeocercaMetros < 10 || draft.RadioGeocercaMetros > 300)
            return (false, "El radio de geocerca por zona debe estar entre 10 m y 300 m.");

        if (draft.IdZona <= 0)
        {
            draft.IdZona = Zonas.Count == 0 ? 1 : Zonas.Max(z => z.IdZona) + 1;
            Zonas.Add(new ZonaOperativaMock
            {
                IdZona = draft.IdZona,
                Nombre = draft.Nombre.Trim(),
                MunicipioCabecera = string.IsNullOrWhiteSpace(draft.MunicipioCabecera) ? "Santiago Papasquiaro" : draft.MunicipioCabecera.Trim(),
                RadioGeocercaMetros = draft.RadioGeocercaMetros,
                ClientesActivos = draft.ClientesActivos,
                DiasVisita = string.IsNullOrWhiteSpace(draft.DiasVisita) ? "Lun, Jue" : draft.DiasVisita.Trim(),
                EsRutaSierraSinRed = draft.EsRutaSierraSinRed,
                Activa = draft.Activa
            });
            NotifyChanged();
            return (true, $"Zona '{draft.Nombre}' agregada con geocerca de {draft.RadioGeocercaMetros} m.");
        }

        var z = Zonas.FirstOrDefault(x => x.IdZona == draft.IdZona);
        if (z is null) return (false, "Zona no encontrada.");
        z.Nombre = draft.Nombre.Trim();
        z.MunicipioCabecera = draft.MunicipioCabecera.Trim();
        z.RadioGeocercaMetros = draft.RadioGeocercaMetros;
        z.DiasVisita = draft.DiasVisita.Trim();
        z.EsRutaSierraSinRed = draft.EsRutaSierraSinRed;
        z.Activa = draft.Activa;
        NotifyChanged();
        return (true, $"Zona '{z.Nombre}' actualizada.");
    }

    public (bool Ok, string Mensaje) GuardarProductoPrecio(ProductoOperativoMock draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Codigo) || string.IsNullOrWhiteSpace(draft.Descripcion))
            return (false, "Código y descripción del producto son obligatorios.");
        if (draft.PrecioListaGeneral <= 0)
            return (false, "El precio de Lista General LP003 debe ser mayor a $0.00.");
        if (draft.CostoProduccion < 0 || draft.CostoProduccion >= draft.PrecioListaGeneral)
            return (false, "El costo de producción debe ser positivo y menor al precio de venta.");

        if (draft.IdProducto <= 0)
        {
            draft.IdProducto = Productos.Count == 0 ? 1 : Productos.Max(p => p.IdProducto) + 1;
            Productos.Add(ClonarProducto(draft));
            RecalcularPronosticoProduccionIA(EscenarioClimaSeleccionado);
            return (true, $"Producto '{draft.Descripcion}' dado de alta con precio ${draft.PrecioListaGeneral:N2}.");
        }

        var idx = Productos.FindIndex(p => p.IdProducto == draft.IdProducto);
        if (idx < 0) return (false, "Producto no encontrado.");
        Productos[idx] = ClonarProducto(draft);
        NotifyChanged();
        return (true, $"Precios y atributos de '{draft.Descripcion}' guardados en LP003.");
    }

    public (bool Ok, string Mensaje) GuardarMotivo(MotivoOperativoMock draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Descripcion))
            return (false, "La descripción del motivo es obligatoria.");

        if (draft.IdMotivo <= 0)
        {
            draft.IdMotivo = Motivos.Count == 0 ? 1 : Motivos.Max(m => m.IdMotivo) + 1;
            draft.Codigo = string.IsNullOrWhiteSpace(draft.Codigo) ? $"MOT-{draft.IdMotivo:00}" : draft.Codigo.Trim();
            Motivos.Add(new MotivoOperativoMock
            {
                IdMotivo = draft.IdMotivo,
                Categoria = draft.Categoria,
                Codigo = draft.Codigo,
                Descripcion = draft.Descripcion.Trim(),
                ExigeFotoEvidencia = draft.ExigeFotoEvidencia,
                Activo = draft.Activo
            });
            NotifyChanged();
            return (true, $"Motivo '{draft.Descripcion}' agregado.");
        }

        var m = Motivos.FirstOrDefault(x => x.IdMotivo == draft.IdMotivo);
        if (m is null) return (false, "Motivo no localizado.");
        m.Categoria = draft.Categoria;
        m.Descripcion = draft.Descripcion.Trim();
        m.ExigeFotoEvidencia = draft.ExigeFotoEvidencia;
        m.Activo = draft.Activo;
        NotifyChanged();
        return (true, $"Motivo '{m.Descripcion}' actualizado.");
    }

    public (bool Ok, string Mensaje) GuardarReglasGobiernoMovil(ReglasGobiernoMovilMock nuevas)
    {
        if (nuevas.RadioGeocercaUrbanoM < 10 || nuevas.RadioGeocercaUrbanoM > 250)
            return (false, "El radio de geocerca urbano debe ubicarse entre 10 m y 250 m.");
        if (nuevas.IntervaloGpsSegundos < 10)
            return (false, "El intervalo mínimo de muestreo GPS es de 10 segundos para proteger batería.");

        ReglasMovil.RadioGeocercaUrbanoM = nuevas.RadioGeocercaUrbanoM;
        ReglasMovil.RadioGeocercaSierraM = nuevas.RadioGeocercaSierraM;
        ReglasMovil.PoliticaFueraGeocerca = nuevas.PoliticaFueraGeocerca;
        ReglasMovil.BloquearFakeGpsMockLocation = nuevas.BloquearFakeGpsMockLocation;
        ReglasMovil.HoraInicioGps = nuevas.HoraInicioGps;
        ReglasMovil.HoraFinGps = nuevas.HoraFinGps;
        ReglasMovil.IntervaloGpsSegundos = nuevas.IntervaloGpsSegundos;
        ReglasMovil.FotoObligatoriaEnMerma = nuevas.FotoObligatoriaEnMerma;
        ReglasMovil.FotoObligatoriaAltaProspecto = nuevas.FotoObligatoriaAltaProspecto;
        ReglasMovil.BloquearVentaSiExcedeCredito = nuevas.BloquearVentaSiExcedeCredito;
        ReglasMovil.PermitirDesbloqueoPinOffline = nuevas.PermitirDesbloqueoPinOffline;
        ReglasMovil.DiasFrecuenciaFotoRefri = nuevas.DiasFrecuenciaFotoRefri;
        ReglasMovil.DiasAlertaComodatoSinCompra = nuevas.DiasAlertaComodatoSinCompra;
        NotifyChanged();
        return (true, $"Políticas móviles actualizadas (Geocerca activa: {ReglasMovil.RadioGeocercaUrbanoM} m urbano / {ReglasMovil.RadioGeocercaSierraM} m sierra).");
    }

    // =========================================================================
    // 2. MÓDULO 2: CÁMARA FRÍA, ASIGNACIÓN DE CARGAS Y LIQUIDACIÓN CIEGA
    // =========================================================================
    public (bool Ok, string Mensaje) RegistrarMovimientoAlmacen(int idProducto, string tipoMovimiento, int cantidad, string observacion)
    {
        var prod = Productos.FirstOrDefault(p => p.IdProducto == idProducto);
        if (prod is null) return (false, "Selecciona un sabor/presentación válido.");
        if (cantidad <= 0) return (false, "La cantidad de botellas debe ser mayor a 0.");

        int delta = tipoMovimiento switch
        {
            "ENTRADA_PRODUCCION" => cantidad,
            "AJUSTE_POSITIVO" => cantidad,
            "BAJA_MERMA_PLANTA" => -cantidad,
            _ => cantidad
        };

        if (delta < 0 && prod.StockCamaraFria + delta < 0)
            return (false, $"Stock insuficiente en Cámara Fría para '{prod.Descripcion}' (Disponible: {prod.StockCamaraFria}).");

        prod.StockCamaraFria += delta;
        if (tipoMovimiento == "BAJA_MERMA_PLANTA")
        {
            prod.StockCuartoMerma += cantidad;
        }

        Kardex.Insert(0, new KardexMovimientoMock
        {
            IdMovimiento = Kardex.Count + 1,
            FechaHora = DateTime.Now,
            IdProducto = prod.IdProducto,
            ProductoNombre = prod.Descripcion,
            Ubicacion = "CAMARA_FRIA",
            Tipo = tipoMovimiento,
            Cantidad = delta,
            SaldoResultante = prod.StockCamaraFria,
            Responsable = "Elena Saucedo (Almacén)",
            Observacion = string.IsNullOrWhiteSpace(observacion) ? "Registro operativo en Cámara Fría" : observacion.Trim()
        });

        RecalcularPronosticoProduccionIA(EscenarioClimaSeleccionado);
        return (true, $"Movimiento aplicado: {prod.Descripcion} ahora tiene {prod.StockCamaraFria} uds en Cámara Fría.");
    }

    public (bool Ok, string Mensaje) AsignarCargaCamion(int idChofer, int idUnidad, string zona, string tipoCarga, Dictionary<int, int> cantidadesPorProducto)
    {
        var chofer = Usuarios.FirstOrDefault(u => u.IdUsuario == idChofer);
        var unidad = Unidades.FirstOrDefault(u => u.IdUnidad == idUnidad);
        if (chofer is null || unidad is null)
            return (false, "Selecciona tanto al distribuidor como al camión asignado.");

        var seleccionados = cantidadesPorProducto.Where(kv => kv.Value > 0).ToList();
        if (seleccionados.Count == 0)
            return (false, "Captura al menos un sabor con cantidad mayor a 0 botellas.");

        foreach (var kv in seleccionados)
        {
            var prod = Productos.First(p => p.IdProducto == kv.Key);
            if (kv.Value > prod.StockCamaraFria)
                return (false, $"Stock insuficiente en Cámara Fría para '{prod.Descripcion}': solicitaste {kv.Value} y solo hay {prod.StockCamaraFria}.");
        }

        var lineas = new List<RutaCargaLineaMock>();
        foreach (var kv in seleccionados)
        {
            var prod = Productos.First(p => p.IdProducto == kv.Key);
            prod.StockCamaraFria -= kv.Value;

            Kardex.Insert(0, new KardexMovimientoMock
            {
                IdMovimiento = Kardex.Count + 1,
                FechaHora = DateTime.Now,
                IdProducto = prod.IdProducto,
                ProductoNombre = prod.Descripcion,
                Ubicacion = "CAMARA_FRIA",
                Tipo = "SALIDA_CARGA_RUTA",
                Cantidad = -kv.Value,
                SaldoResultante = prod.StockCamaraFria,
                Responsable = "Elena Saucedo",
                Observacion = $"Carga {tipoCarga} -> {chofer.Nombre} ({unidad.NumeroEconomico})"
            });

            lineas.Add(new RutaCargaLineaMock
            {
                IdProducto = prod.IdProducto,
                Codigo = prod.Codigo,
                Producto = prod.Descripcion,
                Presentacion = prod.Presentacion,
                LitrosUnidad = prod.LitrosPorUnidad,
                PrecioUnitario = prod.PrecioListaGeneral,
                CantidadAsignada = kv.Value,
                CantidadAceptada = 0
            });
        }

        var idNueva = CargasRuta.Count == 0 ? 1 : CargasRuta.Max(c => c.IdRutaCarga) + 1;
        var folio = $"CRG-{DateTime.Today:yyyyMMdd}-{idNueva:00}";
        CargasRuta.Insert(0, new RutaCargaCamionMock
        {
            IdRutaCarga = idNueva,
            Folio = folio,
            FechaOperacion = DateTime.Today,
            IdUsuarioChofer = chofer.IdUsuario,
            NombreChofer = chofer.Nombre,
            IdUnidad = unidad.IdUnidad,
            NombreUnidad = $"{unidad.NumeroEconomico} · {unidad.Descripcion}",
            ZonaPrincipal = zona,
            TipoCarga = tipoCarga,
            Estatus = "NOTIFICADA",
            HoraAsignacion = DateTime.Now,
            Lineas = lineas
        });

        RecalcularPronosticoProduccionIA(EscenarioClimaSeleccionado);
        return (true, $"Carga {folio} ({lineas.Sum(l => l.CantidadAsignada)} botellas) enviada por notificación Push a {chofer.Nombre}.");
    }

    public (bool Ok, string Mensaje) ResponderCargaDesdeMovil(int idRutaCarga, bool aceptada, string observacion)
    {
        var carga = CargasRuta.FirstOrDefault(c => c.IdRutaCarga == idRutaCarga);
        if (carga is null) return (false, "Carga no encontrada.");

        if (!aceptada && string.IsNullOrWhiteSpace(observacion))
            return (false, "Indica el motivo o diferencia encontrada al rechazar/observar la carga.");

        carga.HoraRespuestaChofer = DateTime.Now;
        carga.ObservacionChofer = observacion?.Trim() ?? string.Empty;

        if (aceptada)
        {
            carga.Estatus = "ACEPTADA";
            foreach (var l in carga.Lineas)
            {
                l.CantidadAceptada = l.CantidadAsignada;
            }
            NotifyChanged();
            return (true, $"Carga {carga.Folio} aceptada. Inventario a bordo activado y servicio GPS en 2do plano iniciado.");
        }

        carga.Estatus = "OBSERVADA";
        foreach (var l in carga.Lineas)
        {
            var prod = Productos.FirstOrDefault(p => p.IdProducto == l.IdProducto);
            if (prod is not null)
            {
                prod.StockCamaraFria += l.CantidadAsignada;
            }
        }
        NotifyChanged();
        return (true, $"Carga {carga.Folio} marcada con observación y devuelta a Cámara Fría para revisión.");
    }

    public (bool Ok, string Mensaje) CerrarLiquidacionCiega(
        int idRutaCarga,
        Dictionary<int, int> conteoSanoAnden,
        Dictionary<int, int> conteoMermaAnden,
        decimal efectivoEntregado,
        decimal transferenciasVerificadas)
    {
        var carga = CargasRuta.FirstOrDefault(c => c.IdRutaCarga == idRutaCarga);
        if (carga is null) return (false, "No se encontró la corrida de ruta a liquidar.");
        if (efectivoEntregado < 0 || transferenciasVerificadas < 0)
            return (false, "Los importes de arqueo no pueden ser negativos.");

        int faltanteTotalBotellas = 0;
        decimal cargoFaltantePesos = 0m;

        foreach (var l in carga.Lineas)
        {
            int esperadoSanoEnCamion = Math.Max(0, l.DisponibleEnCamion + l.CantidadDevueltaSana);
            int fisicoSano = conteoSanoAnden.GetValueOrDefault(l.IdProducto, esperadoSanoEnCamion);
            int fisicoMerma = conteoMermaAnden.GetValueOrDefault(l.IdProducto, l.CantidadMermaReportada);

            int diferenciaFaltante = Math.Max(0, (esperadoSanoEnCamion + l.CantidadMermaReportada) - (fisicoSano + fisicoMerma));
            faltanteTotalBotellas += diferenciaFaltante;
            cargoFaltantePesos += diferenciaFaltante * l.PrecioUnitario;

            var prod = Productos.FirstOrDefault(p => p.IdProducto == l.IdProducto);
            if (prod is not null)
            {
                prod.StockCamaraFria += fisicoSano;
                prod.StockCuartoMerma += fisicoMerma;
            }
        }

        decimal efectivoEsperado = carga.VentaEfectivoAcumulada + carga.CobranzaEfectivoRutasPrevias;
        carga.EfectivoContadoLiquidador = efectivoEntregado;
        carga.TransferenciasVerificadasLiquidador = transferenciasVerificadas;
        carga.DiferenciaEfectivo = (efectivoEntregado - efectivoEsperado) + (transferenciasVerificadas - carga.VentaTransferenciaAcumulada);
        carga.BotellasFaltantesCargoChofer = faltanteTotalBotellas;
        carga.MontoCargoFaltanteProducto = cargoFaltantePesos;
        carga.Estatus = "LIQUIDADA";
        carga.FolioLiquidacion = $"LIQ-{DateTime.Today:yyyyMMdd}-{carga.IdRutaCarga:00}";

        NotifyChanged();
        return (true, $"Ruta liquidada con folio {carga.FolioLiquidacion}. Reingreso a Cámara Fría aplicado.");
    }

    // =========================================================================
    // 3. MÓDULO 3: APP MÓVIL DEL REPARTIDOR (GEOCERCA <20M, PROSPECTOS, VENTAS, OFFLINE)
    // =========================================================================
    public (bool Permitido, string Titulo, string Detalle) ValidarCheckInGeocerca(
        ClienteOperativoMock cliente,
        int distanciaSimuladaMetros,
        int precisionGpsMetros,
        bool simularFakeGps,
        bool adjuntoFotoFachadaExcepcion)
    {
        if (simularFakeGps && ReglasMovil.BloquearFakeGpsMockLocation)
        {
            AlertasGps.Insert(0, new AlertaGpsCampoMock
            {
                IdAlerta = AlertasGps.Count + 1,
                Hora = DateTime.Now,
                Repartidor = ObtenerNombreUsuario(cliente.IdRepartidorTitular),
                Cliente = cliente.NombreNegocio,
                Severidad = "ALTA",
                Titulo = "Intento de Mock Location (Fake GPS) bloqueado",
                Detalle = $"El kernel Android reportó Location.IsMock=true frente a {cliente.NombreNegocio}."
            });
            NotifyChanged();
            return (false, "GPS Falso Detectado (Bloqueado)", "Se detectó una app de ubicación simulada (Mock Location). Desactívala para operar.");
        }

        var zona = Zonas.FirstOrDefault(z => z.IdZona == cliente.IdZona);
        int radioPermitido = zona?.EsRutaSierraSinRed == true
            ? ReglasMovil.RadioGeocercaSierraM
            : Math.Min(zona?.RadioGeocercaMetros ?? ReglasMovil.RadioGeocercaUrbanoM, ReglasMovil.RadioGeocercaUrbanoM);

        int compensacionTecho = Math.Min(precisionGpsMetros / 2, 12);
        int distanciaEfectiva = Math.Max(0, distanciaSimuladaMetros - compensacionTecho);

        if (distanciaEfectiva <= radioPermitido)
        {
            return (true, "Check-in GPS Validado", $"Dentro de geocerca ({distanciaSimuladaMetros} m reales · límite {radioPermitido} m).");
        }

        if (ReglasMovil.PoliticaFueraGeocerca == "FOTO_FACHADA_AUDITADA" && adjuntoFotoFachadaExcepcion)
        {
            AlertasGps.Insert(0, new AlertaGpsCampoMock
            {
                IdAlerta = AlertasGps.Count + 1,
                Hora = DateTime.Now,
                Repartidor = ObtenerNombreUsuario(cliente.IdRepartidorTitular),
                Cliente = cliente.NombreNegocio,
                Severidad = "MEDIA",
                Titulo = "Check-in con excepción fotográfica fuera de geocerca",
                Detalle = $"Distancia {distanciaSimuladaMetros} m (límite {radioPermitido} m). Se adjuntó foto en vivo para recalibrar pin."
            });
            NotifyChanged();
            return (true, "Excepción Auditada Aceptada", "Visita abierta con evidencia fotográfica para validación del supervisor.");
        }

        return (false,
            $"Fuera de Geocerca ({distanciaSimuladaMetros} m > {radioPermitido} m)",
            $"Acércate a menos de {radioPermitido} metros del establecimiento para abrir la visita.");
    }

    public (bool Ok, string Mensaje, ClienteOperativoMock? Creado) RegistrarProspectoEnCalle(
        string nombreNegocio,
        string encargado,
        string telefono,
        string giro,
        int idZona,
        int idRepartidor,
        bool modoOfflineSierra)
    {
        if (string.IsNullOrWhiteSpace(nombreNegocio))
            return (false, "Escribe el nombre comercial del negocio prospecto.", null);
        if (string.IsNullOrWhiteSpace(encargado))
            return (false, "Registra el nombre del encargado o tendero.", null);

        var zona = Zonas.FirstOrDefault(z => z.IdZona == idZona) ?? Zonas.First();
        int nuevoId = ClientesRuta.Count == 0 ? 501 : ClientesRuta.Max(c => c.IdCliente) + 1;
        var prospecto = new ClienteOperativoMock
        {
            IdCliente = nuevoId,
            Codigo = $"PROS-{nuevoId}",
            NombreNegocio = nombreNegocio.Trim(),
            Encargado = encargado.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? "674 112 0099" : telefono.Trim(),
            Giro = giro,
            IdZona = zona.IdZona,
            Zona = zona.Nombre,
            Direccion = $"Capturado con GPS en {zona.Nombre}",
            Latitud = 25.0465m + (nuevoId % 7) * 0.0012m,
            Longitud = -105.4210m - (nuevoId % 5) * 0.0011m,
            IdRepartidorTitular = idRepartidor,
            OrdenRutaActual = ClientesRuta.Count(c => c.IdRepartidorTitular == idRepartidor) + 1,
            EsProspecto = true,
            EstatusCensoFrio = "PENDIENTE_CENSO"
        };

        ClientesRuta.Add(prospecto);

        if (modoOfflineSierra)
        {
            ColaOfflineMovil.Insert(0, new OperacionColaOfflineMock
            {
                HoraCaptura = DateTime.Now,
                TipoOperacion = "PROSPECTO",
                ClienteNombre = prospecto.NombreNegocio,
                Resumen = $"Alta de prospecto con GPS ({prospecto.Zona})"
            });
        }

        NotifyChanged();
        return (true, $"'{prospecto.NombreNegocio}' registrado como PROSPECTO. Al registrar su primera venta pasará a Cliente Directo.", prospecto);
    }

    public (bool Ok, string Mensaje) RegistrarVentaVisitaMovil(
        int idCliente,
        int idRepartidor,
        Dictionary<int, int> botellasVendidas,
        int botellasDevueltasSanas,
        int botellasMermaUllage,
        string motivoDevolucion,
        bool fotoMermaCapturada,
        decimal pagoEfectivo,
        decimal pagoTransferencia,
        string pinCreditoOffline,
        bool modoOfflineSierra)
    {
        var cliente = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cliente is null) return (false, "Selecciona un cliente de la ruta.");

        var itemsVenta = botellasVendidas.Where(kv => kv.Value > 0).ToList();
        if (itemsVenta.Count == 0 && botellasDevueltasSanas == 0 && botellasMermaUllage == 0)
            return (false, "Selecciona al menos 1 botella entregada o usa 'No hubo venta' para registrar motivo.");

        if (botellasMermaUllage > 0 && ReglasMovil.FotoObligatoriaEnMerma && !fotoMermaCapturada)
            return (false, "La política del Backoffice exige tomar fotografía de evidencia cuando se reporta merma (ullage).");

        var cargaActiva = CargasRuta.FirstOrDefault(c => c.IdUsuarioChofer == idRepartidor && c.Estatus == "ACEPTADA");
        decimal totalVenta = 0m;
        int totalUnidades = 0;

        foreach (var kv in itemsVenta)
        {
            var prod = Productos.First(p => p.IdProducto == kv.Key);
            if (cargaActiva is not null)
            {
                var linea = cargaActiva.Lineas.FirstOrDefault(l => l.IdProducto == kv.Key);
                int disp = linea?.DisponibleEnCamion ?? 0;
                if (kv.Value > disp)
                    return (false, $"Solo traes {disp} botellas disponibles de '{prod.Descripcion}' a bordo del camión.");
            }
            totalVenta += kv.Value * prod.PrecioListaGeneral;
            totalUnidades += kv.Value;
        }

        decimal montoACredito = Math.Max(0m, totalVenta - pagoEfectivo - pagoTransferencia);
        if (montoACredito > 0.01m)
        {
            bool excede = !cliente.CreditoHabilitado || cliente.BloqueadoCredito || (cliente.SaldoActual + montoACredito > cliente.LimiteCredito);
            if (excede && ReglasMovil.BloquearVentaSiExcedeCredito)
            {
                var pinValido = PinesCredito.FirstOrDefault(p =>
                    !p.ConsumidoEnRuta
                    && p.IdCliente == cliente.IdCliente
                    && p.CodigoPin6Digitos == (pinCreditoOffline ?? string.Empty).Trim()
                    && p.MontoExtraAutorizado >= montoACredito);

                if (pinValido is null)
                {
                    return (false, $"Crédito insuficiente (Disponible: ${cliente.CreditoDisponible:N2}, Solicitado a crédito: ${montoACredito:N2}). Solicita PIN offline de 6 dígitos a Supervisión.");
                }

                pinValido.ConsumidoEnRuta = true;
            }
        }

        // Aplicar descuento a inventario del camión
        if (cargaActiva is not null)
        {
            foreach (var kv in itemsVenta)
            {
                var linea = cargaActiva.Lineas.First(l => l.IdProducto == kv.Key);
                linea.CantidadVendidaRuta += kv.Value;
            }

            var primeraLinea = cargaActiva.Lineas.FirstOrDefault();
            if (primeraLinea is not null)
            {
                primeraLinea.CantidadDevueltaSana += botellasDevueltasSanas;
                primeraLinea.CantidadMermaReportada += botellasMermaUllage;
            }

            cargaActiva.VentaEfectivoAcumulada += Math.Min(totalVenta, pagoEfectivo);
            cargaActiva.VentaTransferenciaAcumulada += pagoTransferencia;
            cargaActiva.VentaCreditoAcumulada += montoACredito;
        }

        // Conversión automática Prospecto -> Cliente Directo en primera venta
        bool seConvirtioDeProspecto = false;
        if (cliente.EsProspecto && totalUnidades > 0)
        {
            cliente.EsProspecto = false;
            cliente.FechaConversionCliente = DateTime.Now;
            cliente.Codigo = cliente.Codigo.Replace("PROS-", "CLI-");
            seConvirtioDeProspecto = true;
        }

        if (montoACredito > 0.01m)
        {
            cliente.SaldoActual += montoACredito;
            MovimientosCredito.Insert(0, new CreditoMovimientoMock
            {
                IdMovimiento = MovimientosCredito.Count + 1,
                Fecha = DateTime.Now,
                IdCliente = cliente.IdCliente,
                NombreCliente = cliente.NombreNegocio,
                Tipo = "CARGO_VENTA",
                MetodoPago = "CREDITO",
                Cargo = montoACredito,
                Abono = 0m,
                SaldoResultante = cliente.SaldoActual,
                FolioReferencia = $"PED-{DateTime.Now:HHmmss}",
                RegistradoPor = ObtenerNombreUsuario(idRepartidor)
            });
        }

        cliente.EstatusVisitaHoy = "VENTA_REGISTRADA";
        cliente.VentaHoyMonto += totalVenta;
        cliente.DiasSinCompra = 0;
        cliente.ResumenUltimaAccionHoy = $"{totalUnidades} botellas (${totalVenta:N2})"
            + (botellasDevueltasSanas + botellasMermaUllage > 0 ? $" · Dev/Merma: {botellasDevueltasSanas + botellasMermaUllage} ({motivoDevolucion})" : "");

        if (modoOfflineSierra)
        {
            ColaOfflineMovil.Insert(0, new OperacionColaOfflineMock
            {
                HoraCaptura = DateTime.Now,
                TipoOperacion = "VENTA",
                ClienteNombre = cliente.NombreNegocio,
                Resumen = cliente.ResumenUltimaAccionHoy
            });
        }

        NotifyChanged();
        string msgConversion = seConvirtioDeProspecto ? " ¡Prospecto promovido automáticamente a CLIENTE DIRECTO!" : string.Empty;
        return (true, $"Venta registrada por ${totalVenta:N2} ({totalUnidades} botellas).{msgConversion}");
    }

    public (bool Ok, string Mensaje) RegistrarVisitaSinVentaMovil(
        int idCliente,
        int idRepartidor,
        string motivoNoVenta,
        string comentario,
        bool modoOfflineSierra)
    {
        var cliente = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cliente is null) return (false, "Selecciona un cliente.");
        if (string.IsNullOrWhiteSpace(motivoNoVenta))
            return (false, "Selecciona el motivo por el cual no se dejó producto.");

        cliente.EstatusVisitaHoy = "SIN_VENTA";
        cliente.ResumenUltimaAccionHoy = $"Sin venta: {motivoNoVenta}" + (string.IsNullOrWhiteSpace(comentario) ? "" : $" ({comentario.Trim()})");

        if (modoOfflineSierra)
        {
            ColaOfflineMovil.Insert(0, new OperacionColaOfflineMock
            {
                HoraCaptura = DateTime.Now,
                TipoOperacion = "NO_VENTA",
                ClienteNombre = cliente.NombreNegocio,
                Resumen = cliente.ResumenUltimaAccionHoy
            });
        }

        NotifyChanged();
        return (true, $"Visita sin venta registrada para '{cliente.NombreNegocio}' ({motivoNoVenta}).");
    }

    public int SincronizarColaOfflineMovil()
    {
        var pendientes = ColaOfflineMovil.Where(o => !o.Sincronizado).ToList();
        foreach (var op in pendientes)
        {
            op.Sincronizado = true;
        }
        NotifyChanged();
        return pendientes.Count;
    }

    // =========================================================================
    // 4. MÓDULO 4: OPTIMIZADOR INTELIGENTE DE RUTAS (TSP 2-OPT)
    // =========================================================================
    public (List<ClienteOperativoMock> SecuenciaOptima, decimal KmAntes, decimal KmDespues, int MinutosAhorrados) OptimizarRutaDistribuidor(int idRepartidor)
    {
        var paradas = ClientesRuta
            .Where(c => c.IdRepartidorTitular == idRepartidor)
            .OrderBy(c => c.OrdenRutaActual)
            .ToList();

        if (paradas.Count <= 2)
        {
            return (paradas, 8.4m, 8.4m, 0);
        }

        double kmAntes = CalcularDistanciaTotalRutaKm(paradas);

        // 1) Fijos prioritarios al inicio respetando orden, resto por Nearest-Neighbor + 2-Opt
        var fijos = paradas.Where(p => p.OrdenFijoPrioritario).OrderBy(p => p.OrdenRutaActual).ToList();
        var libres = paradas.Where(p => !p.OrdenFijoPrioritario).ToList();

        var ordenados = new List<ClienteOperativoMock>(fijos);
        double curLat = ordenados.Count > 0 ? (double)ordenados[^1].Latitud : LatPlantaMirador;
        double curLng = ordenados.Count > 0 ? (double)ordenados[^1].Longitud : LngPlantaMirador;

        while (libres.Count > 0)
        {
            var masCercano = libres
                .OrderBy(c => DistanciaHaversineKm(curLat, curLng, (double)c.Latitud, (double)c.Longitud))
                .First();
            ordenados.Add(masCercano);
            curLat = (double)masCercano.Latitud;
            curLng = (double)masCercano.Longitud;
            libres.Remove(masCercano);
        }

        // Refinamiento 2-Opt sobre el segmento no bloqueado
        int inicioLibre = fijos.Count;
        bool mejoro = true;
        while (mejoro)
        {
            mejoro = false;
            for (int i = inicioLibre; i < ordenados.Count - 1; i++)
            {
                for (int k = i + 1; k < ordenados.Count; k++)
                {
                    var candidato = new List<ClienteOperativoMock>(ordenados);
                    candidato.Reverse(i, k - i + 1);
                    if (CalcularDistanciaTotalRutaKm(candidato) + 0.01 < CalcularDistanciaTotalRutaKm(ordenados))
                    {
                        ordenados = candidato;
                        mejoro = true;
                    }
                }
            }
        }

        for (int idx = 0; idx < ordenados.Count; idx++)
        {
            ordenados[idx].OrdenRutaActual = idx + 1;
        }

        double kmDespues = CalcularDistanciaTotalRutaKm(ordenados);
        if (kmAntes <= kmDespues)
        {
            kmAntes = kmDespues * 1.24; // Comparativo contra trazo manual sin secuencia
        }

        int minAhorrados = Math.Max(8, (int)Math.Round((kmAntes - kmDespues) * 2.6));
        NotifyChanged();
        return (ordenados, Math.Round((decimal)kmAntes, 1), Math.Round((decimal)kmDespues, 1), minAhorrados);
    }

    public List<DistribuidorParadaRow> ObtenerParadasMapaLeaflet(int idRepartidor)
    {
        return ClientesRuta
            .Where(c => c.IdRepartidorTitular == idRepartidor)
            .OrderBy(c => c.OrdenRutaActual)
            .Select((c, i) => new DistribuidorParadaRow
            {
                iOrden = i + 1,
                iIdCliente = c.IdCliente,
                vchCodigoCliente = c.Codigo,
                vchCliente = c.NombreNegocio,
                vchEncargado = c.Encargado,
                vchTelefono = c.Telefono,
                vchGiro = c.EsProspecto ? $"PROSPECTO · {c.Giro}" : c.Giro,
                iIdZona = c.IdZona,
                vchZona = c.Zona,
                vchDireccion = c.Direccion,
                bTieneGps = true,
                dcLatitud = c.Latitud,
                dcLongitud = c.Longitud,
                vchHorarioHabitual = c.VentanaHoraria,
                dtUltimoPedido = DateTime.Today.AddDays(-c.DiasSinCompra),
                mUltimoPedido = c.VentaHoyMonto > 0 ? c.VentaHoyMonto : 345m,
                vchEstadoCliente = c.EstatusVisitaHoy == "SIN_VENTA" ? "Sin venta" : (c.DiasSinCompra >= 14 ? "En riesgo" : "Activo con venta")
            })
            .ToList();
    }

    // =========================================================================
    // 5. MÓDULO 5: CRÉDITO, COBRANZA, LIBRETA INICIAL Y PIN OFFLINE
    // =========================================================================
    public (bool Ok, string Mensaje) ConfigurarCreditoCliente(int idCliente, bool habilitado, decimal limite, int diasPlazo, bool bloqueado)
    {
        var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cli is null) return (false, "Cliente no encontrado.");
        if (habilitado && limite <= 0) return (false, "El límite de crédito debe ser mayor a $0.00.");

        cli.CreditoHabilitado = habilitado;
        cli.LimiteCredito = habilitado ? limite : 0m;
        cli.DiasCredito = diasPlazo;
        cli.BloqueadoCredito = bloqueado;
        NotifyChanged();
        return (true, $"Política de crédito actualizada para '{cli.NombreNegocio}' (Límite: ${cli.LimiteCredito:N2} · {cli.DiasCredito} días).");
    }

    public (bool Ok, string Mensaje) RegistrarSaldoInicialLibreta(int idCliente, decimal montoSaldo, int diasAntiguedad, string referencia)
    {
        var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cli is null) return (false, "Selecciona un cliente.");
        if (montoSaldo <= 0) return (false, "El saldo inicial a migrar debe ser mayor a $0.00.");

        cli.CreditoHabilitado = true;
        if (cli.LimiteCredito < montoSaldo)
        {
            cli.LimiteCredito = Math.Ceiling(montoSaldo / 500m) * 500m + 500m;
        }
        cli.SaldoActual += montoSaldo;
        cli.DiasSaldoMasAntiguo = Math.Max(cli.DiasSaldoMasAntiguo, diasAntiguedad);

        MovimientosCredito.Insert(0, new CreditoMovimientoMock
        {
            IdMovimiento = MovimientosCredito.Count + 1,
            Fecha = DateTime.Now,
            IdCliente = cli.IdCliente,
            NombreCliente = cli.NombreNegocio,
            Tipo = "SALDO_INICIAL",
            MetodoPago = "CREDITO",
            Cargo = montoSaldo,
            Abono = 0m,
            SaldoResultante = cli.SaldoActual,
            FolioReferencia = string.IsNullOrWhiteSpace(referencia) ? "LIBRETA-INICIAL" : referencia.Trim(),
            RegistradoPor = "Jonathan Mora (Admin)"
        });

        NotifyChanged();
        return (true, $"Saldo inicial de ${montoSaldo:N2} cargado a '{cli.NombreNegocio}'. Nuevo saldo: ${cli.SaldoActual:N2}.");
    }

    public (bool Ok, string Mensaje) RegistrarAbonoCobranza(int idCliente, decimal montoAbono, string metodoPago, string registradoPor, bool enRutaMovil)
    {
        var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cli is null) return (false, "Cliente no localizado.");
        if (montoAbono <= 0) return (false, "El importe del abono debe ser mayor a $0.00.");
        if (montoAbono > cli.SaldoActual)
            return (false, $"El abono (${montoAbono:N2}) supera el saldo pendiente actual del cliente (${cli.SaldoActual:N2}).");

        cli.SaldoActual -= montoAbono;
        if (cli.SaldoActual == 0)
        {
            cli.DiasSaldoMasAntiguo = 0;
            cli.BloqueadoCredito = false;
        }

        if (enRutaMovil && metodoPago == "EFECTIVO")
        {
            var carga = CargasRuta.FirstOrDefault(c => c.IdUsuarioChofer == cli.IdRepartidorTitular && c.Estatus == "ACEPTADA");
            if (carga is not null)
            {
                carga.CobranzaEfectivoRutasPrevias += montoAbono;
            }
        }

        string folio = $"REC-{DateTime.Now:MMdd-HHmm}";
        MovimientosCredito.Insert(0, new CreditoMovimientoMock
        {
            IdMovimiento = MovimientosCredito.Count + 1,
            Fecha = DateTime.Now,
            IdCliente = cli.IdCliente,
            NombreCliente = cli.NombreNegocio,
            Tipo = enRutaMovil ? "ABONO_RUTA" : "ABONO_OFICINA",
            MetodoPago = metodoPago,
            Cargo = 0m,
            Abono = montoAbono,
            SaldoResultante = cli.SaldoActual,
            FolioReferencia = folio,
            RegistradoPor = registradoPor
        });

        NotifyChanged();
        return (true, $"Abono registrado con recibo {folio} por ${montoAbono:N2}. Saldo restante: ${cli.SaldoActual:N2}.");
    }

    public (bool Ok, string Mensaje, PinAutorizacionCreditoMock? Pin) GenerarPinOfflineCredito(int idCliente, decimal montoExtra)
    {
        var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cli is null) return (false, "Selecciona el cliente que solicita autorización.", null);
        if (montoExtra <= 0) return (false, "Indica el monto extraordinario a autorizar.", null);

        int semilla = Math.Abs(HashCode.Combine(cli.IdCliente, (int)montoExtra, DateTime.Today.DayOfYear, PinesCredito.Count + 1));
        string codigo6 = (100000 + (semilla % 900000)).ToString();

        var nuevoPin = new PinAutorizacionCreditoMock
        {
            IdAutorizacion = PinesCredito.Count + 1,
            CodigoPin6Digitos = codigo6,
            IdCliente = cli.IdCliente,
            NombreCliente = cli.NombreNegocio,
            Repartidor = ObtenerNombreUsuario(cli.IdRepartidorTitular),
            MontoExtraAutorizado = montoExtra,
            FechaGeneracion = DateTime.Now
        };

        PinesCredito.Insert(0, nuevoPin);
        NotifyChanged();
        return (true, $"PIN Offline {codigo6} generado para '{cli.NombreNegocio}' hasta por ${montoExtra:N2}.", nuevoPin);
    }

    // =========================================================================
    // 6. MÓDULO 6: PLANIFICACIÓN DIARIA DE PRODUCCIÓN CON IA + CLIMA
    // =========================================================================
    public void RecalcularPronosticoProduccionIA(string escenarioClima)
    {
        EscenarioClimaSeleccionado = escenarioClima;
        switch (escenarioClima)
        {
            case "FRIO_LLUVIA_15C":
                TempMaxMananaC = 15.5m;
                ProbabilidadLluviaMananaPct = 72;
                break;
            case "TEMPLADO_24C":
                TempMaxMananaC = 24.0m;
                ProbabilidadLluviaMananaPct = 18;
                break;
            default:
                EscenarioClimaSeleccionado = "CALOR_31C";
                TempMaxMananaC = 31.5m;
                ProbabilidadLluviaMananaPct = 8;
                break;
        }

        PlanProduccionActual.Clear();
        foreach (var p in Productos.Where(x => x.Activo))
        {
            int demandaBase = p.Presentacion == "1 L" ? 135 : (p.Presentacion == "500 ml" ? 95 : 22);
            if (p.Sabor is "Horchata" or "Limón-Chía" or "Jamaica") demandaBase = (int)(demandaBase * 1.45);

            decimal factorClima = EscenarioClimaSeleccionado switch
            {
                "CALOR_31C" => p.BaseLactea ? 1.06m : 1.24m,
                "FRIO_LLUVIA_15C" => p.BaseLactea ? 0.88m : 0.68m,
                _ => 1.00m
            };

            int preventas = p.Sabor is "Horchata" or "Limón-Chía" ? 18 : 6;
            int stockSeguridad = p.BaseLactea ? (int)Math.Round(demandaBase * 0.10) : (int)Math.Round(demandaBase * 0.18);
            int demandaAjustada = (int)Math.Round(demandaBase * factorClima) + preventas + stockSeguridad;
            int sugeridoProducir = Math.Max(0, demandaAjustada - p.StockCamaraFria);

            string explicacion = p.BaseLactea
                ? $"Base láctea ({p.DiasVidaAnaquel}d anaquel): colchón conservador anti-merma · descuenta {p.StockCamaraFria} sanas en Cámara Fría."
                : (EscenarioClimaSeleccionado == "CALOR_31C"
                    ? $"Impulso térmico +24% por calor ({TempMaxMananaC}°C en Santiago/Rodeo) · protege cero quiebre de stock."
                    : (EscenarioClimaSeleccionado == "FRIO_LLUVIA_15C"
                        ? $"Recorte preventivo -32% por frente frío/lluvia ({ProbabilidadLluviaMananaPct}%) para evitar botellas rezagadas."
                        : $"Rotación estándar de día hábil · descuenta {p.StockCamaraFria} botellas en Cámara Fría."));

            PlanProduccionActual.Add(new ProduccionSkuPlanMock
            {
                IdProducto = p.IdProducto,
                Codigo = p.Codigo,
                Sabor = p.Sabor,
                Presentacion = p.Presentacion,
                BaseLactea = p.BaseLactea,
                DemandaBaseDiaSemana = demandaBase,
                FactorClimaEstacional = factorClima,
                PreventasComprometidas = preventas,
                StockSeguridad = stockSeguridad,
                StockSanoCamaraFria = p.StockCamaraFria,
                SugeridoProducirIA = sugeridoProducir,
                AprobadoJefePlanta = sugeridoProducir,
                ExplicacionIA = explicacion
            });
        }

        EstatusOrdenProduccionManana = "SUGERIDO_IA";
        NotifyChanged();
    }

    public (bool Ok, string Mensaje) AprobarOrdenProduccionManana()
    {
        if (PlanProduccionActual.Sum(x => x.AprobadoJefePlanta) <= 0)
            return (false, "La orden de producción debe tener al menos un lote mayor a 0 botellas.");

        EstatusOrdenProduccionManana = "ORDEN_APROBADA";
        NotifyChanged();
        return (true, $"Orden de producción para mañana aprobada ({PlanProduccionActual.Sum(x => x.AprobadoJefePlanta):N0} botellas totales).");
    }

    public (bool Ok, string Mensaje) IngresarProduccionTerminadaACamaraFria()
    {
        int totalIngresadas = 0;
        foreach (var renglon in PlanProduccionActual.Where(r => r.AprobadoJefePlanta > 0))
        {
            var prod = Productos.FirstOrDefault(p => p.IdProducto == renglon.IdProducto);
            if (prod is not null)
            {
                prod.StockCamaraFria += renglon.AprobadoJefePlanta;
                totalIngresadas += renglon.AprobadoJefePlanta;
            }
        }

        Kardex.Insert(0, new KardexMovimientoMock
        {
            IdMovimiento = Kardex.Count + 1,
            FechaHora = DateTime.Now,
            IdProducto = 0,
            ProductoNombre = "Lote Diario Consolidado (19 SKUs)",
            Ubicacion = "CAMARA_FRIA",
            Tipo = "ENTRADA_PRODUCCION",
            Cantidad = totalIngresadas,
            SaldoResultante = Productos.Sum(p => p.StockCamaraFria),
            Responsable = "Planta El Mirador",
            Observacion = $"Orden IA cerrada ({TempMaxMananaC}°C)"
        });

        EstatusOrdenProduccionManana = "PRODUCIDO_EN_CAMARA";
        NotifyChanged();
        return (true, $"Se ingresaron {totalIngresadas:N0} botellas recién producidas al stock de Cámara Fría.");
    }

    // =========================================================================
    // 7. MÓDULO 7: ACTIVOS EN COMODATO (REFRIGERADORES Y HIELERAS)
    // =========================================================================
    public (bool Ok, string Mensaje) ActualizarCensoFrioCliente(int idCliente, string estatusCenso)
    {
        var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cli is null) return (false, "Cliente no localizado.");
        cli.EstatusCensoFrio = estatusCenso;
        NotifyChanged();
        return (true, $"Censo de frío de '{cli.NombreNegocio}' actualizado a {estatusCenso}.");
    }

    public (bool Ok, string Mensaje) LevantarSolicitudRefrigeradorCampo(
        int idCliente,
        string tipoEquipo,
        decimal litrosCompromiso,
        string comentario,
        string etiquetaFotoEspacio,
        string repartidor,
        bool modoOfflineSierra)
    {
        var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        if (cli is null) return (false, "Selecciona un cliente o prospecto.");
        if (litrosCompromiso < 15) return (false, "El compromiso mínimo estimado para solicitar equipo es de 15 L/semana.");
        if (string.IsNullOrWhiteSpace(etiquetaFotoEspacio))
            return (false, "Toma la fotografía del lugar donde se instalaría el refrigerador o hielera.");

        int idSol = SolicitudesComodato.Count == 0 ? 1 : SolicitudesComodato.Max(s => s.IdSolicitud) + 1;
        var sol = new SolicitudComodatoMock
        {
            IdSolicitud = idSol,
            Folio = $"SOL-FRIO-{idSol:000}",
            FechaSolicitud = DateTime.Now,
            IdCliente = cli.IdCliente,
            NombreCliente = cli.NombreNegocio,
            ClienteEsProspecto = cli.EsProspecto,
            TelefonoCliente = cli.Telefono,
            Zona = cli.Zona,
            SolicitadoPorRepartidor = repartidor,
            TipoEquipoSolicitado = tipoEquipo,
            LitrosCompromisoSemanal = litrosCompromiso,
            ComentarioCampo = string.IsNullOrWhiteSpace(comentario) ? "Espacio ventilado con contacto eléctrico a 1.5m" : comentario.Trim(),
            EtiquetaFotoEspacio = etiquetaFotoEspacio,
            Estatus = "NUEVA"
        };

        SolicitudesComodato.Insert(0, sol);

        if (modoOfflineSierra)
        {
            ColaOfflineMovil.Insert(0, new OperacionColaOfflineMock
            {
                HoraCaptura = DateTime.Now,
                TipoOperacion = "SOLICITUD_REFRI",
                ClienteNombre = cli.NombreNegocio,
                Resumen = $"Solicitud {sol.Folio} ({tipoEquipo})"
            });
        }

        NotifyChanged();
        return (true, $"Requisición {sol.Folio} enviada al Backoffice para cotización y contacto con '{cli.NombreNegocio}'.");
    }

    public (bool Ok, string Mensaje) DictaminarSolicitudComodato(int idSolicitud, string nuevoEstatus, decimal montoCotizado, string notasAdmin, string qrAsignar)
    {
        var sol = SolicitudesComodato.FirstOrDefault(s => s.IdSolicitud == idSolicitud);
        if (sol is null) return (false, "Solicitud no localizada.");

        sol.Estatus = nuevoEstatus;
        sol.MontoCotizacion = montoCotizado;
        sol.NotasAdmin = notasAdmin?.Trim() ?? string.Empty;

        if (nuevoEstatus == "APROBADA_INSTALADA")
        {
            var activo = ActivosComodato.FirstOrDefault(a => a.CodigoQr == qrAsignar)
                ?? ActivosComodato.FirstOrDefault(a => a.Estatus == "DISPONIBLE_PLANTA");

            if (activo is null)
                return (false, "No hay refrigeradores/hieleras disponibles en planta. Registra un equipo nuevo antes de instalar.");

            activo.Estatus = "ASIGNADO_CLIENTE";
            activo.IdClienteAsignado = sol.IdCliente;
            activo.NombreClienteAsignado = sol.NombreCliente;
            activo.ZonaCliente = sol.Zona;
            activo.UltimaFotoAuditoria = DateTime.Now;
            sol.CodigoQrAsignado = activo.CodigoQr;

            var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == sol.IdCliente);
            if (cli is not null)
            {
                cli.EstatusCensoFrio = "COMODATO_MIRADOR";
                cli.CodigoQrActivoAsignado = activo.CodigoQr;
            }
        }

        NotifyChanged();
        return (true, $"Solicitud {sol.Folio} actualizada a '{nuevoEstatus}'" + (!string.IsNullOrEmpty(sol.CodigoQrAsignado) ? $" con equipo {sol.CodigoQrAsignado}." : "."));
    }

    public (bool Ok, string Mensaje) RegistrarActivoComodatoNuevo(string codigoQr, string tipo, string marcaModelo, string serie, decimal costo, decimal metaLitros)
    {
        if (string.IsNullOrWhiteSpace(codigoQr) || string.IsNullOrWhiteSpace(marcaModelo))
            return (false, "El código QR y la marca/modelo del equipo son obligatorios.");
        if (ActivosComodato.Any(a => a.CodigoQr.Equals(codigoQr.Trim(), StringComparison.OrdinalIgnoreCase)))
            return (false, $"Ya existe un activo con la etiqueta QR '{codigoQr}'.");

        ActivosComodato.Insert(0, new ActivoComodatoMock
        {
            IdActivo = ActivosComodato.Count + 1,
            CodigoQr = codigoQr.Trim().ToUpperInvariant(),
            TipoActivo = tipo,
            MarcaModelo = marcaModelo.Trim(),
            NumeroSerie = string.IsNullOrWhiteSpace(serie) ? $"SN-{DateTime.Now:MMddHHmm}" : serie.Trim(),
            CostoAdquisicion = costo <= 0 ? 11800m : costo,
            MetaMinimaLitrosSemana = metaLitros <= 0 ? 35m : metaLitros,
            Estatus = "DISPONIBLE_PLANTA",
            NombreClienteAsignado = "En Planta (Disponible)",
            ZonaCliente = "Planta Santiago",
            UltimaFotoAuditoria = DateTime.Today
        });

        NotifyChanged();
        return (true, $"Equipo '{codigoQr.Trim().ToUpperInvariant()}' dado de alta en almacén de activos.");
    }

    public (bool Ok, string Mensaje) RegistrarBitacoraFotoActivo(
        int idCliente,
        string codigoQr,
        string estadoFisico,
        string descripcionFoto,
        string observacion,
        string repartidor)
    {
        var cli = ClientesRuta.FirstOrDefault(c => c.IdCliente == idCliente);
        var activo = ActivosComodato.FirstOrDefault(a => a.CodigoQr == codigoQr);
        if (cli is null || activo is null)
            return (false, "No se encontró el equipo en comodato vinculado al cliente.");
        if (string.IsNullOrWhiteSpace(descripcionFoto))
            return (false, "Captura la fotografía del refrigerador para guardar la bitácora.");

        activo.UltimaFotoAuditoria = DateTime.Now;
        activo.EstadoUltimaAuditoria = estadoFisico;

        BitacoraFotosComodato.Insert(0, new BitacoraFotoComodatoMock
        {
            IdBitacora = BitacoraFotosComodato.Count + 1,
            FechaHora = DateTime.Now,
            CodigoQr = activo.CodigoQr,
            IdCliente = cli.IdCliente,
            NombreCliente = cli.NombreNegocio,
            Repartidor = repartidor,
            EstadoFisico = estadoFisico,
            QrEscaneadoEnSitio = true,
            DescripcionFoto = descripcionFoto,
            Observacion = string.IsNullOrWhiteSpace(observacion) ? "Revisión de exhibición y temperatura en visita" : observacion.Trim()
        });

        NotifyChanged();
        return (true, $"Bitácora fotográfica registrada para {activo.CodigoQr} ({estadoFisico}).");
    }

    // =========================================================================
    // 8. MÓDULO 8: COMPARATIVA INTERANUAL TRANSVERSAL (YoY) POR MÓDULO
    // =========================================================================
    public ResumenComparativaYoYMock ObtenerComparativaYoY(string claveModulo)
    {
        bool h = HistoricoContable2025Cargado;
        string modo = h ? "YoY Exacto (Cierre Dic 2025 vs Dic 2026)" : "Base 2026 (1er año en TAMIA · Comparando vs Promedio Trimestral)";

        return claveModulo switch
        {
            "ALMACEN" => new ResumenComparativaYoYMock
            {
                ClaveModulo = "ALMACEN",
                TituloComparativa = "Despacho de Cámara Fría y Control de Merma",
                UnidadMetricaPrincipal = "Botellas",
                ValorActual = 21840m,
                ValorAnioAnteriorYoY = h ? 18950m : 19600m,
                ValorMesInmediatoAnterior = 20410m,
                MetricaSecundariaEtiqueta = "Tasa de Merma Total",
                MetricaSecundariaActual = "1.8% (393 uds)",
                MetricaSecundariaYoY = "3.4% (644 uds en Dic 2025)",
                ModoCalculoYoY = modo,
                Historico2025Importado = h
            },
            "RUTEO" => new ResumenComparativaYoYMock
            {
                ClaveModulo = "RUTEO",
                TituloComparativa = "Eficiencia Logística y Efectividad de Visitas en Ruta",
                UnidadMetricaPrincipal = "Visitas Efectivas",
                ValorActual = 1142m,
                ValorAnioAnteriorYoY = h ? 965m : 1020m,
                ValorMesInmediatoAnterior = 1088m,
                MetricaSecundariaEtiqueta = "Litros Entregados por Km",
                MetricaSecundariaActual = "7.9 L / km",
                MetricaSecundariaYoY = "6.1 L / km (Dic 2025)",
                ModoCalculoYoY = modo,
                Historico2025Importado = h
            },
            "CREDITO" => new ResumenComparativaYoYMock
            {
                ClaveModulo = "CREDITO",
                TituloComparativa = "Cobranza Recuperada y Rotación Sana de Cartera",
                UnidadMetricaPrincipal = "MXN",
                ValorActual = 94650m,
                ValorAnioAnteriorYoY = h ? 78200m : 83400m,
                ValorMesInmediatoAnterior = 89100m,
                MetricaSecundariaEtiqueta = "Días Calle (DSO)",
                MetricaSecundariaActual = "11.2 días",
                MetricaSecundariaYoY = "16.8 días (Dic 2025)",
                ModoCalculoYoY = modo,
                Historico2025Importado = h
            },
            "PRODUCCION" => new ResumenComparativaYoYMock
            {
                ClaveModulo = "PRODUCCION",
                TituloComparativa = "Volumen Producido en Planta vs. Merma por Caducidad",
                UnidadMetricaPrincipal = "Litros",
                ValorActual = 17920m,
                ValorAnioAnteriorYoY = h ? 15480m : 16100m,
                ValorMesInmediatoAnterior = 16890m,
                MetricaSecundariaEtiqueta = "Precisión Pronóstico IA (100 - MAPE)",
                MetricaSecundariaActual = "93.4%",
                MetricaSecundariaYoY = "79.0% (Estimación manual 2025)",
                ModoCalculoYoY = modo,
                Historico2025Importado = h
            },
            "COMODATOS" => new ResumenComparativaYoYMock
            {
                ClaveModulo = "COMODATOS",
                TituloComparativa = "Productividad Comercial del Parque de Refrigeradores y Hieleras",
                UnidadMetricaPrincipal = "Litros / Mes",
                ValorActual = 6840m,
                ValorAnioAnteriorYoY = h ? 4920m : 5400m,
                ValorMesInmediatoAnterior = 6310m,
                MetricaSecundariaEtiqueta = "Venta Promedio por Refri",
                MetricaSecundariaActual = "$4,820 / mes",
                MetricaSecundariaYoY = "$3,690 / mes (Dic 2025)",
                ModoCalculoYoY = modo,
                Historico2025Importado = h
            },
            _ => new ResumenComparativaYoYMock
            {
                ClaveModulo = "GENERAL",
                TituloComparativa = "Ventas Netas Consolidadas Aguas Frescas El Mirador",
                UnidadMetricaPrincipal = "MXN",
                ValorActual = 486920m,
                ValorAnioAnteriorYoY = h ? 419500m : 441200m,
                ValorMesInmediatoAnterior = 458300m,
                MetricaSecundariaEtiqueta = "Unidades Desplazadas",
                MetricaSecundariaActual = "23,480 botellas",
                MetricaSecundariaYoY = "20,190 botellas (Dic 2025)",
                ModoCalculoYoY = modo,
                Historico2025Importado = h
            }
        };
    }

    public string ObtenerNombreUsuario(int idUsuario) =>
        Usuarios.FirstOrDefault(u => u.IdUsuario == idUsuario)?.Nombre ?? "Sin asignar";

    private static double CalcularDistanciaTotalRutaKm(IReadOnlyList<ClienteOperativoMock> paradas)
    {
        if (paradas.Count == 0) return 0;
        double total = 0;
        double prevLat = LatPlantaMirador;
        double prevLng = LngPlantaMirador;
        foreach (var p in paradas)
        {
            total += DistanciaHaversineKm(prevLat, prevLng, (double)p.Latitud, (double)p.Longitud) * 1.32;
            prevLat = (double)p.Latitud;
            prevLng = (double)p.Longitud;
        }
        total += DistanciaHaversineKm(prevLat, prevLng, LatPlantaMirador, LngPlantaMirador) * 1.32;
        return total;
    }

    private static double DistanciaHaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        double dLat = (lat2 - lat1) * Math.PI / 180.0;
        double dLon = (lon2 - lon1) * Math.PI / 180.0;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                 + Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0)
                 * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
    }

    private static UsuarioOperativoMock ClonarUsuario(UsuarioOperativoMock u) => new()
    {
        IdUsuario = u.IdUsuario,
        Nombre = u.Nombre.Trim(),
        Username = u.Username.Trim(),
        Telefono = u.Telefono.Trim(),
        Rol = u.Rol,
        OperaRutaMovil = u.OperaRutaMovil,
        PinOffline = u.PinOffline.Trim(),
        Dispositivo = u.Dispositivo.Trim(),
        IdUnidadAsignada = u.IdUnidadAsignada,
        Activo = u.Activo,
        SesionBloqueada = u.SesionBloqueada,
        NivelBateriaPct = u.NivelBateriaPct,
        LatitudActual = u.LatitudActual,
        LongitudActual = u.LongitudActual,
        VelocidadKmh = u.VelocidadKmh,
        GpsSegundoPlanoActivo = u.GpsSegundoPlanoActivo,
        UltimoReporteGps = u.UltimoReporteGps
    };

    private static ProductoOperativoMock ClonarProducto(ProductoOperativoMock p) => new()
    {
        IdProducto = p.IdProducto,
        Codigo = p.Codigo.Trim(),
        Descripcion = p.Descripcion.Trim(),
        Sabor = p.Sabor.Trim(),
        Presentacion = p.Presentacion,
        LitrosPorUnidad = p.LitrosPorUnidad,
        BaseLactea = p.BaseLactea,
        DiasVidaAnaquel = p.DiasVidaAnaquel,
        CostoProduccion = p.CostoProduccion,
        PrecioListaGeneral = p.PrecioListaGeneral,
        PrecioMayorista = p.PrecioMayorista,
        StockCamaraFria = p.StockCamaraFria,
        StockCuarentenaDevolucion = p.StockCuarentenaDevolucion,
        StockCuartoMerma = p.StockCuartoMerma,
        StockMinimo = p.StockMinimo,
        LoteFefoActivo = string.IsNullOrWhiteSpace(p.LoteFefoActivo) ? "LOT-20261216-A" : p.LoteFefoActivo,
        DiasParaCaducarLote = p.DiasParaCaducarLote,
        Activo = p.Activo
    };

    private void InicializarDatosSemillaElMirador()
    {
        Usuarios.AddRange(
        [
            new() { IdUsuario = 1, Nombre = "Jonathan Mora", Username = "jmora", Telefono = "674 108 4412", Rol = "ADMIN", OperaRutaMovil = true, PinOffline = "1924", Dispositivo = "Samsung Galaxy S23 · Android 15", IdUnidadAsignada = 4, NivelBateriaPct = 94, LatitudActual = 25.0439m, LongitudActual = -105.4192m, VelocidadKmh = 0m, UltimoReporteGps = "En Planta El Mirador" },
            new() { IdUsuario = 2, Nombre = "Aram Morquecho", Username = "amorquecho", Telefono = "674 115 2089", Rol = "REPARTIDOR", OperaRutaMovil = true, PinOffline = "4810", Dispositivo = "Motorola Edge 40 · Android 14", IdUnidadAsignada = 1, NivelBateriaPct = 82, LatitudActual = 25.0478m, LongitudActual = -105.4231m, VelocidadKmh = 24m, UltimoReporteGps = "Hace 12 seg · Centro Santiago" },
            new() { IdUsuario = 3, Nombre = "Dario Aguirre", Username = "daguirre", Telefono = "674 121 9834", Rol = "REPARTIDOR", OperaRutaMovil = true, PinOffline = "7321", Dispositivo = "Xiaomi Redmi Note 13 · Android 14", IdUnidadAsignada = 2, NivelBateriaPct = 76, LatitudActual = 25.3391m, LongitudActual = -105.7240m, VelocidadKmh = 46m, UltimoReporteGps = "Hace 35 seg · Ruta Tepehuanes" },
            new() { IdUsuario = 4, Nombre = "Alfredo Aguirre", Username = "aaguirre", Telefono = "674 109 7741", Rol = "REPARTIDOR", OperaRutaMovil = true, PinOffline = "5590", Dispositivo = "Samsung Galaxy A54 · Android 14", IdUnidadAsignada = 3, NivelBateriaPct = 68, LatitudActual = 24.4368m, LongitudActual = -105.0725m, VelocidadKmh = 52m, UltimoReporteGps = "Hace 1 min · Nuevo Ideal" },
            new() { IdUsuario = 5, Nombre = "Elena Saucedo", Username = "esaucedo", Telefono = "674 118 3301", Rol = "ALMACEN_LIQUIDADOR", OperaRutaMovil = false, PinOffline = "3301", Dispositivo = "PC Andén Cámara Fría", IdUnidadAsignada = 0, GpsSegundoPlanoActivo = false, UltimoReporteGps = "Backoffice Planta" },
            new() { IdUsuario = 6, Nombre = "Marco Nevárez", Username = "mnevarez", Telefono = "674 120 8842", Rol = "SUPERVISOR", OperaRutaMovil = false, PinOffline = "8842", Dispositivo = "iPad Air Supervisión", IdUnidadAsignada = 0, GpsSegundoPlanoActivo = false, UltimoReporteGps = "Supervisión CEDIS" }
        ]);

        Unidades.AddRange(
        [
            new() { IdUnidad = 1, NumeroEconomico = "CAM-01", Descripcion = "Nissan NP300 Caja Fría Isotérmica", Placas = "FR-4821-C", CapacidadBotellasEq1L = 650, IdUsuarioHabitual = 2, CajaRefrigerada = true },
            new() { IdUnidad = 2, NumeroEconomico = "CAM-02", Descripcion = "Isuzu Elf 200 Ruta Foránea Norte", Placas = "FR-9104-C", CapacidadBotellasEq1L = 950, IdUsuarioHabitual = 3, CajaRefrigerada = true },
            new() { IdUnidad = 3, NumeroEconomico = "CAM-03", Descripcion = "Toyota Hilux Térmica Sierra/Valle", Placas = "DG-2250-B", CapacidadBotellasEq1L = 700, IdUsuarioHabitual = 4, CajaRefrigerada = true },
            new() { IdUnidad = 4, NumeroEconomico = "CAM-04", Descripcion = "Renault Kangoo Reparto Express Local", Placas = "DG-7740-A", CapacidadBotellasEq1L = 380, IdUsuarioHabitual = 1, CajaRefrigerada = false }
        ]);

        Zonas.AddRange(
        [
            new() { IdZona = 1, Nombre = "Zona Local", MunicipioCabecera = "Santiago Papasquiaro", RadioGeocercaMetros = 20, ClientesActivos = 148, DiasVisita = "Lun a Sáb", EsRutaSierraSinRed = false },
            new() { IdZona = 2, Nombre = "Zona Foranea", MunicipioCabecera = "Comunidades Santiago", RadioGeocercaMetros = 35, ClientesActivos = 52, DiasVisita = "Mar, Vie", EsRutaSierraSinRed = false },
            new() { IdZona = 3, Nombre = "Zona Guanacevi", MunicipioCabecera = "Guanaceví", RadioGeocercaMetros = 65, ClientesActivos = 38, DiasVisita = "Mié, Sáb", EsRutaSierraSinRed = true },
            new() { IdZona = 4, Nombre = "Zona Tepehuanes", MunicipioCabecera = "Santa Catarina de Tepehuanes", RadioGeocercaMetros = 45, ClientesActivos = 44, DiasVisita = "Lun, Jue", EsRutaSierraSinRed = true },
            new() { IdZona = 5, Nombre = "Zona Durango", MunicipioCabecera = "Victoria de Durango", RadioGeocercaMetros = 25, ClientesActivos = 36, DiasVisita = "Mar, Vie", EsRutaSierraSinRed = false },
            new() { IdZona = 6, Nombre = "Zona Nuevo Ideal", MunicipioCabecera = "Nuevo Ideal", RadioGeocercaMetros = 30, ClientesActivos = 41, DiasVisita = "Lun, Jue", EsRutaSierraSinRed = false },
            new() { IdZona = 7, Nombre = "Zona Santa Maria", MunicipioCabecera = "Santa María del Oro", RadioGeocercaMetros = 50, ClientesActivos = 19, DiasVisita = "Mié", EsRutaSierraSinRed = true },
            new() { IdZona = 8, Nombre = "Zona Cienega", MunicipioCabecera = "Ciénega de Nuestra Señora", RadioGeocercaMetros = 65, ClientesActivos = 16, DiasVisita = "Vie", EsRutaSierraSinRed = true },
            new() { IdZona = 9, Nombre = "Zona Rodeo", MunicipioCabecera = "Rodeo", RadioGeocercaMetros = 35, ClientesActivos = 18, DiasVisita = "Jue", EsRutaSierraSinRed = false },
            new() { IdZona = 10, Nombre = "Zona Canatlan", MunicipioCabecera = "Canatlán", RadioGeocercaMetros = 30, ClientesActivos = 15, DiasVisita = "Mar, Sáb", EsRutaSierraSinRed = false },
            new() { IdZona = 11, Nombre = "Zona Sierra", MunicipioCabecera = "Alta Sierra / Topia", RadioGeocercaMetros = 80, ClientesActivos = 10, DiasVisita = "Sáb", EsRutaSierraSinRed = true }
        ]);

        // Los 19 SKUs reales de TAMIA.Producto con precios LP003 saneados (0 productos en $0.00)
        Productos.AddRange(
        [
            CrearSku(1, "AL1L", "Agua Limón-Chía 1L", "Limón-Chía", "1 L", 1.0m, false, 16, 10.80m, 23.00m, 20.50m, 220, 6),
            CrearSku(6, "AL1/2L", "Agua Limón-Chía 1/2L", "Limón-Chía", "500 ml", 0.5m, false, 16, 6.60m, 14.50m, 13.00m, 185, 8),
            CrearSku(3, "AH1L", "Agua Horchata 1L", "Horchata", "1 L", 1.0m, true, 8, 12.10m, 23.00m, 20.50m, 160, 3),
            CrearSku(7, "AH1/2L", "Agua Horchata 1/2L", "Horchata", "500 ml", 0.5m, true, 8, 7.40m, 14.50m, 13.00m, 140, 4),
            CrearSku(2, "AJ1L", "Agua Jamaica 1L", "Jamaica", "1 L", 1.0m, false, 18, 9.90m, 23.00m, 20.50m, 210, 9),
            CrearSku(8, "AJ1/2L", "Agua Jamaica 1/2L", "Jamaica", "500 ml", 0.5m, false, 18, 6.20m, 14.50m, 13.00m, 175, 10),
            CrearSku(4, "AR1L", "Agua Rompope 1L", "Rompope", "1 L", 1.0m, true, 9, 13.40m, 25.00m, 22.50m, 95, 4),
            CrearSku(10, "AR1/2L", "Agua Rompope 1/2L", "Rompope", "500 ml", 0.5m, true, 9, 8.10m, 15.50m, 14.00m, 80, 5),
            CrearSku(5, "AT1L", "Agua Tamarindo 1L", "Tamarindo", "1 L", 1.0m, false, 18, 10.20m, 23.00m, 20.50m, 130, 11),
            CrearSku(9, "AT1/2L", "Agua Tamarindo 1/2L", "Tamarindo", "500 ml", 0.5m, false, 18, 6.40m, 14.50m, 13.00m, 115, 11),
            CrearSku(11, "AP1L", "Agua Pinole 1L", "Pinole", "1 L", 1.0m, true, 8, 12.30m, 23.00m, 20.50m, 90, 3),
            CrearSku(12, "AP1/2L", "Agua Pinole 1/2L", "Pinole", "500 ml", 0.5m, true, 8, 7.50m, 14.50m, 13.00m, 75, 4),
            CrearSku(13, "TH1L", "Té Helado 1L", "Té Helado", "1 L", 1.0m, false, 20, 9.50m, 23.00m, 20.50m, 140, 14),
            CrearSku(14, "TH1/2L", "Té Helado 1/2L", "Té Helado", "500 ml", 0.5m, false, 20, 5.90m, 14.50m, 13.00m, 125, 14),
            CrearSku(16, "APÑ1L", "Agua Piña 1L", "Piña", "1 L", 1.0m, false, 14, 10.90m, 23.00m, 20.50m, 110, 7),
            CrearSku(17, "APÑ1/2L", "Agua Piña 1/2L", "Piña", "500 ml", 0.5m, false, 14, 6.80m, 14.50m, 13.00m, 95, 7),
            CrearSku(18, "ATa1L", "Agua Taro 1L", "Taro", "1 L", 1.0m, true, 8, 13.10m, 24.00m, 21.50m, 70, 4),
            CrearSku(19, "ATa1/2L", "Agua Taro 1/2L", "Taro", "500 ml", 0.5m, true, 8, 7.90m, 15.00m, 13.50m, 65, 4),
            CrearSku(15, "A1/4 L", "Agua De Cuartito (Caja 12 pzs)", "Cuartito Surtido", "Caja 1/4 L", 3.0m, false, 18, 62.00m, 115.00m, 105.00m, 48, 12)
        ]);

        Motivos.AddRange(
        [
            new() { IdMotivo = 1, Categoria = "NO_VENTA", Codigo = "resultado04", Descripcion = "Todavía tiene producto en refrigerador", ExigeFotoEvidencia = false },
            new() { IdMotivo = 2, Categoria = "NO_VENTA", Codigo = "resultado03", Descripcion = "Tienda cerrada en horario de ruta", ExigeFotoEvidencia = true },
            new() { IdMotivo = 3, Categoria = "NO_VENTA", Codigo = "resultado02", Descripcion = "Contacto / encargado no encontrado", ExigeFotoEvidencia = false },
            new() { IdMotivo = 4, Categoria = "NO_VENTA", Codigo = "resultado05", Descripcion = "Sin efectivo disponible hoy", ExigeFotoEvidencia = false },
            new() { IdMotivo = 5, Categoria = "NO_VENTA", Codigo = "resultado06", Descripcion = "Otro motivo comercial", ExigeFotoEvidencia = false },
            new() { IdMotivo = 6, Categoria = "DEVOLUCION_SANA", Codigo = "RET-01", Descripcion = "No se desplazó sabor (botella sana en frío)", ExigeFotoEvidencia = false },
            new() { IdMotivo = 7, Categoria = "DEVOLUCION_SANA", Codigo = "RET-02", Descripcion = "Cambio de temporada / ajuste de mix", ExigeFotoEvidencia = false },
            new() { IdMotivo = 8, Categoria = "MERMA_ULLAGE", Codigo = "ULL-01", Descripcion = "Envase roto o abollado en traslado", ExigeFotoEvidencia = true },
            new() { IdMotivo = 9, Categoria = "MERMA_ULLAGE", Codigo = "ULL-02", Descripcion = "Producto caducado o corte de cadena de frío", ExigeFotoEvidencia = true },
            new() { IdMotivo = 10, Categoria = "MERMA_ULLAGE", Codigo = "ULL-03", Descripcion = "Fecha de caducidad próxima (<48h)", ExigeFotoEvidencia = true }
        ]);

        Kardex.AddRange(
        [
            new() { IdMovimiento = 1, FechaHora = DateTime.Today.AddHours(6).AddMinutes(15), IdProducto = 1, ProductoNombre = "Agua Limón-Chía 1L", Ubicacion = "CAMARA_FRIA", Tipo = "ENTRADA_PRODUCCION", Cantidad = 160, SaldoResultante = 220, Responsable = "Elena Saucedo", Observacion = "Lote matutino LOT-20261216-A" },
            new() { IdMovimiento = 2, FechaHora = DateTime.Today.AddHours(6).AddMinutes(25), IdProducto = 3, ProductoNombre = "Agua Horchata 1L", Ubicacion = "CAMARA_FRIA", Tipo = "ENTRADA_PRODUCCION", Cantidad = 140, SaldoResultante = 160, Responsable = "Elena Saucedo", Observacion = "Lote lácteo refrigerado 3°C" },
            new() { IdMovimiento = 3, FechaHora = DateTime.Today.AddHours(6).AddMinutes(55), IdProducto = 2, ProductoNombre = "Agua Jamaica 1L", Ubicacion = "CAMARA_FRIA", Tipo = "SALIDA_CARGA_RUTA", Cantidad = -70, SaldoResultante = 210, Responsable = "Elena Saucedo", Observacion = "Carga CAM-02 Dario Aguirre (Tepehuanes)" }
        ]);

        // Cargas: Aram/Jonathan/Alfredo NOTIFICADA (aceptar en app); Dario ACEPTADA (jornada en curso / liquidación).
        CargasRuta.AddRange(
        [
            new()
            {
                IdRutaCarga = 1,
                Folio = "CRG-20261216-01",
                FechaOperacion = DateTime.Today,
                IdUsuarioChofer = 2,
                NombreChofer = "Aram Morquecho",
                IdUnidad = 1,
                NombreUnidad = "CAM-01 · Nissan NP300 Caja Fría Isotérmica",
                ZonaPrincipal = "Zona Local",
                TipoCarga = "INICIAL",
                Estatus = "NOTIFICADA",
                HoraAsignacion = DateTime.Today.AddHours(7).AddMinutes(5),
                Lineas =
                [
                    new() { IdProducto = 1, Codigo = "AL1L", Producto = "Agua Limón-Chía 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 80 },
                    new() { IdProducto = 3, Codigo = "AH1L", Producto = "Agua Horchata 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 75 },
                    new() { IdProducto = 2, Codigo = "AJ1L", Producto = "Agua Jamaica 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 60 },
                    new() { IdProducto = 6, Codigo = "AL1/2L", Producto = "Agua Limón-Chía 1/2L", Presentacion = "500 ml", LitrosUnidad = 0.5m, PrecioUnitario = 14.50m, CantidadAsignada = 50 },
                    new() { IdProducto = 4, Codigo = "AR1L", Producto = "Agua Rompope 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 25.00m, CantidadAsignada = 30 }
                ]
            },
            new()
            {
                IdRutaCarga = 2,
                Folio = "CRG-20261216-02",
                FechaOperacion = DateTime.Today,
                IdUsuarioChofer = 3,
                NombreChofer = "Dario Aguirre",
                IdUnidad = 2,
                NombreUnidad = "CAM-02 · Isuzu Elf 200 Ruta Foránea Norte",
                ZonaPrincipal = "Zona Tepehuanes",
                TipoCarga = "INICIAL",
                Estatus = "ACEPTADA",
                HoraAsignacion = DateTime.Today.AddHours(6).AddMinutes(40),
                HoraRespuestaChofer = DateTime.Today.AddHours(6).AddMinutes(52),
                VentaEfectivoAcumulada = 3220m,
                VentaTransferenciaAcumulada = 690m,
                VentaCreditoAcumulada = 460m,
                CobranzaEfectivoRutasPrevias = 500m,
                Lineas =
                [
                    new() { IdProducto = 1, Codigo = "AL1L", Producto = "Agua Limón-Chía 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 90, CantidadAceptada = 90, CantidadVendidaRuta = 78, CantidadDevueltaSana = 2, CantidadMermaReportada = 1 },
                    new() { IdProducto = 3, Codigo = "AH1L", Producto = "Agua Horchata 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 80, CantidadAceptada = 80, CantidadVendidaRuta = 72, CantidadCambioManoAMano = 2, CantidadDevueltaSana = 0, CantidadMermaReportada = 2 },
                    new() { IdProducto = 2, Codigo = "AJ1L", Producto = "Agua Jamaica 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 50, CantidadAceptada = 50, CantidadVendidaRuta = 40, CantidadDevueltaSana = 1, CantidadMermaReportada = 0 }
                ]
            },
            new()
            {
                IdRutaCarga = 3,
                Folio = "CRG-20261216-03",
                FechaOperacion = DateTime.Today,
                IdUsuarioChofer = 1,
                NombreChofer = "Jonathan Mora",
                IdUnidad = 4,
                NombreUnidad = "CAM-04 · Unidad Demo Admin (ruta local)",
                ZonaPrincipal = "Zona Local",
                TipoCarga = "INICIAL",
                Estatus = "NOTIFICADA",
                HoraAsignacion = DateTime.Today.AddHours(7).AddMinutes(20),
                Lineas =
                [
                    new() { IdProducto = 1, Codigo = "AL1L", Producto = "Agua Limón-Chía 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 40 },
                    new() { IdProducto = 2, Codigo = "AJ1L", Producto = "Agua Jamaica 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 35 },
                    new() { IdProducto = 3, Codigo = "AH1L", Producto = "Agua Horchata 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 30 }
                ]
            },
            new()
            {
                IdRutaCarga = 4,
                Folio = "CRG-20261216-04",
                FechaOperacion = DateTime.Today,
                IdUsuarioChofer = 4,
                NombreChofer = "Alfredo Aguirre",
                IdUnidad = 3,
                NombreUnidad = "CAM-03 · Nissan NP300 Nuevo Ideal",
                ZonaPrincipal = "Zona Nuevo Ideal",
                TipoCarga = "INICIAL",
                Estatus = "NOTIFICADA",
                HoraAsignacion = DateTime.Today.AddHours(6).AddMinutes(55),
                Lineas =
                [
                    new() { IdProducto = 1, Codigo = "AL1L", Producto = "Agua Limón-Chía 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 70 },
                    new() { IdProducto = 3, Codigo = "AH1L", Producto = "Agua Horchata 1L", Presentacion = "1 L", LitrosUnidad = 1.0m, PrecioUnitario = 23.00m, CantidadAsignada = 55 },
                    new() { IdProducto = 6, Codigo = "AL1/2L", Producto = "Agua Limón-Chía 1/2L", Presentacion = "500 ml", LitrosUnidad = 0.5m, PrecioUnitario = 14.50m, CantidadAsignada = 40 }
                ]
            }
        ]);

        // Clientes y prospectos geolocalizados (con cruce intencional de orden para demostrar optimización TSP 2-Opt)
        ClientesRuta.AddRange(
        [
            new() { IdCliente = 101, Codigo = "CLI-101", NombreNegocio = "Miscelánea Lupita Centro", Encargado = "Guadalupe Nevárez", Telefono = "674 102 3311", Giro = "Miscelánea / Abarrotes", IdZona = 1, Zona = "Zona Local", Direccion = "Calle Hidalgo #214, Centro, Santiago Papasquiaro", Latitud = 25.0458m, Longitud = -105.4201m, IdRepartidorTitular = 2, OrdenRutaActual = 1, CreditoHabilitado = true, LimiteCredito = 2500m, DiasCredito = 15, SaldoActual = 850m, DiasSaldoMasAntiguo = 6, EstatusCensoFrio = "COMODATO_MIRADOR", CodigoQrActivoAsignado = "MIR-REF-001", DiasSinCompra = 2, LitrosPromedioSemana = 64m },
            new() { IdCliente = 102, Codigo = "CLI-102", NombreNegocio = "Súper San Miguel Tagarete", Encargado = "Miguel Ángel Soto", Telefono = "674 114 8720", Giro = "Minisúper", IdZona = 1, Zona = "Zona Local", Direccion = "Blvd. Tagarete #890, Santiago Papasquiaro", Latitud = 25.0569m, Longitud = -105.4312m, IdRepartidorTitular = 2, OrdenRutaActual = 2, CreditoHabilitado = true, LimiteCredito = 4000m, DiasCredito = 15, SaldoActual = 3850m, DiasSaldoMasAntiguo = 19, BloqueadoCredito = false, EstatusCensoFrio = "COMODATO_MIRADOR", CodigoQrActivoAsignado = "MIR-REF-002", DiasSinCompra = 4, LitrosPromedioSemana = 88m },
            new() { IdCliente = 103, Codigo = "CLI-103", NombreNegocio = "Gorditas Doña Chayo", Encargado = "Rosario Corral", Telefono = "674 105 6190", Giro = "Gorditas / Comedor", IdZona = 1, Zona = "Zona Local", Direccion = "Av. Ferrocarril #112, Col. Altamira", Latitud = 25.0412m, Longitud = -105.4158m, IdRepartidorTitular = 2, OrdenRutaActual = 3, OrdenFijoPrioritario = true, VentanaHoraria = "08:00 - 11:30", CreditoHabilitado = true, LimiteCredito = 1800m, DiasCredito = 7, SaldoActual = 0m, EstatusCensoFrio = "EQUIPO_PROPIO", DiasSinCompra = 3, LitrosPromedioSemana = 52m },
            new() { IdCliente = 104, Codigo = "CLI-104", NombreNegocio = "Abarrotes El Pino", Encargado = "Ramiro Díaz", Telefono = "674 109 2204", Giro = "Miscelánea / Abarrotes", IdZona = 1, Zona = "Zona Local", Direccion = "Calle Pino Suárez #405, Col. España", Latitud = 25.0531m, Longitud = -105.4140m, IdRepartidorTitular = 2, OrdenRutaActual = 4, CreditoHabilitado = true, LimiteCredito = 1500m, DiasCredito = 15, SaldoActual = 1500m, DiasSaldoMasAntiguo = 28, BloqueadoCredito = true, EstatusCensoFrio = "COMODATO_MIRADOR", CodigoQrActivoAsignado = "MIR-REF-003", DiasSinCompra = 18, LitrosPromedioSemana = 12m },
            new() { IdCliente = 105, Codigo = "CLI-105", NombreNegocio = "Lonchería El Estudiante", Encargado = "Patricia Meraz", Telefono = "674 117 4510", Giro = "Cafetería / Escuela", IdZona = 1, Zona = "Zona Local", Direccion = "Calle Zaragoza #78, Centro", Latitud = 25.0449m, Longitud = -105.4240m, IdRepartidorTitular = 2, OrdenRutaActual = 5, CreditoHabilitado = false, EstatusCensoFrio = "PENDIENTE_CENSO", DiasSinCompra = 5, LitrosPromedioSemana = 35m },
            new() { IdCliente = 106, Codigo = "PROS-106", NombreNegocio = "Taquería Los Portales", Encargado = "Héctor Barraza", Telefono = "674 125 9012", Giro = "Taquería / Restaurante", IdZona = 1, Zona = "Zona Local", Direccion = "Portal Hidalgo #19, Santiago Papasquiaro", Latitud = 25.0466m, Longitud = -105.4184m, IdRepartidorTitular = 2, OrdenRutaActual = 6, EsProspecto = true, CreditoHabilitado = false, EstatusCensoFrio = "SIN_EQUIPO", DiasSinCompra = 0, LitrosPromedioSemana = 0m },
            new() { IdCliente = 201, Codigo = "CLI-201", NombreNegocio = "Abarrotes Don Chuy Tepehuanes", Encargado = "Jesús Montenegro", Telefono = "674 111 7032", Giro = "Abarrotes Mayorista", IdZona = 4, Zona = "Zona Tepehuanes", Direccion = " Plaza Principal #14, Tepehuanes", Latitud = 25.3402m, Longitud = -105.7248m, IdRepartidorTitular = 3, OrdenRutaActual = 1, CreditoHabilitado = true, LimiteCredito = 5000m, DiasCredito = 15, SaldoActual = 2100m, DiasSaldoMasAntiguo = 9, EstatusCensoFrio = "COMODATO_MIRADOR", CodigoQrActivoAsignado = "MIR-REF-004", DiasSinCompra = 1, LitrosPromedioSemana = 95m },
            new() { IdCliente = 202, Codigo = "CLI-202", NombreNegocio = "Comedor Minero Guanaceví", Encargado = "Leticia Villarreal", Telefono = "674 130 5544", Giro = "Comedor Industrial", IdZona = 3, Zona = "Zona Guanacevi", Direccion = "Carretera a San Pedro #45, Guanaceví", Latitud = 25.9321m, Longitud = -105.9532m, IdRepartidorTitular = 3, OrdenRutaActual = 2, CreditoHabilitado = true, LimiteCredito = 6000m, DiasCredito = 30, SaldoActual = 1450m, DiasSaldoMasAntiguo = 5, EstatusCensoFrio = "COMODATO_MIRADOR", CodigoQrActivoAsignado = "MIR-HIEL-005", DiasSinCompra = 6, LitrosPromedioSemana = 110m },
            new() { IdCliente = 301, Codigo = "CLI-301", NombreNegocio = "Minisúper Las Palmas Menonita", Encargado = "Jacob Peters", Telefono = "677 872 1940", Giro = "Minisúper", IdZona = 6, Zona = "Zona Nuevo Ideal", Direccion = "Av. Constitución #302, Nuevo Ideal", Latitud = 24.8861m, Longitud = -105.0744m, IdRepartidorTitular = 4, OrdenRutaActual = 1, CreditoHabilitado = true, LimiteCredito = 4500m, DiasCredito = 15, SaldoActual = 980m, DiasSaldoMasAntiguo = 4, EstatusCensoFrio = "EQUIPO_PROPIO", DiasSinCompra = 3, LitrosPromedioSemana = 76m },
            new() { IdCliente = 302, Codigo = "CLI-302", NombreNegocio = "Abarrotes Colonia Menonita", Encargado = "Peter Klassen", Telefono = "677 881 2201", Giro = "Miscelánea / Abarrotes", IdZona = 6, Zona = "Zona Nuevo Ideal", Direccion = "Calle Principal #18, Col. Menonita", Latitud = 24.8920m, Longitud = -105.0812m, IdRepartidorTitular = 4, OrdenRutaActual = 2, CreditoHabilitado = true, LimiteCredito = 2200m, DiasCredito = 15, SaldoActual = 400m, DiasSaldoMasAntiguo = 3, EstatusCensoFrio = "PENDIENTE_CENSO", DiasSinCompra = 2, LitrosPromedioSemana = 41m },
            // Ruta demo de Jonathan (ADMIN con OperaRutaMovil): 4 paradas locales listas para check-in/venta
            new() { IdCliente = 401, Codigo = "CLI-401", NombreNegocio = "Miscelánea La Plazuela", Encargado = "Ana Bertha Ruiz", Telefono = "674 100 2210", Giro = "Miscelánea / Abarrotes", IdZona = 1, Zona = "Zona Local", Direccion = "Plazuela Juárez #8, Centro", Latitud = 25.0451m, Longitud = -105.4190m, IdRepartidorTitular = 1, OrdenRutaActual = 1, CreditoHabilitado = true, LimiteCredito = 2000m, DiasCredito = 15, SaldoActual = 320m, DiasSaldoMasAntiguo = 4, EstatusCensoFrio = "EQUIPO_PROPIO", DiasSinCompra = 1, LitrosPromedioSemana = 48m },
            new() { IdCliente = 402, Codigo = "CLI-402", NombreNegocio = "Comedor El Andén", Encargado = "José Luis Gallegos", Telefono = "674 103 7788", Giro = "Comedor / Lonchería", IdZona = 1, Zona = "Zona Local", Direccion = "Andén Ferrocarril #3", Latitud = 25.0425m, Longitud = -105.4175m, IdRepartidorTitular = 1, OrdenRutaActual = 2, CreditoHabilitado = false, EstatusCensoFrio = "SIN_EQUIPO", DiasSinCompra = 2, LitrosPromedioSemana = 36m },
            new() { IdCliente = 403, Codigo = "CLI-403", NombreNegocio = "Abarrotes Doña Licha", Encargado = "Alicia Nevárez", Telefono = "674 106 4411", Giro = "Miscelánea / Abarrotes", IdZona = 1, Zona = "Zona Local", Direccion = "Calle Independencia #120", Latitud = 25.0480m, Longitud = -105.4215m, IdRepartidorTitular = 1, OrdenRutaActual = 3, CreditoHabilitado = true, LimiteCredito = 1500m, DiasCredito = 7, SaldoActual = 0m, EstatusCensoFrio = "COMODATO_MIRADOR", CodigoQrActivoAsignado = "MIR-REF-006", DiasSinCompra = 3, LitrosPromedioSemana = 55m },
            new() { IdCliente = 404, Codigo = "PROS-404", NombreNegocio = "Café de la Esquina (Prospecto)", Encargado = "Marisol Quintero", Telefono = "674 119 3300", Giro = "Cafetería / Escuela", IdZona = 1, Zona = "Zona Local", Direccion = "Esquina Madero y 5 de Mayo", Latitud = 25.0460m, Longitud = -105.4222m, IdRepartidorTitular = 1, OrdenRutaActual = 4, EsProspecto = true, CreditoHabilitado = false, EstatusCensoFrio = "PENDIENTE_CENSO", DiasSinCompra = 0, LitrosPromedioSemana = 0m }
        ]);

        // Cola offline pendiente (Dario en sierra) para probar Sync/Cierre
        ColaOfflineMovil.AddRange(
        [
            new()
            {
                ClientGuid = Guid.Parse("a1111111-1111-4111-8111-111111111111"),
                HoraCaptura = DateTime.Today.AddHours(9).AddMinutes(18),
                TipoOperacion = "VENTA",
                ClienteNombre = "Abarrotes Don Chuy Tepehuanes",
                Resumen = "78 Limón-Chía + 72 Horchata · $3,220 efectivo (sin red)",
                Sincronizado = false
            },
            new()
            {
                ClientGuid = Guid.Parse("a2222222-2222-4222-8222-222222222222"),
                HoraCaptura = DateTime.Today.AddHours(10).AddMinutes(5),
                TipoOperacion = "NO_VENTA",
                ClienteNombre = "Comedor Minero Guanaceví",
                Resumen = "Motivo: Todavía tiene producto · foto fachada pendiente sync",
                Sincronizado = false
            }
        ]);

        MovimientosCredito.AddRange(
        [
            new() { IdMovimiento = 1, Fecha = DateTime.Today.AddDays(-6), IdCliente = 101, NombreCliente = "Miscelánea Lupita Centro", Tipo = "CARGO_VENTA", MetodoPago = "CREDITO", Cargo = 850m, Abono = 0m, SaldoResultante = 850m, FolioReferencia = "PED-11482", RegistradoPor = "Aram Morquecho" },
            new() { IdMovimiento = 2, Fecha = DateTime.Today.AddDays(-19), IdCliente = 102, NombreCliente = "Súper San Miguel Tagarete", Tipo = "SALDO_INICIAL", MetodoPago = "CREDITO", Cargo = 4350m, Abono = 0m, SaldoResultante = 4350m, FolioReferencia = "LIBRETA-DIC", RegistradoPor = "Jonathan Mora" },
            new() { IdMovimiento = 3, Fecha = DateTime.Today.AddDays(-4), IdCliente = 102, NombreCliente = "Súper San Miguel Tagarete", Tipo = "ABONO_RUTA", MetodoPago = "EFECTIVO", Cargo = 0m, Abono = 500m, SaldoResultante = 3850m, FolioReferencia = "REC-1212-1040", RegistradoPor = "Aram Morquecho" },
            new() { IdMovimiento = 4, Fecha = DateTime.Today.AddDays(-28), IdCliente = 104, NombreCliente = "Abarrotes El Pino", Tipo = "SALDO_INICIAL", MetodoPago = "CREDITO", Cargo = 1500m, Abono = 0m, SaldoResultante = 1500m, FolioReferencia = "LIBRETA-NOV", RegistradoPor = "Jonathan Mora" }
        ]);

        PinesCredito.Add(new PinAutorizacionCreditoMock
        {
            IdAutorizacion = 1,
            CodigoPin6Digitos = "642910",
            IdCliente = 102,
            NombreCliente = "Súper San Miguel Tagarete",
            Repartidor = "Aram Morquecho",
            MontoExtraAutorizado = 900m,
            FechaGeneracion = DateTime.Today.AddHours(8).AddMinutes(15)
        });

        ActivosComodato.AddRange(
        [
            new() { IdActivo = 1, CodigoQr = "MIR-REF-001", TipoActivo = "REFRI_1_PUERTA", MarcaModelo = "Imbera VR-17 Cristal El Mirador", NumeroSerie = "IMB-2025-8841", CostoAdquisicion = 13500m, MetaMinimaLitrosSemana = 45m, Estatus = "ASIGNADO_CLIENTE", IdClienteAsignado = 101, NombreClienteAsignado = "Miscelánea Lupita Centro", ZonaCliente = "Zona Local", LitrosPromedioActualSemana = 64m, DiasSinCompraCliente = 2, UltimaFotoAuditoria = DateTime.Today.AddDays(-2), EstadoUltimaAuditoria = "OPTIMO" },
            new() { IdActivo = 2, CodigoQr = "MIR-REF-002", TipoActivo = "REFRI_2_PUERTAS", MarcaModelo = "Imbera VR-26 Doble Puerta LED", NumeroSerie = "IMB-2025-9912", CostoAdquisicion = 21900m, MetaMinimaLitrosSemana = 75m, Estatus = "ASIGNADO_CLIENTE", IdClienteAsignado = 102, NombreClienteAsignado = "Súper San Miguel Tagarete", ZonaCliente = "Zona Local", LitrosPromedioActualSemana = 88m, DiasSinCompraCliente = 4, UltimaFotoAuditoria = DateTime.Today.AddDays(-5), EstadoUltimaAuditoria = "LIMPIO_EXHIBIDO" },
            new() { IdActivo = 3, CodigoQr = "MIR-REF-003", TipoActivo = "REFRI_1_PUERTA", MarcaModelo = "Ojeda RV-14 Vinil Naranja", NumeroSerie = "OJD-2024-3310", CostoAdquisicion = 11800m, MetaMinimaLitrosSemana = 40m, Estatus = "ASIGNADO_CLIENTE", IdClienteAsignado = 104, NombreClienteAsignado = "Abarrotes El Pino", ZonaCliente = "Zona Local", LitrosPromedioActualSemana = 12m, DiasSinCompraCliente = 18, UltimaFotoAuditoria = DateTime.Today.AddDays(-19), EstadoUltimaAuditoria = "INVADIDO_OTRA_MARCA" },
            new() { IdActivo = 4, CodigoQr = "MIR-REF-004", TipoActivo = "REFRI_1_PUERTA", MarcaModelo = "Imbera VR-17 Cristal El Mirador", NumeroSerie = "IMB-2025-8890", CostoAdquisicion = 13500m, MetaMinimaLitrosSemana = 50m, Estatus = "ASIGNADO_CLIENTE", IdClienteAsignado = 201, NombreClienteAsignado = "Abarrotes Don Chuy Tepehuanes", ZonaCliente = "Zona Tepehuanes", LitrosPromedioActualSemana = 95m, DiasSinCompraCliente = 1, UltimaFotoAuditoria = DateTime.Today.AddDays(-1), EstadoUltimaAuditoria = "OPTIMO" },
            new() { IdActivo = 5, CodigoQr = "MIR-HIEL-005", TipoActivo = "HIELERA_GRANDE", MarcaModelo = "Coleman 100QT Rotulada El Mirador", NumeroSerie = "COL-2025-1102", CostoAdquisicion = 2650m, MetaMinimaLitrosSemana = 30m, Estatus = "ASIGNADO_CLIENTE", IdClienteAsignado = 202, NombreClienteAsignado = "Comedor Minero Guanaceví", ZonaCliente = "Zona Guanacevi", LitrosPromedioActualSemana = 110m, DiasSinCompraCliente = 6, UltimaFotoAuditoria = DateTime.Today.AddDays(-6), EstadoUltimaAuditoria = "OPTIMO" },
            new() { IdActivo = 6, CodigoQr = "MIR-REF-006", TipoActivo = "REFRI_1_PUERTA", MarcaModelo = "Imbera VR-17 Nuevo en Planta", NumeroSerie = "IMB-2026-1204", CostoAdquisicion = 13900m, MetaMinimaLitrosSemana = 45m, Estatus = "DISPONIBLE_PLANTA", IdClienteAsignado = 0, NombreClienteAsignado = "En Planta (Disponible)", ZonaCliente = "Planta Santiago", LitrosPromedioActualSemana = 0m, DiasSinCompraCliente = 0, UltimaFotoAuditoria = DateTime.Today, EstadoUltimaAuditoria = "OPTIMO" }
        ]);

        SolicitudesComodato.AddRange(
        [
            new() { IdSolicitud = 1, Folio = "SOL-FRIO-001", FechaSolicitud = DateTime.Today.AddDays(-1), IdCliente = 106, NombreCliente = "Taquería Los Portales", ClienteEsProspecto = true, TelefonoCliente = "674 125 9012", Zona = "Zona Local", SolicitadoPorRepartidor = "Aram Morquecho", TipoEquipoSolicitado = "REFRI_1_PUERTA", LitrosCompromisoSemanal = 55m, ComentarioCampo = "Prospecto de alto tráfico frente a la plaza; pide refri vitrina para meter los 8 sabores.", EtiquetaFotoEspacio = "Foto_Esquina_Caja_Contacto110V.jpg", Estatus = "NUEVA" },
            new() { IdSolicitud = 2, Folio = "SOL-FRIO-002", FechaSolicitud = DateTime.Today.AddDays(-3), IdCliente = 105, NombreCliente = "Lonchería El Estudiante", ClienteEsProspecto = false, TelefonoCliente = "674 117 4510", Zona = "Zona Local", SolicitadoPorRepartidor = "Aram Morquecho", TipoEquipoSolicitado = "HIELERA_GRANDE", LitrosCompromisoSemanal = 38m, ComentarioCampo = "Requiere hielera mostrador para hora de recreo.", EtiquetaFotoEspacio = "Foto_Barra_Loncheria_Zaragoza.jpg", Estatus = "EN_COTIZACION", MontoCotizacion = 0m, NotasAdmin = "Validando contrato de comodato con Sra. Patricia" }
        ]);

        BitacoraFotosComodato.AddRange(
        [
            new() { IdBitacora = 1, FechaHora = DateTime.Today.AddDays(-2).AddHours(11), CodigoQr = "MIR-REF-001", IdCliente = 101, NombreCliente = "Miscelánea Lupita Centro", Repartidor = "Aram Morquecho", EstadoFisico = "OPTIMO", QrEscaneadoEnSitio = true, DescripcionFoto = "Refri_Lupita_FrenteCompleto_4C.jpg", Observacion = "3 parrillas llenas con Horchata, Jamaica y Limón-Chía al frente." },
            new() { IdBitacora = 2, FechaHora = DateTime.Today.AddDays(-19).AddHours(13), CodigoQr = "MIR-REF-003", IdCliente = 104, NombreCliente = "Abarrotes El Pino", Repartidor = "Aram Morquecho", EstadoFisico = "INVADIDO_OTRA_MARCA", QrEscaneadoEnSitio = true, DescripcionFoto = "Refri_ElPino_ParrillaInvadida.jpg", Observacion = "Cliente colocó refrescos externos en las 2 charolas inferiores y tiene saldo vencido." }
        ]);

        AlertasGps.AddRange(
        [
            new() { IdAlerta = 1, Hora = DateTime.Today.AddHours(9).AddMinutes(42), Repartidor = "Dario Aguirre", Cliente = "Abarrotes La Curva", Severidad = "MEDIA", Titulo = "Intento de visita a 58 m del pin registrado", Detalle = "Rebote de señal en techo metálico en entrada a Tepehuanes; validado tras acercarse a 16 m." },
            new() { IdAlerta = 2, Hora = DateTime.Today.AddHours(10).AddMinutes(15), Repartidor = "Aram Morquecho", Cliente = "Abarrotes El Pino", Severidad = "ALTA", Titulo = "Refrigerador MIR-REF-003 cumple 18 días sin compra", Detalle = "Candidato prioritario a retiro y reubicación hacia Taquería Los Portales." }
        ]);
    }

    private static ProductoOperativoMock CrearSku(
        int id, string codigo, string desc, string sabor, string pres, decimal litros,
        bool lactea, int diasAnaquel, decimal costo, decimal precio, decimal mayoreo, int stock, int diasCaducar) => new()
    {
        IdProducto = id,
        Codigo = codigo,
        Descripcion = desc,
        Sabor = sabor,
        Presentacion = pres,
        LitrosPorUnidad = litros,
        BaseLactea = lactea,
        DiasVidaAnaquel = diasAnaquel,
        CostoProduccion = costo,
        PrecioListaGeneral = precio,
        PrecioMayorista = mayoreo,
        StockCamaraFria = stock,
        StockMinimo = pres == "Caja 1/4 L" ? 20 : 60,
        LoteFefoActivo = $"LOT-202612-{(lactea ? "LAC" : "FRU")}{id:00}",
        DiasParaCaducarLote = diasCaducar,
        Activo = true
    };
}
