# Matriz probe Handy — El Mirador

- **Run:** `2`
- **Fecha UTC:** 2026-12-10 17:51:56
- **Endpoints en catálogo:** 59

| Grupo | Endpoint | HTTP | Filas | Datos | Campos poblados | Error |
|-------|----------|------|------:|:-----:|-----------------|-------|
| Catalogos | `https://hub.handy.la/api/v2/category?page=1&max=50&enabled=true&format=json` | 200 | 4 | sí | id,description,enabled,createdBy,lastUpdatedBy,dateCreated,l… |  |
| Catalogos | `https://hub.handy.la/api/v2/cfdiUse?page=1&max=50&enabled=true&format=json` | 200 | 25 | sí | id,name,value,natural,moral |  |
| Catalogos | `https://hub.handy.la/api/v2/company?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Catalogos | `https://hub.handy.la/api/v2/company/config?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Catalogos | `https://hub.handy.la/api/v2/fiscalRegime?page=1&max=50&enabled=true&format=json` | 200 | 22 | sí | id,name,value,natural,moral |  |
| Catalogos | `https://hub.handy.la/api/v2/returnReason?page=1&max=50&enabled=true&format=json` | 200 | 7 | sí | id,description,returnType,enabled |  |
| Catalogos | `https://hub.handy.la/api/v2/satProduct?page=1&max=50&enabled=true&format=json` | 200 | 50 | sí | class,id,code,description,unitTypeId |  |
| Catalogos | `https://hub.handy.la/api/v2/satUnit?page=1&max=50&enabled=true&format=json` | 200 | 50 | sí | class,id,code,description,typeId |  |
| Catalogos | `https://hub.handy.la/api/v2/tax?page=1&max=50&enabled=true&format=json` | 200 | 9 | sí | id,name,amount,enabled |  |
| Catalogos | `https://hub.handy.la/api/v2/zone?page=1&max=50&enabled=true&format=json` | 200 | 11 | sí | id,description,enabled,color,dateCreated,lastUpdated,company… |  |
| Clientes | `https://hub.handy.la/api/v2/customer?page=1&max=50&enabled=true&format=json` | 200 | 50 | sí | id,code,description,companyName,zone,latitude,longitude,accu… |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CC/balanceMovements?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A53&end=10%2F12%2F2026%2011%3A51%3A53&filterWithDate=dateCreated&format=json` | 200 | 8 | sí | id,salesOrder,type,name,amount,total,initialTotal,creationSo… |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CC/customerProductPrice?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CC/formResponse?page=1&max=50&enabled=true&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CC/isDefaulter?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CC/paymentLog?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A50&end=10%2F12%2F2026%2011%3A51%3A50&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CC/scheduledVisit?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CC/visit?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A51&end=10%2F12%2F2026%2011%3A51%3A51&filterWithDate=dateCreated&format=json` | 200 | 4 | sí | id,result,start,end,latitude,longitude,accuracy,customer,cre… |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CL/balanceMovements?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A53&end=10%2F12%2F2026%2011%3A51%3A53&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CL/customerProductPrice?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CL/formResponse?page=1&max=50&enabled=true&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CL/isDefaulter?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CL/paymentLog?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A50&end=10%2F12%2F2026%2011%3A51%3A50&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CL/scheduledVisit?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/CL/visit?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A51&end=10%2F12%2F2026%2011%3A51%3A51&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/G3T/balanceMovements?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A52&end=10%2F12%2F2026%2011%3A51%3A52&filterWithDate=dateCreated&format=json` | 200 | 40 | sí | id,salesOrder,type,name,amount,total,initialTotal,creationSo… |  |
| Clientes | `https://hub.handy.la/api/v2/customer/G3T/customerProductPrice?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/G3T/formResponse?page=1&max=50&enabled=true&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/G3T/isDefaulter?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/G3T/paymentLog?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A50&end=10%2F12%2F2026%2011%3A51%3A50&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/G3T/scheduledVisit?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Clientes | `https://hub.handy.la/api/v2/customer/G3T/visit?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A50&end=10%2F12%2F2026%2011%3A51%3A50&filterWithDate=dateCreated&format=json` | 200 | 20 | sí | id,result,start,end,latitude,longitude,accuracy,customer,cre… |  |
| Formularios | `https://hub.handy.la/api/v2/formResponse?page=1&max=50&enabled=true&format=json` | 200 | 0 | no |  |  |
| Inventario | `https://hub.handy.la/api/v2/deliveryBalance?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Inventario | `https://hub.handy.la/api/v2/inventory?page=1&max=50&enabled=true&format=json` | 200 | 19 | sí | id,companyId,code,description,unit,quantity,existenciesOnRou… |  |
| Inventario | `https://hub.handy.la/api/v2/inventory/movement?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A46&end=10%2F12%2F2026%2011%3A51%3A46&filterWithDate=dateCreated&format=json` | 404 | 0 | no |  |  |
| Metas | `https://hub.handy.la/api/v2/salesGoal?page=1&max=50&enabled=true&format=json` | 200 | 4 | sí | id,goalAmount,periodicity,startDate,currentAmount,remainingA… |  |
| NotasCredito | `https://hub.handy.la/api/v2/creditNote?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A47&end=10%2F12%2F2026%2011%3A51%3A47&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Pagos | `https://hub.handy.la/api/v2/payment/delivery?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A45&end=10%2F12%2F2026%2011%3A51%3A45&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Pagos | `https://hub.handy.la/api/v2/payment/delivery/summary?page=1&max=50&enabled=true&format=json` | 200 | 1 | sí | total,quantity |  |
| Pagos | `https://hub.handy.la/api/v2/paymentLog?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A45&end=10%2F12%2F2026%2011%3A51%3A45&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Pedidos | `https://hub.handy.la/api/v2/customer/CC/salesOrder?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A49&end=10%2F12%2F2026%2011%3A51%3A49&filterWithDate=dateCreated&format=json` | 200 | 4 | sí | id,mobileDateCreated,customer,createdBy,items,exported,delet… |  |
| Pedidos | `https://hub.handy.la/api/v2/customer/CL/salesOrder?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A49&end=10%2F12%2F2026%2011%3A51%3A49&filterWithDate=dateCreated&format=json` | 200 | 0 | no |  |  |
| Pedidos | `https://hub.handy.la/api/v2/customer/G3T/salesOrder?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A49&end=10%2F12%2F2026%2011%3A51%3A49&filterWithDate=dateCreated&format=json` | 200 | 20 | sí | id,mobileDateCreated,customer,createdBy,items,exported,delet… |  |
| Pedidos | `https://hub.handy.la/api/v2/salesOrder?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A39&end=10%2F12%2F2026%2011%3A51%3A39&filterWithDate=dateCreated&format=json` | 200 | 50 | sí | id,mobileDateCreated,customer,createdBy,items,exported,delet… |  |
| Pedidos | `https://hub.handy.la/api/v2/salesOrder/summary?page=1&max=50&enabled=true&format=json` | 200 | 1 | sí | total,quantity |  |
| Pedidos | `https://hub.handy.la/api/v2/salesOrderType?page=1&max=50&enabled=true&format=json` | 200 | 0 | no |  |  |
| Pedidos | `priceList/{priceListCode}/salesOrder` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Pedidos | `salesOrder/{salesOrderId}/reconciliation` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Pedidos | `user/{userId}/salesOrder` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Precios | `https://hub.handy.la/api/v2/customerProductPrice?page=1&max=50&enabled=true&format=json` | 200 | 50 | sí | id,code,description,companyName,zone,latitude,longitude,accu… |  |
| Precios | `https://hub.handy.la/api/v2/priceList?page=1&max=50&enabled=true&format=json` | 200 | 1 | sí | id,code,name,enabled,items,createdBy,lastUpdatedBy,dateCreat… |  |
| Precios | `https://hub.handy.la/api/v2/product/AH1L/quantityDiscount?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Precios | `https://hub.handy.la/api/v2/product/AJ1L/quantityDiscount?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Precios | `https://hub.handy.la/api/v2/product/AL1L/quantityDiscount?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Precios | `https://hub.handy.la/api/v2/quantityDiscount?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Productos | `https://hub.handy.la/api/v2/family?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Productos | `https://hub.handy.la/api/v2/product?page=1&max=50&enabled=true&format=json` | 200 | 19 | sí | id,code,description,price,basePrice,quantity,family,enabled,… |  |
| Productos | `https://hub.handy.la/api/v2/product/AH1L/customerProductPrice?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Productos | `https://hub.handy.la/api/v2/product/AJ1L/customerProductPrice?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Productos | `https://hub.handy.la/api/v2/product/AL1L/customerProductPrice?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Productos | `https://hub.handy.la/api/v2/productCategory?page=1&max=50&enabled=true&format=json` | 200 | 1 | sí | id,description,enabled,createdBy,lastUpdatedBy,dateCreated,l… |  |
| Productos | `https://hub.handy.la/api/v2/productFamily?page=1&max=50&enabled=true&format=json` | 200 | 3 | sí | id,description,enabled,createdBy,dateCreated,lastUpdated,com… |  |
| Promociones | `https://hub.handy.la/api/v2/promotion?page=1&max=50&enabled=true&format=json` | 200 | 0 | no |  |  |
| Rutas | `https://hub.handy.la/api/v2/route?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A40&end=10%2F12%2F2026%2011%3A51%3A40&filterWithDate=dateCreated&format=json` | 200 | 50 | sí | id,user,status,inventoryAccepted,amount,initialAmount,expect… |  |
| Rutas | `user/{userId}/deliveries` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Rutas | `user/{userId}/route` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Rutas | `user/{userId}/route/current` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Rutas | `user/{userId}/route/salesOrders` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Usuarios | `https://hub.handy.la/api/v2/user?page=1&max=50&enabled=true&format=json` | 200 | 4 | sí | id,email,username,enabled,accountExpired,accountLocked,passw… |  |
| Usuarios | `user/{userId}/distanceTravelled` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Usuarios | `user/{userId}/formResponse` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Usuarios | `user/{userId}/locationHistory` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Usuarios | `user/{userId}/paymentLog` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Usuarios | `user/{userId}/scheduledVisit` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Usuarios | `user/{userId}/visit` | 0 | 0 | no |  | Sin id padre en el tenant para resolver este endpoint. |
| Visitas | `https://hub.handy.la/api/v2/scheduledVisit?page=1&max=50&enabled=true&format=json` | 404 | 0 | no |  |  |
| Visitas | `https://hub.handy.la/api/v2/visit?page=1&max=50&enabled=true&start=10%2F11%2F2026%2011%3A51%3A43&end=10%2F12%2F2026%2011%3A51%3A43&filterWithDate=dateCreated&format=json` | 200 | 50 | sí | id,result,start,end,latitude,longitude,accuracy,customer,cre… |  |
| Visitas | `https://hub.handy.la/api/v2/visitResult?page=1&max=50&enabled=true&format=json` | 200 | 8 | sí | id,code,description,enabled,effective,formGroupVersion,dateC… |  |
