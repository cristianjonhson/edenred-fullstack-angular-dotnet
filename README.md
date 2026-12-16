# Support Tickets

Aplicación full stack para la gestión de tickets de soporte. El proyecto contiene una API REST en .NET 8, un cliente Angular 20, persistencia con SQL Server y una alternativa SQLite para pruebas aisladas. Incluye autenticación JWT, autorización por roles, comentarios, transición de estados, pruebas automatizadas y scripts SQL independientes para evaluación.

## Funcionalidades

- Listado paginado y filtrado de tickets por estado, prioridad y texto.
- Creación y edición de tickets con validación de entrada.
- Comentarios asociados a tickets.
- Transiciones de estado controladas por dominio.
- Autenticación JWT Bearer.
- Roles `Agent` y `Supervisor`.
- El rol `Supervisor` puede cambiar estados; `Agent` puede consultar, crear y comentar.
- Usuarios persistidos por `Subject` estable del JWT.
- Conservación de `CreatedBy` histórico sin vinculación automática por email.
- Interfaz responsive con estados de carga, vacío, error, login y acceso denegado.

## Tecnologías

| Área | Tecnologías |
| --- | --- |
| Backend | .NET 8, ASP.NET Core Web API, C# |
| Arquitectura | API, Application, Domain, Infrastructure |
| Persistencia | Entity Framework Core 8, SQL Server, SQLite |
| Autenticación | JWT Bearer, políticas por rol |
| API | Swagger/OpenAPI, ProblemDetails |
| Frontend | Angular 20 standalone, TypeScript, RxJS, Reactive Forms |
| Pruebas | xUnit, Jasmine/Karma, Playwright/Chromium |
| Infraestructura | Docker, Docker Compose, Nginx |

El proyecto usa .NET 8 porque es la versión indicada específicamente para el backend. Angular requiere Node `>=20.19.0`.

## Arquitectura

### Vista C4

![Diagrama C4 de Support Tickets](docs/architecture-c4.png)

Fuente: [`docs/architecture-c4.puml`](docs/architecture-c4.puml).

Los detalles por etapa están documentados en los README específicos:

- [`backend/README.md`](backend/README.md): componentes internos de la API y persistencia.
- [`frontend/README.md`](frontend/README.md): componentes Angular, rutas, sesión e interceptores.
- [`docs/architecture-support-tickets.puml`](docs/architecture-support-tickets.puml): vista técnica completa.

En la ejecución Docker, Nginx sirve el SPA Angular en `localhost:8080`, la API escucha en `localhost:5055` y la API se conecta internamente al SQL Server de Compose. La base principal es `SupportTicketsApp`; `EdenredTest` y los scripts de `/db` permanecen fuera del flujo de conexión de la API.

## Requisitos

Para ejecución local:

- .NET SDK 8.0.
- Node.js `>=20.19.0` y npm.
- Chrome/Chromium para `npm test` y Playwright para `npm run e2e`.
- SQL Server local si se usa el proveedor SQL Server sin Docker.

Para ejecución con Docker:

- Docker Engine o Docker Desktop.
- Docker Compose v2.
- Una contraseña local para el usuario `sa`.
- Una clave de firma JWT de desarrollo.

No guardes contraseñas, claves JWT, tokens ni cadenas de conexión completas en el repositorio.

## Inicio rápido con Docker

Esta es la configuración recomendada para probar la aplicación completa con SQL Server y perfiles sintéticos de desarrollo:

```bash
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
export JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-$(openssl rand -base64 48)}"

docker compose \
  -f docker-compose.yml \
  -f docker-compose.development.yml \
  up -d --build
```

Servicios disponibles:

| Servicio | URL |
| --- | --- |
| Frontend Angular/Nginx | `http://localhost:8080` |
| API | `http://localhost:5055` |
| Swagger | `http://localhost:5055/swagger` |
| SQL Server publicado localmente | `127.0.0.1:1433` |
| Base de datos | `SupportTicketsApp` |

Abre `http://localhost:8080/login` y selecciona `Agente` o `Supervisor`. El segundo Compose activa `Development`, el endpoint de token sintético y `Database__InitializeData`.

Para detener los servicios sin eliminar datos:

```bash
docker compose \
  -f docker-compose.yml \
  -f docker-compose.development.yml \
  down
```

No uses `--volumes` salvo que quieras eliminar expresamente `supporttickets-sqlserver-data`.

