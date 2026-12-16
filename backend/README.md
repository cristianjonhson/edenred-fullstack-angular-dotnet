# Support Tickets API

API REST .NET 8 para tickets de soporte. La solución separa `Api`, `Application`, `Domain` e `Infrastructure`; usa EF Core SQLite y crea datos de ejemplo al iniciar.

## Ejecutar

```bash
dotnet restore SupportTickets.sln
dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
dotnet test SupportTickets.sln
```

Swagger queda disponible en `http://localhost:5055/swagger`. La cadena SQLite y orígenes CORS se configuran en `src/SupportTickets.Api/appsettings.json` o variables de configuración. Se usa el puerto 5055 porque el 5000 puede estar ocupado por servicios del sistema.

## Endpoints

`GET /api/tickets?status=Open&priority=High&q=printer&page=1&pageSize=20`, `GET/POST/PUT /api/tickets/{id}` (POST en `/api/tickets`), `PATCH /api/tickets/{id}/status`, y `GET/POST /api/tickets/{id}/comments`.

Enviar `X-User: user@example.com` para identificar al creador; si falta se usa `anonymous@local`. Las transiciones deben ser `Open -> InProgress -> Resolved -> Closed`.
