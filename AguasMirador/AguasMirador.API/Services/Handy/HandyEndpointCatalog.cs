namespace AguasMirador.API.Services.Handy;

/// <summary>Clasificación de un GET Handy para el probe.</summary>
public enum HandyProbeKind
{
	/// <summary>Lista paginada (page/max).</summary>
	List = 0,
	/// <summary>GET simple sin paginación (tax, sat, summary…).</summary>
	Simple = 1,
	/// <summary>Requiere id de usuario (después del listado user).</summary>
	NeedsUserId = 2,
	/// <summary>Requiere código de cliente.</summary>
	NeedsCustomerCode = 3,
	/// <summary>Requiere id de pedido Handy.</summary>
	NeedsSalesOrderId = 4,
	/// <summary>Requiere código de lista de precios.</summary>
	NeedsPriceListCode = 5,
	/// <summary>Requiere código de producto.</summary>
	NeedsProductCode = 6
}

/// <summary>Definición de un endpoint GET a probar.</summary>
public sealed class HandyProbeEndpoint
{
	/// <summary>Grupo funcional (Pedidos, Clientes…).</summary>
	public string Grupo { get; init; } = string.Empty;

	/// <summary>Path relativo bajo /api/v2 (puede contener {userId}, {customerCode}…).</summary>
	public string PathTemplate { get; init; } = string.Empty;

	/// <summary>Nombre del arreglo JSON esperado (vacío = raíz objeto o array libre).</summary>
	public string ArrayProperty { get; init; } = string.Empty;

	/// <summary>Tipo de resolución de path.</summary>
	public HandyProbeKind Kind { get; init; } = HandyProbeKind.List;

	/// <summary>Si true, agrega ventana start/end (últimos 30 días) a la query.</summary>
	public bool UseDateWindow { get; init; }

	/// <summary>Identificador estable del endpoint (para logs).</summary>
	public string Key => PathTemplate;
}

/// <summary>
/// Catálogo cerrado de TODOS los GET documentados en Handy REST API v2 (solo lectura).
/// Fuente: https://api.handy.la/references/rest-api/v2/
/// </summary>
public static class HandyEndpointCatalog
{
	/// <summary>Lista completa de GETs a invocar en el probe (sin POST/PUT/PATCH/DELETE).</summary>
	public static IReadOnlyList<HandyProbeEndpoint> All { get; } = Build();

