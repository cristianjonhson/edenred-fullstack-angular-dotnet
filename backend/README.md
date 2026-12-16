# Support Tickets API

API REST para gestionar tickets de soporte. Está implementada con ASP.NET Core sobre .NET 8 y organizada en capas para separar transporte HTTP, casos de uso, reglas de negocio y persistencia.

## Responsabilidades

- Exponer endpoints REST para tickets y comentarios.
- Validar JWT Bearer y aplicar políticas `Agent`/`Supervisor`.
- Crear o actualizar el usuario asociado al `Subject` autenticado.
- Persistir tickets, comentarios y usuarios con Entity Framework Core.
- Aplicar migraciones y seed idempotente solo cuando la configuración lo permite.
- Mantener autores históricos sin reasignación automática.
- Publicar documentación Swagger.

## Arquitectura

Vista C4: [`../docs/architecture-c4.png`](../docs/architecture-c4.png). El diagrama técnico detallado está en [`../docs/architecture-support-tickets.puml`](../docs/architecture-support-tickets.puml) y muestra el flujo de JWT, las capas de la API y la separación entre `SupportTicketsApp`, SQLite de pruebas y `EdenredTest`.

### Detalle C4 del backend

![Componentes C4 del backend](../docs/architecture-c4-backend.png)

Fuente editable: [`../docs/architecture-c4-backend.puml`](../docs/architecture-c4-backend.puml). El backend separa transporte HTTP, autenticación, casos de uso, dominio y persistencia mediante `ITicketRepository`; `SupportTicketsApp` es el proveedor SQL Server principal y SQLite se utiliza en pruebas aisladas.

## Tecnologías

- .NET 8 / ASP.NET Core Web API.
- C# con nullable reference types.
- Entity Framework Core 8.
- SQL Server como proveedor principal.
- SQLite como proveedor alternativo para pruebas aisladas.
- JWT Bearer y políticas de autorización.
- Swagger/OpenAPI con Swashbuckle.
- xUnit, `WebApplicationFactory` y SQLite en pruebas.

## Estructura

```text
src/
  SupportTickets.Api/
    Controllers, middleware, JWT, Swagger y Program.cs
  SupportTickets.Application/
    TicketService, contratos y casos de uso
  SupportTickets.Domain/
    Ticket, Comment, User, roles y reglas de estado
  SupportTickets.Infrastructure/
    DbContext, repositorios, configuración EF y migraciones
  SupportTickets.Tests/
    dominio, autorización, persistencia y migración histórica
SupportTickets.sln
```

## Requisitos

- .NET SDK 8.0.
- SQL Server accesible si se usa el proveedor predeterminado.
- Una clave para `Auth:SigningKey`.
- SQLite disponible mediante el paquete incluido si se ejecutan pruebas aisladas.

## Configuración

La configuración base está en `src/SupportTickets.Api/appsettings.json` y se reemplaza por variables de entorno o argumentos de configuración.

| Variable | Función |
| --- | --- |
| `Database__Provider` | `SqlServer` o `Sqlite` |
| `Database__InitializeSchema` | Ejecuta `MigrateAsync` al iniciar |
| `Database__InitializeData` | Ejecuta seed al iniciar |
| `ConnectionStrings__Tickets` | Base de datos de la API |
| `Auth__SigningKey` | Firma de tokens JWT |
| `Auth__DevelopmentIssuerEnabled` | Habilita el emisor sintético en Development/Test |
| `Cors__Origins__0` | Primer origen permitido |
| `Cors__Origins__1` | Segundo origen permitido |

Valores predeterminados importantes:

- Proveedor: `SqlServer`.
- Base: `SupportTicketsApp`.
- API local: `http://localhost:5055`.
- Swagger: `http://localhost:5055/swagger`.
- Emisor sintético: deshabilitado en la configuración normal.

## Ejecutar localmente

Desde este directorio:

```bash
dotnet restore SupportTickets.sln
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
export ConnectionStrings__Tickets="Server=localhost,1433;Database=SupportTicketsApp;User Id=sa;Password=${MSSQL_SA_PASSWORD};Encrypt=True;TrustServerCertificate=True"
read -r -s JWT_SIGNING_KEY
export Auth__SigningKey="$JWT_SIGNING_KEY"

dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

Para usar SQLite en una base nueva:

```bash
Database__Provider=Sqlite \
Database__InitializeSchema=true \
Database__InitializeData=true \
ConnectionStrings__Tickets='Data Source=tickets-local.db' \
dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

Para abrir una base SQLite histórica sin escribir en ella durante el arranque:

```bash
Database__Provider=Sqlite \
Database__InitializeSchema=false \
Database__InitializeData=false \
ConnectionStrings__Tickets='Data Source=tickets.db' \
dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

## Docker

Desde la raíz del repositorio, la configuración base levanta SQL Server, backend y frontend:

```bash
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
read -r -s JWT_SIGNING_KEY
export JWT_SIGNING_KEY
```

Para habilitar el login sintético local:

```bash
docker compose \
  -f docker-compose.yml \
  -f docker-compose.development.yml \
  up -d --build
