# Support Tickets API

API REST .NET 8 para tickets de soporte. La solución separa `Api`, `Application`, `Domain` e `Infrastructure`; usa EF Core con SQL Server por defecto o SQLite mediante configuración, y crea datos de ejemplo de forma idempotente.

## Arquitectura

![Arquitectura local de Support Tickets](../docs/architecture-support-tickets.png)

El código fuente del diagrama está en [`../docs/architecture-support-tickets.puml`](../docs/architecture-support-tickets.puml). Muestra el flujo de JWT, las capas de la API, la inicialización EF Core y la separación entre `SupportTicketsApp`, SQLite de pruebas y `EdenredTest`.

## Ejecutar

```bash
dotnet restore SupportTickets.sln
read -r -s JWT_SIGNING_KEY
export Auth__SigningKey="$JWT_SIGNING_KEY"
Database__Provider=SqlServer dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
dotnet test SupportTickets.sln
```

Swagger queda disponible en `http://localhost:5055/swagger`. La cadena SQL Server/SQLite, el proveedor y los orígenes CORS se configuran en `src/SupportTickets.Api/appsettings.json` o variables de configuración. Para una base SQLite histórica usa `Database__Provider=Sqlite` y `Database__InitializeSchema=false`. Se usa el puerto 5055 porque el 5000 puede estar ocupado por servicios del sistema.

## Demo aislada

Para probar JWT y permisos sin modificar bases existentes, ejecuta la API en Development con una base SQL Server temporal y un puerto separado:

```bash
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
read -r -s JWT_SIGNING_KEY
export Auth__SigningKey="$JWT_SIGNING_KEY"
export ASPNETCORE_ENVIRONMENT=Development
export Auth__DevelopmentIssuerEnabled=true
export ConnectionStrings__Tickets="Server=localhost,1433;Database=SupportTicketsDemo_YYYYMMDD;User Id=sa;Password=${MSSQL_SA_PASSWORD};Encrypt=True;TrustServerCertificate=True"
Database__Provider=SqlServer Database__InitializeSchema=true \
  dotnet run --project src/SupportTickets.Api --urls http://127.0.0.1:5065
```

La inicialización aplica las migraciones EF y el seed idempotente en esa base. El frontend puede apuntar a esta API con `npm start -- --configuration demo --host 127.0.0.1 --port 4301` desde `../frontend`. No habilites `Auth__DevelopmentIssuerEnabled` fuera de Development/Test.

Desde la raíz, `docker-compose.development.yml` habilita el mismo flujo en la aplicación Docker original. Una base nueva usa `DATABASE_INITIALIZE_SCHEMA=true` y `DATABASE_INITIALIZE_DATA=true` por defecto. Para una base existente, usa ambas variables en `false`: así no se ejecutan migraciones, seed ni vinculación de autores al arrancar. Revisa previamente el historial de migraciones y aplica cambios de esquema de forma controlada si fueran necesarios.

Para la variante Docker completamente aislada desde la raíz del repositorio, usa `docker-compose.auth-demo.yml`. Publica la API en `http://127.0.0.1:5066`, usa SQL Server en `127.0.0.1:1434`, habilita el emisor sintético solo en `Development` y migra exclusivamente `SupportTicketsAuthDemo_20261216`. El frontend correspondiente queda en `http://127.0.0.1:4302/login`.

## Endpoints

`GET /api/tickets?status=Open&priority=High&q=printer&page=1&pageSize=20`, `GET/POST/PUT /api/tickets/{id}` (POST en `/api/tickets`), `PATCH /api/tickets/{id}/status`, y `GET/POST /api/tickets/{id}/comments`.

Los endpoints requieren `Authorization: Bearer <JWT>`. En Development/Test puede obtenerse un token sintético con `POST /api/auth/development-token` y `{ "profile": "agent" }` o `{ "profile": "supervisor" }`; ese endpoint devuelve 404 fuera de Development/Test. La API toma `sub`, email, nombre y rol del token validado; `X-User` ya no asigna autores. Las transiciones de estado requieren rol `Supervisor` y deben ser `Open -> InProgress -> Resolved -> Closed`.

La colección opcional de Postman está en `docs/support-tickets.postman_collection.json`. Sus solicitudes de creación y modificación escriben datos: ejecútalas solo contra un entorno de pruebas.

La migración `LinkUsersToAuthoredContent` conserva `CreatedBy`, agrega FKs nullable hacia `Users` y enlaza autores históricos solo con una coincidencia única normalizada. Los autores desconocidos o ambiguos no se reasignan. La inicialización es idempotente y fue verificada en SQL Server y SQLite aislados.
