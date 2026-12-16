# Decisiones backend

- Se usa .NET 8 porque la sección específica del examen lo solicita, aunque las instrucciones generales mencionan .NET 6.
- La API separa `Api`, `Application`, `Domain` e `Infrastructure`, haciendo explícito el flujo sin introducir mediadores innecesarios.
- SQL Server + EF Core es el proveedor principal; SQLite queda como alternativa explícita para pruebas aisladas. `EdenredTest` y `/db` son entregables independientes y no reciben migraciones EF.
- Los DTOs, DataAnnotations y límites centralizados validan entradas y evitan overposting; el middleware convierte errores conocidos a ProblemDetails y registra excepciones inesperadas sin filtrar trazas.
- JWT Bearer valida issuer, audience, firma, expiración y rol. Los perfiles sintéticos solo se habilitan en Development/Test; producción debe usar un IdP OIDC externo.
- La transición de estado vive en la entidad de dominio, junto con las reglas y límites de campos, para que el comportamiento no dependa del controlador.
- `User` relaciona tickets y comentarios nuevos mediante `CreatedByUserId`; la migración conserva `CreatedBy` y no vincula automáticamente autores históricos. La conciliación requiere un mapeo explícito revisado.
- `Database:InitializeSchema` controla migraciones y `Database:InitializeData` controla seed. La migración de usuarios se verificó con SQLite y SQL Server aislados; no se migraron bases existentes.
- Compose exige `MSSQL_SA_PASSWORD` y `JWT_SIGNING_KEY` externos, healthcheck y volumen propio; `TrustServerCertificate=True` queda limitado al desarrollo local.
