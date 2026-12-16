# Support Tickets

Solución para el examen técnico Fullstack: API REST de tickets en .NET 8, cliente Angular 20, scripts SQL Server y caso de análisis. El enunciado original se conserva localmente como `docs/enunciado_prueba.md`; no se requiere publicarlo junto con la solución.

## Tecnologías

- Backend: .NET SDK 8.0, ASP.NET Core, EF Core 8 + SQL Server (principal) o SQLite (alternativa), Swagger, xUnit.
- Frontend: Angular 20 standalone, TypeScript, Reactive Forms, RxJS.
- SQL: SQL Server (persistencia principal de la API y scripts de evaluación en `/db`).

El enunciado general menciona .NET 6, pero su sección específica del backend solicita .NET 8; se eligió .NET 8 por ser la instrucción más específica. La API usa SQL Server por defecto y SQLite como alternativa explícita. Los scripts de `/db` usan SQL Server y son un entregable de evaluación independiente; la API no se conecta a `EdenredTest`.

## Arquitectura

![Arquitectura local de Support Tickets](docs/architecture-support-tickets.png)

El código PlantUML editable está en [`docs/architecture-support-tickets.puml`](docs/architecture-support-tickets.puml). El diagrama separa el navegador, el frontend Angular servido por Nginx, la API ASP.NET Core, la autenticación JWT, la persistencia EF Core y los almacenes de prueba. `EdenredTest` permanece fuera del flujo de conexión de la API.

## Requisitos y ejecución local

Backend con SQL Server local (por ejemplo, el servicio SQL Server de Compose publicado en `localhost:1433`):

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

La contraseña se solicita de forma interactiva y no debe guardarse en el repositorio.

Swagger: `http://localhost:5055/swagger`. En ejecución local, `Data Source=tickets.db` es una ruta relativa al directorio de trabajo del proceso; con el comando mostrado desde `backend`, el archivo queda en `backend/tickets.db`. La API valida JWT Bearer; para producción se debe conectar la validación a un IdP OIDC corporativo. Frontend requiere Node `>=20.19.0`; la compilación fue verificada con `nvm use v24.19.0` sin cambiar el alias global:

```bash
cd frontend
npm install
npm start
```

Abrir `http://localhost:4200`. El servicio usa `http://localhost:5055/api/tickets`, configurado en `frontend/src/environments/environment.ts`.

Pruebas: `cd backend && dotnet test SupportTickets.sln`; frontend: `cd frontend && npm test` con ChromeHeadless disponible.

### Demo aislada de autenticación

Para probar los perfiles `Agent` y `Supervisor` sin tocar `SupportTicketsApp`, `EdenredTest` ni los contenedores existentes, usa otra base SQL Server y puertos separados. Sustituye `SupportTicketsDemo_YYYYMMDD` por el nombre de la base temporal que quieras utilizar:

```bash
cd backend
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

En otra terminal, inicia el frontend con su configuración demo, que reemplaza únicamente la URL de la API por `http://127.0.0.1:5065`:

```bash
cd frontend
npm start -- --configuration demo --host 127.0.0.1 --port 4301
```

Abre `http://127.0.0.1:4301/login` y selecciona `Agent` o `Supervisor`. Esta configuración emite tokens sintéticos solo para desarrollo; no debe habilitarse en producción. Detén únicamente los dos procesos de la demo cuando termines.

## SQLite local

Para conservar y utilizar el archivo SQLite existente sin migrarlo automáticamente:

