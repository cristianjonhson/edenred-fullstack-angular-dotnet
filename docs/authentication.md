# Autenticación y usuarios

## Diseño

- La API usa `JwtBearer` y valida issuer, audience, firma HMAC externa, expiración y roles.
- El emisor `POST /api/auth/development-token` solo está disponible en `Development`/`Test` cuando `Auth:DevelopmentIssuerEnabled=true`; emite perfiles sintéticos allowlisted, no contraseñas ni usuarios reales.
- En producción este emisor debe permanecer deshabilitado y la validación debe configurarse contra el IdP OIDC corporativo, con issuer/audience, JWKS y claims administrados externamente.
- La interfaz Angular mantiene el access token únicamente en memoria, agrega `Authorization: Bearer`, protege rutas y trata 401/403. Esto reduce persistencia ante robo de almacenamiento, pero un XSS activo aún puede leer el token durante la sesión. El backend es la autoridad efectiva.

## Permisos

| Operación                        | Agent | Supervisor |
| -------------------------------- | ----- | ---------- |
| Listar/ver tickets y comentarios | Sí    | Sí         |
| Crear tickets y comentarios      | Sí    | Sí         |
| Editar campos principales        | No    | Sí         |
| Cambiar estado                   | No    | Sí         |

La cabecera `X-User` dejó de ser una identidad confiable y no participa en la asignación de autores.

## Configuración local

No se guardan claves en el repositorio. Suministra una clave de desarrollo por variable de entorno:

```bash
read -r -s JWT_SIGNING_KEY
export Auth__SigningKey="$JWT_SIGNING_KEY"
export ASPNETCORE_ENVIRONMENT=Development
```

Con los perfiles de `appsettings.Development.json`, solicita tokens sintéticos y usa el valor `accessToken` como `ACCESS_TOKEN`. En Compose también se exige `JWT_SIGNING_KEY`; Compose mantiene deshabilitado el emisor local.

## Modelo y migración

La API agregó `User` con `Id`, `Subject`, `Email`, `DisplayName` y `Role`. `Ticket.CreatedByUserId` y `Comment.CreatedByUserId` son FKs hacia `User`; `Subject` es el identificador estable procedente del JWT. `CreatedBy` se conserva temporalmente como texto de compatibilidad de lectura/persistencia y no es la fuente de autorización.

La migración `LinkUsersToAuthoredContent` agrega columnas nullable y la tabla de usuarios sin borrar los valores anteriores. `DatabaseInitializer` enlaza tickets/comentarios únicamente cuando existe exactamente un `User` preexistente cuyo `Subject` coincide tras `Trim` y comparación ordinal insensible a mayúsculas, y solo cuando `Database:InitializeData=true`. Valores vacíos, no reconocidos o ambiguos quedan sin FK y conservan el texto original para conciliación manual. La operación es idempotente. Con `Database:InitializeSchema=false` y `Database:InitializeData=false` no se ejecutan migraciones, seed ni vinculación automática. `SupportTicketsApp` ya tenía la migración aplicada en esta revisión; `EdenredTest` permanece fuera del flujo de la API.

`/db/01_schema.sql` sigue siendo el entregable SQL independiente con `User`, `Ticket` y `Comment` y FKs por GUID. Las migraciones EF sirven a la API práctica y soportan SQL Server/SQLite mediante rutas verificadas separadamente.

## Pruebas

- `ApiAuthorizationTests`: 401 sin token, 401 con token inválido, 403 para Agent y 200 para Supervisor.
- `UserPersistenceTests` y `LegacyAuthorMigrationTests`: migraciones SQLite aisladas, FKs, autores con espacios/mayúsculas, valores desconocidos, identificadores no correo, vacíos e idempotencia.
- `npm run e2e`: login local, listado/filtro, creación, comentario y rechazo de cambio de estado para Agent.
