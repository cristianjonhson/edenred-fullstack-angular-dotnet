# Rendimiento

- `IX_Ticket_Status_Priority_CreatedAt`: `(Status, Priority, CreatedAt DESC)` incluye el patrón de filtros y orden del listado paginado.
- `IX_Comment_TicketId`: `(TicketId)` acelera el `LEFT JOIN`, el conteo y la consulta de comentarios.

Ambos índices también están incluidos como `CREATE INDEX` en `01_schema.sql`.

Mediría cada consulta con el mismo volumen representativo y parámetros: plan de ejecución real (costo, scans/seeks), `SET STATISTICS IO, TIME ON`, duración, lecturas lógicas y cardinalidad estimada frente a real. Compararía antes/después varias ejecuciones y actualizaría estadísticas; no asumiría que un índice mejora sin medir su costo de escritura.

Antipatrón: aplicar funciones a columnas filtradas (por ejemplo `LOWER(Title)`) o usar `SELECT *` impide aprovechar índices y aumenta I/O. Se seleccionan columnas explícitas y se usa una collation case-insensitive; para búsquedas grandes se evaluaría Full-Text Search en vez de `LIKE '%q%'`.