La configuración normal (`docker compose up`) mantiene deshabilitado el emisor sintético. El login local requiere incluir explícitamente `docker-compose.development.yml`.

## Ejecución local sin Docker

### API con SQL Server

Inicia SQL Server y crea o selecciona `SupportTicketsApp`. Desde `backend`:

```bash
cd backend
dotnet restore SupportTickets.sln

read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
export ConnectionStrings__Tickets="Server=localhost,1433;Database=SupportTicketsApp;User Id=sa;Password=${MSSQL_SA_PASSWORD};Encrypt=True;TrustServerCertificate=True"
read -r -s JWT_SIGNING_KEY
export Auth__SigningKey="$JWT_SIGNING_KEY"

dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

### Frontend

En otra terminal:

```bash
cd frontend
npm ci
npm start
```

Abre `http://localhost:4200`. El entorno local apunta por defecto a `http://localhost:5055` y se puede cambiar con `globalThis.__SUPPORT_TICKETS_API_URL__` antes de cargar la aplicación.

### SQLite

SQLite sirve para pruebas y ejecuciones aisladas. Para una base nueva:

```bash
cd backend
Database__Provider=Sqlite \
Database__InitializeSchema=true \
Database__InitializeData=true \
ConnectionStrings__Tickets='Data Source=tickets-e2e.db' \
dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

Para abrir una base SQLite histórica existente sin migraciones ni seed automáticos:

```bash
cd backend
Database__Provider=Sqlite \
Database__InitializeSchema=false \
Database__InitializeData=false \
ConnectionStrings__Tickets='Data Source=tickets.db' \
dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

`Database__InitializeSchema=false` evita `MigrateAsync`; `Database__InitializeData=false` evita seed y cualquier escritura de inicialización. Los datos SQLite son independientes de `SupportTicketsApp`.

## Configuración

La configuración base está en `backend/src/SupportTickets.Api/appsettings.json`. Los valores se pueden reemplazar con variables de entorno usando `__` como separador.

| Variable | Descripción | Valor habitual |
| --- | --- | --- |
| `Database__Provider` | Proveedor EF Core | `SqlServer` o `Sqlite` |
| `Database__InitializeSchema` | Ejecuta migraciones EF | `true` en bases nuevas |
| `Database__InitializeData` | Ejecuta seed | `true` en bases nuevas |
| `ConnectionStrings__Tickets` | Conexión de la API | `SupportTicketsApp` |
| `Auth__SigningKey` | Clave JWT | Obligatoria para ejecutar la API |
| `Auth__DevelopmentIssuerEnabled` | Habilita tokens sintéticos | Solo `true` en Development/Test |
| `Cors__Origins__0` | Origen frontend permitido | `http://localhost:4200` |
| `Cors__Origins__1` | Segundo origen permitido | `http://localhost:8080` |

En una base existente, revisa primero el historial de migraciones y los conteos. No habilites migraciones o seed automáticos sin una revisión y respaldo adecuados.

## Autenticación y autorización

Todos los endpoints de tickets requieren `Authorization: Bearer <JWT>`. En Development/Test se puede obtener un token sintético:

```bash
curl -X POST 'http://localhost:5055/api/auth/development-token' \
  -H 'Content-Type: application/json' \
  -d '{"profile":"agent"}'
```

Perfiles disponibles:

- `agent`: puede listar, consultar, crear tickets y agregar comentarios.
- `supervisor`: además puede cambiar estados y ejecutar operaciones protegidas por la política Supervisor.

El endpoint de token sintético devuelve `404` fuera de Development/Test o cuando la bandera está deshabilitada. No autentica personas reales y debe reemplazarse por un IdP OIDC en producción.

Los autores históricos conservan el texto original en `CreatedBy`. `CreatedByUserId` no se completa por coincidencia de texto, email, espacios, mayúsculas o identificadores; cualquier conciliación futura debe ser explícita, revisada e idempotente.

## API principal

| Método | Ruta | Acceso |
| --- | --- | --- |
| `POST` | `/api/auth/development-token` | Development/Test solamente |
| `GET` | `/api/tickets` | Agent/Supervisor |
| `GET` | `/api/tickets/{id}` | Agent/Supervisor |
| `POST` | `/api/tickets` | Agent/Supervisor |
| `PUT` | `/api/tickets/{id}` | Supervisor |
| `PATCH` | `/api/tickets/{id}/status` | Supervisor |
| `GET` | `/api/tickets/{id}/comments` | Agent/Supervisor |
| `POST` | `/api/tickets/{id}/comments` | Agent/Supervisor |