	private static IReadOnlyList<HandyProbeEndpoint> Build()
	{
		var list = new List<HandyProbeEndpoint>();

		void L(string grupo, string path, string arr, bool dates = false, HandyProbeKind kind = HandyProbeKind.List)
			=> list.Add(new HandyProbeEndpoint
			{
				Grupo = grupo,
				PathTemplate = path,
				ArrayProperty = arr,
				UseDateWindow = dates,
				Kind = kind
			});

		void S(string grupo, string path, string arr = "")
			=> L(grupo, path, arr, false, HandyProbeKind.Simple);

		// —— Pedidos ——
		L("Pedidos", "salesOrder", "salesOrders", dates: true);
		S("Pedidos", "salesOrder/summary", "");
		L("Pedidos", "salesOrder/{salesOrderId}/reconciliation", "", kind: HandyProbeKind.NeedsSalesOrderId);
		L("Pedidos", "customer/{customerCode}/salesOrder", "salesOrders", dates: true, kind: HandyProbeKind.NeedsCustomerCode);
		L("Pedidos", "user/{userId}/salesOrder", "salesOrders", dates: true, kind: HandyProbeKind.NeedsUserId);
		L("Pedidos", "priceList/{priceListCode}/salesOrder", "salesOrders", dates: true, kind: HandyProbeKind.NeedsPriceListCode);
		S("Pedidos", "salesOrderType", "salesOrderTypes");

		// —— Rutas / entregas ——
		L("Rutas", "route", "routes", dates: true);
		L("Rutas", "user/{userId}/route", "routes", dates: true, kind: HandyProbeKind.NeedsUserId);
		L("Rutas", "user/{userId}/route/current", "", kind: HandyProbeKind.NeedsUserId);
		L("Rutas", "user/{userId}/route/salesOrders", "salesOrders", dates: true, kind: HandyProbeKind.NeedsUserId);
		L("Rutas", "user/{userId}/deliveries", "deliveries", dates: true, kind: HandyProbeKind.NeedsUserId);

		// —— Clientes ——
		L("Clientes", "customer", "customers");
		L("Clientes", "customer/{customerCode}/paymentLog", "paymentLogs", dates: true, kind: HandyProbeKind.NeedsCustomerCode);
		L("Clientes", "customer/{customerCode}/visit", "visits", dates: true, kind: HandyProbeKind.NeedsCustomerCode);
		L("Clientes", "customer/{customerCode}/scheduledVisit", "scheduledVisits", kind: HandyProbeKind.NeedsCustomerCode);
		L("Clientes", "customer/{customerCode}/formResponse", "formResponses", kind: HandyProbeKind.NeedsCustomerCode);
		L("Clientes", "customer/{customerCode}/balanceMovements", "balanceMovements", dates: true, kind: HandyProbeKind.NeedsCustomerCode);
		L("Clientes", "customer/{customerCode}/isDefaulter", "", kind: HandyProbeKind.NeedsCustomerCode);
		L("Clientes", "customer/{customerCode}/customerProductPrice", "customerProductPrices", kind: HandyProbeKind.NeedsCustomerCode);

		// —— Productos ——
		L("Productos", "product", "products");
		L("Productos", "product/{productCode}/customerProductPrice", "customerProductPrices", kind: HandyProbeKind.NeedsProductCode);
		S("Productos", "productCategory", "productCategories");
		S("Productos", "productFamily", "productFamilies");
		// alias doc: family
		S("Productos", "family", "families");

		// —— Listas de precios / descuentos ——
		S("Precios", "priceList", "priceLists");
		S("Precios", "customerProductPrice", "customerProductPrices");
		S("Precios", "quantityDiscount", "quantityDiscounts");
		L("Precios", "product/{productCode}/quantityDiscount", "quantityDiscounts", kind: HandyProbeKind.NeedsProductCode);

		// —— Usuarios ——
		S("Usuarios", "user", "users");
		L("Usuarios", "user/{userId}/paymentLog", "paymentLogs", dates: true, kind: HandyProbeKind.NeedsUserId);
		L("Usuarios", "user/{userId}/visit", "visits", dates: true, kind: HandyProbeKind.NeedsUserId);
		L("Usuarios", "user/{userId}/scheduledVisit", "scheduledVisits", kind: HandyProbeKind.NeedsUserId);
		L("Usuarios", "user/{userId}/formResponse", "formResponses", kind: HandyProbeKind.NeedsUserId);
		L("Usuarios", "user/{userId}/locationHistory", "locations", dates: true, kind: HandyProbeKind.NeedsUserId);
		L("Usuarios", "user/{userId}/distanceTravelled", "", dates: true, kind: HandyProbeKind.NeedsUserId);

		// —— Visitas ——
		L("Visitas", "visit", "visits", dates: true);
		S("Visitas", "scheduledVisit", "scheduledVisits");
		S("Visitas", "visitResult", "visitResults");

		// —— Formularios ——
		S("Formularios", "formResponse", "formResponses");

		// —— Pagos ——
		L("Pagos", "paymentLog", "paymentLogs", dates: true);
		L("Pagos", "payment/delivery", "payments", dates: true);
		S("Pagos", "payment/delivery/summary", "");

		// —— Promociones / metas ——
		S("Promociones", "promotion", "promotions");
		S("Metas", "salesGoal", "salesGoals");

		// —— Inventario ——
		S("Inventario", "inventory", "inventories");
		L("Inventario", "inventory/movement", "inventoryMovements", dates: true);
		S("Inventario", "deliveryBalance", "deliveryBalances");

		// —— Notas de crédito ——
		L("NotasCredito", "creditNote", "creditNotes", dates: true);

		// —— Catálogos secundarios ——
		S("Catalogos", "category", "categories");
		S("Catalogos", "zone", "zones");
		S("Catalogos", "returnReason", "returnReasons");
		S("Catalogos", "tax", "taxes");
		S("Catalogos", "satProduct", "satProducts");
		S("Catalogos", "satUnit", "satUnits");
		S("Catalogos", "fiscalRegime", "fiscalRegimes");
		S("Catalogos", "cfdiUse", "cfdiUses");
		S("Catalogos", "company", "");
		S("Catalogos", "company/config", "");

		return list;
	}
}