```bash
cd backend
Database__Provider=Sqlite \
Database__InitializeSchema=false \
ConnectionStrings__Tickets='Data Source=tickets.db' \
dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

`Database__InitializeSchema=false` es intencional para la base SQLite histórica creada con `EnsureCreated`. Ejecutando exactamente el comando anterior, el content root de ASP.NET Core es `backend/src/SupportTickets.Api`, por lo que `Data Source=tickets.db` abre `backend/src/SupportTickets.Api/tickets.db`. Para un archivo SQLite nuevo, usa `Database__InitializeSchema=true`; las migraciones EF crean el esquema y el seed idempotente agrega el ticket de demostración. La migración inicial se probó con ambos proveedores; cada migración futura debe verificarse por separado en SQL Server y SQLite. Los datos SQLite y SQL Server son independientes.

## Docker con SQL Server

Requiere Docker y una contraseña temporal de desarrollo para SQL Server:

```bash
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
read -r -s JWT_SIGNING_KEY
export JWT_SIGNING_KEY
docker compose up -d --build
```

Compose inicia un SQL Server propio en la red Docker, crea `SupportTicketsApp` mediante migraciones EF y persiste sus datos en `supporttickets-sqlserver-data`. El puerto SQL Server se publica solo en `127.0.0.1` para pruebas locales; la API se conecta por la red interna de Compose. La API espera el healthcheck de SQL Server antes de iniciar. No depende de `edenred-sqlserver-test-02` y no utiliza `EdenredTest`.

### Docker local con perfiles sintéticos

Para habilitar explícitamente el login local en la aplicación original (`localhost:8080` y `localhost:5055`), incluye el Compose de desarrollo. No se habilita con `docker compose up` por defecto:

```bash
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
export JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-$(openssl rand -base64 48)}"
docker compose -f docker-compose.yml -f docker-compose.development.yml up -d --build
```

En una base nueva, los valores predeterminados aplican las migraciones y ejecutan el seed idempotente en `SupportTicketsApp`. El backend queda en `Development`, habilita `POST /api/auth/development-token` y carga los perfiles sintéticos `agent` y `supervisor` desde `appsettings.Development.json`. Abre `http://localhost:8080/login` y selecciona `Agente` o `Supervisor`.

Para una base existente, primero revisa las migraciones y los conteos sin iniciar el backend con inicialización automática. Después arranca con ambas operaciones deshabilitadas:

```bash
# Ejecutar desde un SQL Server ya levantado; no modifica datos.
SQLSERVER_CONTAINER=$(docker compose -f docker-compose.yml ps -q sqlserver)
docker exec -e SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" "$SQLSERVER_CONTAINER" \
  /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -d SupportTicketsApp \
  -Q "SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId; SELECT COUNT_BIG(*) AS Tickets FROM dbo.Tickets; SELECT COUNT_BIG(*) AS Comments FROM dbo.Comments; SELECT COUNT_BIG(*) AS Users FROM dbo.Users;" -W

DATABASE_INITIALIZE_SCHEMA=false \
DATABASE_INITIALIZE_DATA=false \
docker compose -f docker-compose.yml -f docker-compose.development.yml up -d --build
```

`Database__InitializeSchema=false` evita `MigrateAsync`, y `Database__InitializeData=false` evita el seed y la vinculación automática de autores históricos. La segunda bandera es necesaria porque la vinculación de autores no es una operación de solo lectura. Si faltan migraciones, detén el backend, realiza una revisión/backup y aplica la migración en una ventana controlada; no se ejecuta automáticamente en este escenario.

El emisor sintético solo se activa al incluir `docker-compose.development.yml`; la configuración normal mantiene el emisor deshabilitado. Los tokens son efímeros de desarrollo, el frontend los guarda solo en memoria y no deben sustituir un IdP OIDC ni una clave gestionada en producción.

Para detener la aplicación local sin eliminar la base ni el volumen, mantén las variables exportadas y ejecuta:

```bash
docker compose -f docker-compose.yml -f docker-compose.development.yml down
```

No uses `--volumes` salvo que quieras eliminar expresamente el volumen local de `SupportTicketsApp`.

Para la alternativa SQLite en Docker, usa el archivo separado y el volumen SQLite existente:

```bash
docker compose -f docker-compose.sqlite.yml up -d --build
```