Parámetros de listado: `status`, `priority`, `q`, `page` y `pageSize`.

## Swagger UI y JWT

Con la API en ejecución, abre `http://localhost:5055/swagger`. Swagger UI muestra el botón **Authorize** porque el documento OpenAPI declara el esquema HTTP Bearer para las operaciones protegidas.

1. Ejecuta el endpoint `POST /api/auth/development-token` con `{ "profile": "agent" }` o `{ "profile": "supervisor" }`.
2. Copia el valor `accessToken` sin compartirlo ni guardarlo en el repositorio.
3. Pulsa **Authorize** y pega únicamente el JWT en el campo Bearer.
4. Ejecuta `GET /api/tickets` u otra operación protegida.
5. Usa el perfil `supervisor` para `PUT /api/tickets/{id}` y `PATCH /api/tickets/{id}/status`.

El endpoint de token permanece sin requisito Bearer y solo está disponible en Development/Test. Las respuestas `401` indican ausencia o invalidez del token; `403` indica que el rol autenticado no tiene permiso. Los perfiles son sintéticos y no representan autenticación real.

## Estructura del repositorio

```text
backend/
  src/
    SupportTickets.Api/            API, JWT, Swagger y configuración
    SupportTickets.Application/    casos de uso, servicios y DTOs
    SupportTickets.Domain/         entidades y reglas de negocio
    SupportTickets.Infrastructure/ EF Core, repositorios y migraciones
  tests/SupportTickets.Tests/      pruebas unitarias e integración
frontend/
  src/app/core/                    autenticación, guards e interceptores
  src/app/features/auth/           login y acceso denegado
  src/app/features/tickets/        listado y detalle de tickets
  e2e/                             pruebas Playwright
db/                                scripts SQL Server independientes
docs/                              arquitectura, decisiones y trazabilidad
```

## Pruebas y calidad

```bash
dotnet build backend/SupportTickets.sln
dotnet test backend/SupportTickets.sln

cd frontend
npm ci
npm run build
npm test
npm run e2e
```

Las pruebas E2E levantan una API temporal con SQLite y no usan `SupportTicketsApp` ni `EdenredTest`. Las pruebas que escriben datos deben ejecutarse únicamente en entornos aislados.

## Scripts SQL

`/db` es un entregable independiente para SQL Server:

1. `01_schema.sql`: crea el esquema evaluable.
2. `04_test_data.sql`: carga datos de prueba.
3. `02_queries.sql`: ejecuta consultas solicitadas.
4. `03_performance.md`: documenta índices, medición y antipatrón.

Estos scripts no son migraciones EF y no deben ejecutarse sobre `SupportTicketsApp` sin una revisión explícita.

## Documentación adicional

- [`docs/caso-analisis.md`](docs/caso-analisis.md): propuesta técnica para el escenario logístico del examen, con requisitos, supuestos, ADRs y plan de trabajo.
- [`backend/README.md`](backend/README.md): API, configuración y persistencia.
- [`frontend/README.md`](frontend/README.md): Angular, comandos y E2E.
- [`docs/architecture-frontend.puml`](docs/architecture-frontend.puml): diagrama específico del frontend.
- [`docs/authentication.md`](docs/authentication.md): JWT, roles y limitaciones.
- [`docs/support-tickets.postman_collection.json`](docs/support-tickets.postman_collection.json): solicitudes Postman.
- [`docs/trazabilidad.md`](docs/trazabilidad.md): evidencia y pendientes.
- [`docs/architecture-support-tickets.puml`](docs/architecture-support-tickets.puml): fuente PlantUML.
- [`docs/architecture-c4.puml`](docs/architecture-c4.puml): diagrama C4 de contenedores del runtime local.
- [`docs/architecture-backend.puml`](docs/architecture-backend.puml): diagrama interno del backend.
- [`docs/architecture-frontend.puml`](docs/architecture-frontend.puml): diagrama específico del frontend Angular.

## Producción

Antes de producción se requiere integrar un IdP OIDC real, gestionar secretos con Docker Secrets o un gestor externo, usar certificados SQL Server validados, definir rotación y renovación de tokens, revisar la conciliación de autores históricos y configurar observabilidad y backups.