```

El Compose de desarrollo establece `ASPNETCORE_ENVIRONMENT=Development`, activa el emisor sintético y permite controlar el arranque con `DATABASE_INITIALIZE_SCHEMA` y `DATABASE_INITIALIZE_DATA`.

Para una base existente:

```bash
DATABASE_INITIALIZE_SCHEMA=false \
DATABASE_INITIALIZE_DATA=false \
docker compose -f docker-compose.yml -f docker-compose.development.yml up -d --build
```

Estas variables evitan migraciones y seed automáticos. Revisa el historial de migraciones y el respaldo de la base antes de aplicar cambios de esquema de forma controlada.

## Autenticación y roles

Los endpoints de tickets requieren un JWT Bearer válido. En Development/Test se permite obtener tokens sintéticos:

```bash
curl -X POST http://localhost:5055/api/auth/development-token \
  -H 'Content-Type: application/json' \
  -d '{"profile":"agent"}'
```

El endpoint devuelve `404` fuera de Development/Test o cuando `Auth:DevelopmentIssuerEnabled` es falso. Los perfiles son sintéticos y no reemplazan un IdP real.

| Rol | Permisos |
| --- | --- |
| `Agent` | Listar, consultar, crear tickets y agregar comentarios |
| `Supervisor` | Permisos de Agent y cambio de estado |

`X-User` no es una fuente de identidad confiable y no asigna autores. La API toma `sub`, email, nombre y rol del JWT validado.

## Endpoints

| Método | Ruta | Política |
| --- | --- | --- |
| `POST` | `/api/auth/development-token` | Development/Test |
| `GET` | `/api/tickets` | Agent/Supervisor |
| `GET` | `/api/tickets/{id}` | Agent/Supervisor |
| `POST` | `/api/tickets` | Agent/Supervisor |
| `PUT` | `/api/tickets/{id}` | Supervisor |
| `PATCH` | `/api/tickets/{id}/status` | Supervisor |
| `GET` | `/api/tickets/{id}/comments` | Agent/Supervisor |
| `POST` | `/api/tickets/{id}/comments` | Agent/Supervisor |

Listado: `status`, `priority`, `q`, `page` y `pageSize`.

## Migraciones y autores históricos

La migración `LinkUsersToAuthoredContent` agrega `Users`, `CreatedByUserId` nullable e índices/FKs sin eliminar `CreatedBy`. El inicializador:

- Ejecuta migraciones solo con `Database:InitializeSchema=true`.
- Ejecuta seed solo con `Database:InitializeData=true`.
- No vincula automáticamente tickets o comentarios históricos por email, texto, mayúsculas, espacios o identificadores.
- Conserva el autor histórico y deja la FK nula hasta una conciliación explícita.
- Es idempotente para ejecuciones repetidas.

No ejecutes migraciones ni pruebas de escritura sobre `SupportTicketsApp` o `EdenredTest` sin una revisión específica. Las pruebas de migración usan SQLite y una base SQL Server aislada.

## Pruebas

```bash
dotnet build SupportTickets.sln
dotnet test SupportTickets.sln
```

La suite cubre dominio, autenticación, autorización `401/403`, persistencia de usuarios, migración conservadora e idempotencia.

## Postman y Swagger

- Swagger: `http://localhost:5055/swagger`.
- Colección: [`../docs/support-tickets.postman_collection.json`](../docs/support-tickets.postman_collection.json).

Swagger UI muestra **Authorize** para las operaciones protegidas. Para probarlas en Development/Test:

1. Ejecuta `POST /api/auth/development-token` con `{ "profile": "agent" }` o `{ "profile": "supervisor" }`.
2. Copia `accessToken` sin registrarlo ni compartirlo.
3. Pulsa **Authorize** y pega el JWT en el esquema Bearer.
4. Ejecuta `GET /api/tickets`.
5. Usa `supervisor` para `PUT /api/tickets/{id}` o `PATCH /api/tickets/{id}/status`.

El documento OpenAPI marca con Bearer solo las operaciones que tienen `[Authorize]`; el endpoint de token tiene `[AllowAnonymous]` y no exige Bearer. Las respuestas `401` y `403` se documentan sin anunciar un cuerpo JSON porque la API las devuelve sin contenido. El endpoint sintético está restringido por servidor a Development/Test.

La colección incluye tokens sintéticos, Bearer, listado, consulta, creación, actualización, cambio de estado y comentarios. Las solicitudes `POST`, `PUT` y `PATCH` escriben datos; ejecútalas solo contra un entorno de pruebas.

## Seguridad y producción

Para producción se debe integrar un IdP OIDC real, no habilitar `DevelopmentIssuerEnabled`, gestionar la clave JWT fuera del repositorio, usar certificados SQL Server validados y definir rotación/expiración de tokens. La conciliación de autores históricos debe realizarse mediante un mapeo explícito revisado.
