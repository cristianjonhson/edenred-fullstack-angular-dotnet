# Support Tickets

Solución para el examen técnico Fullstack: API REST de tickets en .NET 8, cliente Angular 20, scripts SQL Server y caso de análisis. El enunciado original se conserva localmente como `docs/enunciado_prueba.md`; no se requiere publicarlo junto con la solución.

## Tecnologías

- Backend: .NET SDK 8.0, ASP.NET Core, EF Core 8 + SQL Server (principal) o SQLite (alternativa), Swagger, xUnit.
- Frontend: Angular 20 standalone, TypeScript, Reactive Forms, RxJS.
- SQL: SQL Server (persistencia principal de la API y scripts de evaluación en `/db`).

El enunciado general menciona .NET 6, pero su sección específica del backend solicita .NET 8; se eligió .NET 8 por ser la instrucción más específica. La API usa SQL Server por defecto y SQLite como alternativa explícita. Los scripts de `/db` usan SQL Server y son un entregable de evaluación independiente; la API no se conecta a `EdenredTest`.

## Requisitos y ejecución local

Backend con SQL Server local (por ejemplo, el servicio SQL Server de Compose publicado en `localhost:1433`):

```bash
cd backend
dotnet restore SupportTickets.sln
read -r -s MSSQL_SA_PASSWORD
export MSSQL_SA_PASSWORD
export ConnectionStrings__Tickets="Server=localhost,1433;Database=SupportTicketsApp;User Id=sa;Password=${MSSQL_SA_PASSWORD};Encrypt=True;TrustServerCertificate=True"
dotnet run --project src/SupportTickets.Api --urls http://localhost:5055
```

La contraseña se solicita de forma interactiva y no debe guardarse en el repositorio.

Swagger: `http://localhost:5055/swagger`. En ejecución local, `Data Source=tickets.db` es una ruta relativa al directorio de trabajo del proceso; con el comando mostrado desde `backend`, el archivo queda en `backend/tickets.db`. Frontend requiere Node `>=20.19.0`; la compilación fue verificada con `nvm use v24.19.0` sin cambiar el alias global:

```bash
cd frontend
npm install
npm start
```

Abrir `http://localhost:4200`. El servicio usa `http://localhost:5055/api/tickets`, configurado en `frontend/src/environments/environment.ts`.

Pruebas: `cd backend && dotnet test SupportTickets.sln`; frontend: `cd frontend && npm test` con ChromeHeadless disponible.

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
docker compose up -d --build
```

Compose inicia un SQL Server propio en la red Docker, crea `SupportTicketsApp` mediante migraciones EF y persiste sus datos en `supporttickets-sqlserver-data`. El puerto SQL Server se publica solo en `127.0.0.1` para pruebas locales; la API se conecta por la red interna de Compose. La API espera el healthcheck de SQL Server antes de iniciar. No depende de `edenred-sqlserver-test-02` y no utiliza `EdenredTest`.

Para la alternativa SQLite en Docker, usa el archivo separado y el volumen SQLite existente:

```bash
docker compose -f docker-compose.sqlite.yml up -d --build
```

No ejecutes ambos Compose simultáneamente porque publican los mismos puertos. El archivo `docker-compose.sqlite.yml` usa `Database__InitializeSchema=false` para no migrar automáticamente el volumen SQLite histórico. Ninguna opción elimina o recrea el volumen existente.

La cadena de conexión SQL Server usa `Encrypt=True;TrustServerCertificate=True` solo para desarrollo local con el certificado no confiable del contenedor. En producción debe usarse un certificado validado y `TrustServerCertificate=False`. Las variables de entorno pueden quedar visibles en metadatos del contenedor; para producción deben sustituirse por Docker Secrets o un gestor de secretos.

## Estructura

- `/backend`: solución por capas `Api`, `Application`, `Domain`, `Infrastructure` y tests.
- `/frontend`: `core` (HTTP/modelos/interceptor) y feature `tickets` con rutas lazy.
- `/db`: DDL, cuatro consultas, índices, medición, antipatrón y datos de prueba SQL Server.
- `/docs`: decisiones, notas frontend, trazabilidad, caso de análisis y guía de entrevista.

## API principal

`GET /api/tickets?status=Open&priority=High&q=portal&page=1&pageSize=8`, `GET /api/tickets/{id}`, `POST /api/tickets`, `PUT /api/tickets/{id}`, `PATCH /api/tickets/{id}/status`, `GET/POST /api/tickets/{id}/comments`.

Ejemplos concretos:

```bash
curl 'http://localhost:5055/api/tickets?page=1&pageSize=8'
curl -X POST 'http://localhost:5055/api/tickets' \
  -H 'Content-Type: application/json' -H 'X-User: operator@example.com' \
  -d '{"title":"No puedo acceder al portal","description":"El portal devuelve un error al iniciar sesión.","priority":"High"}'
curl -X PATCH 'http://localhost:5055/api/tickets/{id}/status' \
  -H 'Content-Type: application/json' -d '{"status":"InProgress"}'
curl -X POST 'http://localhost:5055/api/tickets/{id}/comments' \
  -H 'Content-Type: application/json' -H 'X-User: operator@example.com' \
  -d '{"text":"Se inició la investigación."}'
```

Los POST/PUT reciben DTOs, no entidades completas. `X-User` se usa como identidad simulada: el cliente puede modificar esa cabecera y el servidor no puede considerarla prueba de identidad. Por sí solo no autentica ni autoriza y no es una solución válida para producción. La autenticación/autorización real no está implementada en esta prueba: para producción se propone ASP.NET Core `JwtBearer` integrado con un IdP OIDC corporativo, validación de issuer/audience/scopes y políticas por roles. Esa integración requiere elegir el IdP, registrar la aplicación y proporcionar sus parámetros mediante configuración externa.

## Calidad y límites

El middleware implementa errores estructurados 400/404/409/500, valida inputs y registra excepciones sin exponer trazas. Se probaron 400, 404 y 409 por HTTP y existe una prueba automatizada del middleware 500 que comprueba el cuerpo seguro; la simulación temporal visual fue retirada. POST/PUT con propiedades extra verificaron la protección contra overposting. El frontend presenta estados de carga, vacío y error, y es responsive; `npm test` cubre comportamientos principales con mocks, pero aún no hay e2e. `npm audit` con Node 24 reportó vulnerabilidades transitivas de desarrollo; no se ejecutó `npm audit fix --force` porque propone saltos mayores de Angular CLI. La cobertura pendiente antes de producción incluye autenticación real, e2e y gestión productiva de secretos.

Para SQL Server, ejecutar con una herramienta compatible con `GO`, por ejemplo `sqlcmd -S <servidor> -d <base> -i db/01_schema.sql`, después `db/04_test_data.sql` y finalmente `db/02_queries.sql`. `EdenredTest` es la base de evaluación de scripts, separada de `SupportTicketsApp`, que usa la API. En el contenedor `edenred-sqlserver-test-02`, el esquema existente está `ONLINE` con `User`, `Ticket` y `Comment`, tres FK y los dos índices definidos. La carga de datos y la ejecución inicial de consultas están documentadas como evidencia histórica; en la verificación final solo se ejecutó `db/02_queries.sql`, sin repetir DDL ni insertar datos. Las cuatro consultas devolvieron 5 tickets paginados con conteos `2/0/0/3/1`, 3 usuarios en el top, 1 coincidencia de búsqueda y 1 ticket atrasado no cerrado.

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

Ver `docs/trazabilidad.md` para el estado de cada requisito y `docs/guia-entrevista.md` para explicar la solución sin atribuirle capacidades no implementadas.
