// ============================================================================
// Aguas Frescas El Mirador® — Motor de Mapa Interactivo Leaflet (mirador-map.js)
// Usa mosaicos 100% gratuitos SIN API KEY (OpenStreetMap oficial + Satélite Esri),
// pines circulares numerados (#1..#N), polilínea secuencial y spiderfy ligero.
// ============================================================================
window.miradorMap = (() => {
    const instances = new Map();

    function escapeHtml(value) {
        return String(value ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function statusColor(estado) {
        const s = String(estado ?? '').toLowerCase();
        if (s.includes('riesgo') || s.includes('sin venta') || s.includes('inactivo') || s.includes('sin compras')) return '#C23B4A';
        if (s.includes('surtir')) return '#D97706';
        if (s.includes('venta') || s.includes('activo')) return '#F27A1A';
        return '#5E9E28';
    }

    function buildPinIcon(orden, estado, selected) {
        const bg = selected ? '#121212' : statusColor(estado);
        const fg = '#FFFFFF';
        const ring = selected
            ? '0 0 0 6px rgba(242, 122, 26, 0.38), 0 8px 18px rgba(18,18,18,0.4)'
            : '0 4px 12px rgba(18,18,18,0.3)';
        const size = selected ? 36 : 30;
        const border = selected ? '2.5px solid #F27A1A' : '2px solid #FFFFFF';

        return L.divIcon({
            className: 'mirador-div-icon',
            iconSize: [size, size],
            iconAnchor: [size / 2, size / 2],
            popupAnchor: [0, -(size / 2)],
            html: `<div style="
                width:${size}px;height:${size}px;border-radius:50%;
                background:${bg};color:${fg};border:${border};
                box-shadow:${ring};
                display:flex;align-items:center;justify-content:center;
                font-family:'IBM Plex Mono',monospace;font-weight:700;
                font-size:${selected ? '0.82rem' : '0.73rem'};
                transition:transform .2s ease;
            ">${orden}</div>`
        });
    }

    // Desplaza sutilmente (~12 m) clientes que comparten exactamente la misma lat/lon
    function applyMicroOffsets(validStops) {
        const groups = new Map();
        validStops.forEach(s => {
            const key = `${Number(s.lat).toFixed(5)}_${Number(s.lng).toFixed(5)}`;
            if (!groups.has(key)) groups.set(key, []);
            groups.get(key).push(s);
        });

        return validStops.map(s => {
            const key = `${Number(s.lat).toFixed(5)}_${Number(s.lng).toFixed(5)}`;
            const bucket = groups.get(key);
            if (!bucket || bucket.length <= 1) {
                return { ...s, plotLat: Number(s.lat), plotLng: Number(s.lng) };
            }
            const idx = bucket.indexOf(s);
            const angle = (2 * Math.PI * idx) / bucket.length;
            const radius = 0.00011;
            return {
                ...s,
                plotLat: Number(s.lat) + Math.sin(angle) * radius,
                plotLng: Number(s.lng) + Math.cos(angle) * radius
            };
        });
    }

    function ensureInstance(elementId) {
        let state = instances.get(elementId);
        const el = document.getElementById(elementId);
        if (!el || typeof L === 'undefined') return null;

        if (state && state.el !== el) {
            try { state.map.remove(); } catch { }
            instances.delete(elementId);
            state = null;
        }

        if (!state) {
            // Centro inicial: Santiago Papasquiaro, Durango
            const map = L.map(el, {
                zoomControl: true,
                scrollWheelZoom: true
            }).setView([25.0439, -105.4192], 13);

            // Capas 100% gratuitas sin API key (OpenStreetMap Calles + Esri Calles + Esri Satélite)
            const osmCalles = L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
                maxZoom: 19,
                attribution: '&copy; OpenStreetMap contributors'
            }).addTo(map);

            const esriCalles = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}', {
                maxZoom: 19,
                attribution: 'Tiles &copy; Esri'
            });

            const esriSatelite = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', {
                maxZoom: 19,
                attribution: 'Imagery &copy; Esri'
            });

            L.control.layers(
                {
                    'Calles (OpenStreetMap)': osmCalles,
                    'Carreteras (Esri)': esriCalles,
                    'Satélite': esriSatelite
                },
                null,
                { position: 'topright' }
            ).addTo(map);

            const routeLayer = L.layerGroup().addTo(map);
            const markersLayer = L.layerGroup().addTo(map);

            state = {
                el,
                map,
                routeLayer,
                markersLayer,
                markersByClient: new Map(),
                stopsByClient: new Map(),
                bounds: null,
                selectedClientId: 0,
                dotNetRef: null
            };
            instances.set(elementId, state);
        }

        return state;
    }

    function renderRoute(elementId, stops, showPolyline, selectedClientId, dotNetRef) {
        const state = ensureInstance(elementId);
        if (!state) return;

        state.dotNetRef = dotNetRef;
        state.selectedClientId = selectedClientId || 0;
        state.routeLayer.clearLayers();
        state.markersLayer.clearLayers();
        state.markersByClient.clear();
        state.stopsByClient.clear();

        const validRaw = (stops || []).filter(s => s && s.tieneGps && Number(s.lat) !== 0 && Number(s.lng) !== 0);
        const valid = applyMicroOffsets(validRaw);

        if (valid.length === 0) {
            state.bounds = null;
            setTimeout(() => state.map.invalidateSize(), 80);
            return;
        }

        const latLngs = [];

        valid.forEach(stop => {
            const pos = [stop.plotLat, stop.plotLng];
            latLngs.push(pos);
            state.stopsByClient.set(stop.idCliente, stop);

            const isSel = stop.idCliente === state.selectedClientId;
            const marker = L.marker(pos, {
                icon: buildPinIcon(stop.orden, stop.estado, isSel),
                zIndexOffset: isSel ? 900 : 100
            });

            const popupHtml = `
                <div class="mirador-popup-body">
                    <div class="mirador-popup-head">
                        <span class="mirador-popup-num">#${stop.orden}</span>
                        <span class="mirador-popup-giro">${escapeHtml(stop.giro)}</span>
                    </div>
                    <div class="mirador-popup-title">${escapeHtml(stop.cliente)}</div>
                    ${stop.encargado ? `<div class="mirador-popup-meta"><strong>Encargado:</strong> ${escapeHtml(stop.encargado)}</div>` : ''}
                    ${stop.direccion ? `<div class="mirador-popup-meta">${escapeHtml(stop.direccion)}</div>` : ''}
                    <div class="mirador-popup-stats">
                        <span>🕒 ${escapeHtml(stop.horario)}</span>
                        <span>🧾 ${escapeHtml(stop.ultimaCompra)}</span>
                    </div>
                    <button type="button" class="mirador-popup-btn"
                        onclick="window.miradorMap.openHistory('${escapeHtml(elementId)}', ${stop.idCliente})">
                        Ver historial de pedidos
                    </button>
                </div>
            `;

            marker.bindPopup(popupHtml, { maxWidth: 290, className: 'mirador-leaflet-popup' });

            marker.on('click', () => {
                highlightMarker(state, stop.idCliente);
                if (state.dotNetRef) {
                    state.dotNetRef.invokeMethodAsync('OnMapPinClicked', stop.idCliente);
                }
                const rowEl = document.getElementById(`mirador-stop-${stop.idCliente}`);
                if (rowEl && rowEl.scrollIntoView) {
                    rowEl.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                }
            });

            marker.addTo(state.markersLayer);
            state.markersByClient.set(stop.idCliente, marker);
        });

        if (showPolyline && latLngs.length >= 2) {
            L.polyline(latLngs, {
                color: '#FFFFFF',
                weight: 6,
                opacity: 0.9,
                lineJoin: 'round'
            }).addTo(state.routeLayer);

            L.polyline(latLngs, {
                color: '#F27A1A',
                weight: 3.5,
                opacity: 0.92,
                dashArray: '8, 6',
                lineJoin: 'round'
            }).addTo(state.routeLayer);
        }

        state.bounds = L.latLngBounds(latLngs);
        setTimeout(() => {
            state.map.invalidateSize();
            if (state.bounds && state.bounds.isValid()) {
                state.map.fitBounds(state.bounds, { padding: [36, 36], maxZoom: 16 });
            }
        }, 90);
    }

    function highlightMarker(state, clientId) {
        const prevId = state.selectedClientId;
        state.selectedClientId = clientId;

        if (prevId && state.markersByClient.has(prevId)) {
            const prevStop = state.stopsByClient.get(prevId);
            const prevMarker = state.markersByClient.get(prevId);
            if (prevStop && prevMarker) {
                prevMarker.setIcon(buildPinIcon(prevStop.orden, prevStop.estado, false));
                prevMarker.setZIndexOffset(100);
            }
        }

        if (clientId && state.markersByClient.has(clientId)) {
            const curStop = state.stopsByClient.get(clientId);
            const curMarker = state.markersByClient.get(clientId);
            if (curStop && curMarker) {
                curMarker.setIcon(buildPinIcon(curStop.orden, curStop.estado, true));
                curMarker.setZIndexOffset(900);
            }
        }
    }

    function focusStop(elementId, clientId) {
        const state = instances.get(elementId);
        if (!state) return;

        highlightMarker(state, clientId);
        const marker = state.markersByClient.get(clientId);
        if (marker) {
            const targetZoom = Math.max(state.map.getZoom(), 15);
            state.map.flyTo(marker.getLatLng(), targetZoom, { duration: 0.45 });
            marker.openPopup();
        }
    }

    function fitAll(elementId) {
        const state = instances.get(elementId);
        if (!state) return;
        state.map.invalidateSize();
        if (state.bounds && state.bounds.isValid()) {
            state.map.fitBounds(state.bounds, { padding: [36, 36], maxZoom: 16 });
        }
    }

    function openHistory(elementId, clientId) {
        const state = instances.get(elementId);
        if (state && state.dotNetRef) {
            state.dotNetRef.invokeMethodAsync('OnMapOpenHistory', clientId);
        }
    }

    function renderSingleClient(elementId, pin) {
        const state = ensureInstance(elementId);
        if (!state) return;

        state.routeLayer.clearLayers();
        state.markersLayer.clearLayers();
        state.markersByClient.clear();
        state.stopsByClient.clear();

        if (!pin || !pin.tieneGps || Number(pin.lat) === 0 || Number(pin.lng) === 0) {
            state.bounds = null;
            setTimeout(() => state.map.invalidateSize(), 80);
            return;
        }

        const pos = [Number(pin.lat), Number(pin.lng)];
        const marker = L.marker(pos, {
            icon: buildPinIcon('★', pin.estado || 'activo', true),
            zIndexOffset: 900
        });

        const popupHtml = `
            <div class="mirador-popup-body">
                <div class="mirador-popup-head">
                    <span class="mirador-popup-num">${escapeHtml(pin.codigo || 'CLIENTE')}</span>
                    <span class="mirador-popup-giro">${escapeHtml(pin.giro || 'Sin giro')}</span>
                </div>
                <div class="mirador-popup-title">${escapeHtml(pin.nombre)}</div>
                ${pin.direccion ? `<div class="mirador-popup-meta">📍 ${escapeHtml(pin.direccion)}</div>` : ''}
                ${pin.repartidor ? `<div class="mirador-popup-meta"><strong>Repartidor:</strong> ${escapeHtml(pin.repartidor)}</div>` : ''}
                <div class="mirador-popup-stats">
                    <span>📅 ${escapeHtml(pin.diasVisita || 'Sin horario')}</span>
                    <span>🧾 ${escapeHtml(pin.ultimaCompra || 'Sin compras')}</span>
                </div>
            </div>
        `;

        marker.bindPopup(popupHtml, { maxWidth: 300, className: 'mirador-leaflet-popup' });
        marker.addTo(state.markersLayer);
        state.bounds = L.latLngBounds([pos]);

        setTimeout(() => {
            state.map.invalidateSize();
            state.map.setView(pos, 16);
            marker.openPopup();
        }, 100);
    }

    function dispose(elementId) {
        const state = instances.get(elementId);
        if (!state) return;
        try { state.map.remove(); } catch { }
        instances.delete(elementId);
    }

    return {
        renderRoute,
        renderSingleClient,
        focusStop,
        fitAll,
        openHistory,
        dispose
    };
})();