No ejecutes ambos Compose simultáneamente porque publican los mismos puertos. El archivo `docker-compose.sqlite.yml` usa `Database__InitializeSchema=false` para no migrar automáticamente el volumen SQLite histórico. Ninguna opción elimina o recrea el volumen existente.

### Demo Docker aislada de autenticación

La demo Docker usa un proyecto Compose, red, volumen, SQL Server y base separados de la configuración habitual. No apunta a `SupportTicketsApp` ni `EdenredTest`:

```bash
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
export JWT_SIGNING_KEY="${JWT_SIGNING_KEY:-$(openssl rand -base64 48)}"
docker compose -f docker-compose.auth-demo.yml up -d --build
```

La contraseña debe definirse de forma segura en la terminal y no debe copiarse literalmente desde este ejemplo. La demo aplica las migraciones únicamente a `SupportTicketsAuthDemo_20261216` y publica:

- Frontend: `http://127.0.0.1:4302/login`
- API/Swagger: `http://127.0.0.1:5066/swagger`
- SQL Server de demo: `127.0.0.1:1434`

El frontend Docker compila `frontend/src/environments/environment.docker-demo.ts`, por lo que el navegador llama a `127.0.0.1:5066`; no usa el nombre interno `backend`. En la pantalla de acceso selecciona `Agente` o `Supervisor`. Para detener solo esta demo, conserva el volumen ejecutando `MSSQL_SA_PASSWORD=unused JWT_SIGNING_KEY=unused docker compose -f docker-compose.auth-demo.yml down`; no añadas `--volumes` si quieres conservar sus datos.

La cadena de conexión SQL Server usa `Encrypt=True;TrustServerCertificate=True` solo para desarrollo local con el certificado no confiable del contenedor. En producción debe usarse un certificado validado y `TrustServerCertificate=False`. Las variables de entorno pueden quedar visibles en metadatos del contenedor; para producción deben sustituirse por Docker Secrets o un gestor de secretos.

## Estructura

- `/backend`: solución por capas `Api`, `Application`, `Domain`, `Infrastructure` y tests.
- `/frontend`: `core` (HTTP/modelos/interceptor) y feature `tickets` con rutas lazy.
- `/db`: DDL, cuatro consultas, índices, medición, antipatrón y datos de prueba SQL Server.
- `/docs`: decisiones, notas frontend, trazabilidad, caso de análisis y guía de entrevista.

## API principal

`POST /api/auth/development-token` solo en Development/Test, `GET /api/tickets?status=Open&priority=High&q=portal&page=1&pageSize=8`, `GET /api/tickets/{id}`, `POST /api/tickets`, `PUT /api/tickets/{id}`, `PATCH /api/tickets/{id}/status`, `GET/POST /api/tickets/{id}/comments`.

Ejemplos concretos:

```bash
curl -X POST 'http://localhost:5055/api/auth/development-token' \
  -H 'Content-Type: application/json' -d '{"profile":"agent"}'
curl 'http://localhost:5055/api/tickets?page=1&pageSize=8' \
  -H "Authorization: Bearer ${ACCESS_TOKEN}"
curl -X POST 'http://localhost:5055/api/tickets' \
  -H 'Content-Type: application/json' -H "Authorization: Bearer ${ACCESS_TOKEN}" \
  -d '{"title":"No puedo acceder al portal","description":"El portal devuelve un error al iniciar sesión.","priority":"High"}'
curl -X PATCH 'http://localhost:5055/api/tickets/{id}/status' \
  -H 'Content-Type: application/json' -H "Authorization: Bearer ${SUPERVISOR_TOKEN}" \
  -d '{"status":"InProgress"}'
curl -X POST 'http://localhost:5055/api/tickets/{id}/comments' \
  -H 'Content-Type: application/json' -H "Authorization: Bearer ${ACCESS_TOKEN}" \
  -d '{"text":"Se inició la investigación."}'
```

