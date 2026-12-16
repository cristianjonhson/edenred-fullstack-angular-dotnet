# Support Tickets API

API REST .NET 8 para tickets de soporte. La solución separa `Api`, `Application`, `Domain` e `Infrastructure`; usa EF Core con SQL Server por defecto o SQLite mediante configuración, y crea datos de ejemplo de forma idempotente.

## Ejecutar

```bash
dotnet restore SupportTickets.sln
read -r -s JWT_SIGNING_KEY
export Auth__SigningKey="$JWT_SIGNING_KEY"
Database__Provider=SqlServer dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
dotnet test SupportTickets.sln
```

Swagger queda disponible en `http://localhost:5055/swagger`. La cadena SQL Server/SQLite, el proveedor y los orígenes CORS se configuran en `src/SupportTickets.Api/appsettings.json` o variables de configuración. Para una base SQLite histórica usa `Database__Provider=Sqlite` y `Database__InitializeSchema=false`. Se usa el puerto 5055 porque el 5000 puede estar ocupado por servicios del sistema.

## Endpoints

`GET /api/tickets?status=Open&priority=High&q=printer&page=1&pageSize=20`, `GET/POST/PUT /api/tickets/{id}` (POST en `/api/tickets`), `PATCH /api/tickets/{id}/status`, y `GET/POST /api/tickets/{id}/comments`.

Los endpoints requieren `Authorization: Bearer <JWT>`. En Development/Test puede obtenerse un token sintético con `POST /api/auth/development-token` y `{ "profile": "agent" }` o `{ "profile": "supervisor" }`; ese endpoint devuelve 404 fuera de Development/Test. La API toma `sub`, email, nombre y rol del token validado; `X-User` ya no asigna autores. Las transiciones de estado requieren rol `Supervisor` y deben ser `Open -> InProgress -> Resolved -> Closed`.

La colección opcional de Postman está en `docs/support-tickets.postman_collection.json`. Sus solicitudes de creación y modificación escriben datos: ejecútalas solo contra un entorno de pruebas.
