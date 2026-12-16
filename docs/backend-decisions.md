# Decisiones backend

- Se usa .NET 8 porque la sección específica del examen lo solicita, aunque las instrucciones generales mencionan .NET 6.
- La API separa API, Application, Domain e Infrastructure para hacer visible el flujo sin introducir mediadores innecesarios.
- SQL Server + EF Core es el proveedor principal; SQLite sigue disponible como alternativa explícita. `EdenredTest` y `/db` quedan separados de `SupportTicketsApp` y de sus migraciones EF.
- Los DTOs y DataAnnotations evitan overposting y validan los límites antes de persistir.
- El middleware convierte errores conocidos a ProblemDetails; las excepciones inesperadas se registran sin filtrar trazas.
- JWT Bearer valida issuer, audience, firma, expiración y rol; el emisor de perfiles sintéticos solo se habilita en Development/Test. Producción debe sustituirlo por un IdP OIDC externo configurado fuera del repositorio.
- La transición de estado vive en la entidad de dominio para que la regla no dependa del controlador.
- Los límites de campos y los valores del contrato se centralizan solo donde son estables y reutilizados.
- `User` relaciona tickets y comentarios nuevos mediante FK `CreatedByUserId`; la migración conserva `CreatedBy` durante la transición y no vincula automáticamente autores históricos. La conciliación de datos existentes requiere un mapeo explícito revisado.
- Las migraciones EF se ejecutan con `Database:InitializeSchema=true`; la migración de usuarios se probó en SQLite aislado y SQL Server aislado. Las bases existentes no se migraron en esta tarea.
- Compose exige `MSSQL_SA_PASSWORD` y `JWT_SIGNING_KEY` externos, healthcheck, volumen propio y `TrustServerCertificate=True` limitado al desarrollo.