Los POST/PUT reciben DTOs, no entidades completas. Todos los endpoints de tickets requieren un JWT validado. El emisor local de perfiles sintéticos solo existe en Development/Test y no es autenticación de producción; en producción se debe configurar un IdP OIDC con issuer, audience, firma y claims externos. `X-User` dejó de ser una fuente de identidad y se ignora.

## Calidad y límites

El middleware implementa errores estructurados 400/401/403/404/409/500, valida inputs y registra excepciones sin exponer trazas. El frontend presenta login local de desarrollo, logout, guard, manejo de 401/403, estados de carga/vacío/error y responsive. `npm test` cubre comportamientos principales y `npm run e2e` cubre Chromium con una API SQLite aislada. `npm audit` reporta vulnerabilidades transitivas de desarrollo; no se ejecutó `npm audit fix --force`. Antes de producción faltan la integración con el IdP corporativo, rotación/gestión productiva de secretos y una política formal de expiración/renovación.

Para SQL Server, ejecutar con una herramienta compatible con `GO`, por ejemplo `sqlcmd -S <servidor> -d <base> -i db/01_schema.sql`, después `db/04_test_data.sql` y finalmente `db/02_queries.sql`. `EdenredTest` es la base de evaluación de scripts, separada de `SupportTicketsApp`, que usa la API. La migración `LinkUsersToAuthoredContent` es de EF y agrega `Users`/FK nullable conservando temporalmente `CreatedBy`; la inicialización enlaza autores históricos solo cuando existe una coincidencia única normalizada por `sub`, y deja sin FK los autores desconocidos, vacíos o ambiguos. La operación es idempotente y solo ocurre con `Database:InitializeData=true`. En esta revisión, `SupportTicketsApp` ya tenía ambas migraciones aplicadas; no se ejecutaron nuevas migraciones sobre bases existentes. `/db` sigue siendo el esquema SQL evaluable independiente.

## Prueba manual en Firefox

Con los servicios activos, abrir `http://localhost:8080` en Firefox. Para probar el flujo:

1. Confirmar que el listado muestra el ticket seed y que aparece el estado de carga antes de renderizar los datos.
2. Usar `Buscar`, seleccionar `Estado` y `Prioridad`, pulsar `Filtrar` y confirmar que la lista cambia. Crear más de ocho tickets para comprobar `Anterior` y `Siguiente`.
3. Completar `Nuevo ticket` con un título menor de 5 caracteres o descripción menor de 10; confirmar los mensajes de validación y que no se envía la solicitud.
4. Crear un ticket válido y confirmar el mensaje de éxito y su aparición en el listado.
5. Abrir el ticket desde el listado; verificar título, descripción, prioridad y comentarios.
6. Escribir un comentario válido y confirmar que aparece con usuario y fecha. Probar un comentario vacío o de un carácter para verificar validación.
7. Cambiar el estado de `Open` a `InProgress`, volver al listado y abrir el detalle para confirmar persistencia. Probar una transición no permitida, si se fuerza desde otra herramienta, para observar el mensaje de conflicto.
8. Detener temporalmente la API o usar una URL inválida solo en un entorno de prueba para comprobar el mensaje de error de comunicación; restaurar después `http://localhost:5055`.

Después de configurar SQL Server como proveedor principal, la prueba manual en Firefox observó visualmente lo siguiente: el listado mostró el ticket `prueba desde firefox sql server`; se consultó su detalle en escritorio y móvil; el detalle mostró un comentario y el estado `InProgress`; en móvil, el filtro de prioridad `High` mostró ese ticket; y el formulario vacío mostró mensajes de validación para título y descripción. Esta evidencia visual no demuestra por sí sola la creación, actualización, publicación del comentario, cambio de estado ni persistencia; esas comprobaciones corresponden a las pruebas HTTP y de persistencia documentadas por separado. La ejecución automatizada en Firefox no está configurada.

Ver `docs/authentication.md`, `docs/trazabilidad.md` y `docs/guia-entrevista.md` para configuración, pruebas y límites. Las capturas reproducibles están en `docs/ui-screenshots/`.
