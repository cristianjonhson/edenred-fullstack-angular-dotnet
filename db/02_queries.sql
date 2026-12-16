-- 1. Listado paginado. Parámetros: @Status, @Priority nullable, @Page, @PageSize.
DECLARE @Status NVARCHAR(12) = NULL,
        @Priority NVARCHAR(10) = NULL,
        @Page INT = 1,
        @PageSize INT = 20;

SELECT t.Id,
       t.Title,
       t.Priority,
       t.Status,
       t.CreatedAt,
       u.DisplayName AS CreatedBy,
       COUNT(c.Id) AS CommentCount,
       COUNT(*) OVER () AS TotalRows
FROM dbo.Ticket AS t
JOIN dbo.[User] AS u ON u.Id = t.CreatedBy
LEFT JOIN dbo.[Comment] AS c ON c.TicketId = t.Id
WHERE (@Status IS NULL OR t.Status = @Status)
  AND (@Priority IS NULL OR t.Priority = @Priority)
GROUP BY t.Id,
         t.Title,
         t.Priority,
         t.Status,
         t.CreatedAt,
         u.DisplayName
ORDER BY t.CreatedAt DESC
OFFSET (@Page - 1) * @PageSize ROWS
FETCH NEXT @PageSize ROWS ONLY;
GO

-- 2. Top 5 creadores en los últimos 30 días.
SELECT TOP (5)
       u.Id,
       u.DisplayName,
       u.Email,
       COUNT(*) AS TicketsCreated
FROM dbo.Ticket AS t
JOIN dbo.[User] AS u ON u.Id = t.CreatedBy
WHERE t.CreatedAt >= DATEADD(DAY, -30, SYSUTCDATETIME())
GROUP BY u.Id,
         u.DisplayName,
         u.Email
ORDER BY TicketsCreated DESC;
GO

-- 3. Búsqueda case-insensitive (depende de la collation; COLLATE fuerza una opción común).
DECLARE @q NVARCHAR(200) = N'portal';

SELECT t.Id,
       t.Title,
       t.Description,
       t.Status,
       t.Priority
FROM dbo.Ticket AS t
WHERE t.Title COLLATE Latin1_General_100_CI_AS LIKE N'%' + @q + N'%'
   OR t.Description COLLATE Latin1_General_100_CI_AS LIKE N'%' + @q + N'%';
GO

-- 4. Atrasados: sustituir @Days por el umbral del negocio.
DECLARE @Days INT = 7;

SELECT t.Id,
       t.Title,
       t.Status,
       t.CreatedAt,
       DATEDIFF(DAY, t.CreatedAt, SYSUTCDATETIME()) AS AgeDays
FROM dbo.Ticket AS t
WHERE t.CreatedAt < DATEADD(DAY, -@Days, SYSUTCDATETIME())
  AND t.Status <> 'Closed';
GO
