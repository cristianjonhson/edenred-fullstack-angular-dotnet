-- Datos de verificación para SQL Server. No contiene credenciales y no reemplaza el DDL.
-- IDs fijos e INSERT condicional para poder ejecutar el script más de una vez.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = '11111111-1111-1111-1111-111111111111')
    INSERT INTO dbo.[User] (Id, Email, DisplayName) VALUES ('11111111-1111-1111-1111-111111111111', N'alice@example.test', N'Alice Analyst');
IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = '22222222-2222-2222-2222-222222222222')
    INSERT INTO dbo.[User] (Id, Email, DisplayName) VALUES ('22222222-2222-2222-2222-222222222222', N'bob@example.test', N'Bob Builder');
IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = '33333333-3333-3333-3333-333333333333')
    INSERT INTO dbo.[User] (Id, Email, DisplayName) VALUES ('33333333-3333-3333-3333-333333333333', N'carol@example.test', N'Carol Coordinator');

IF NOT EXISTS (SELECT 1 FROM dbo.Ticket WHERE Id = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa')
    INSERT INTO dbo.Ticket (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy)
    VALUES ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Portal access failure', N'Users cannot access the support portal.', N'High', N'Open', '2026-12-15T10:00:00', '2026-12-15T10:00:00', '11111111-1111-1111-1111-111111111111');
IF NOT EXISTS (SELECT 1 FROM dbo.Ticket WHERE Id = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb')
    INSERT INTO dbo.Ticket (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy)
    VALUES ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', N'Printer queue delayed', N'Finance print jobs remain in the queue.', N'Medium', N'InProgress', '2026-12-10T09:30:00', '2026-12-11T12:00:00', '22222222-2222-2222-2222-222222222222');
IF NOT EXISTS (SELECT 1 FROM dbo.Ticket WHERE Id = 'cccccccc-cccc-cccc-cccc-cccccccccccc')
    INSERT INTO dbo.Ticket (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy)
    VALUES ('cccccccc-cccc-cccc-cccc-cccccccccccc', N'Legacy integration timeout', N'The legacy integration times out during reconciliation.', N'Critical', N'Resolved', '2026-11-01T08:00:00', '2026-11-05T16:00:00', '11111111-1111-1111-1111-111111111111');
IF NOT EXISTS (SELECT 1 FROM dbo.Ticket WHERE Id = 'dddddddd-dddd-dddd-dddd-dddddddddddd')
    INSERT INTO dbo.Ticket (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy)
    VALUES ('dddddddd-dddd-dddd-dddd-dddddddddddd', N'Closed account request', N'Account closure request completed by support.', N'Low', N'Closed', '2026-11-20T14:00:00', '2026-11-21T10:00:00', '33333333-3333-3333-3333-333333333333');
IF NOT EXISTS (SELECT 1 FROM dbo.Ticket WHERE Id = 'eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee')
    INSERT INTO dbo.Ticket (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy)
    VALUES ('eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee', N'Critical payment alert', N'Payment alerts are not visible in the operations dashboard.', N'Critical', N'Open', '2026-12-14T11:00:00', '2026-12-14T11:00:00', '33333333-3333-3333-3333-333333333333');

IF NOT EXISTS (SELECT 1 FROM dbo.[Comment] WHERE Id = 'aaaaaaaa-0000-0000-0000-000000000001')
    INSERT INTO dbo.[Comment] (Id, TicketId, [Text], CreatedAt, CreatedBy) VALUES ('aaaaaaaa-0000-0000-0000-000000000001', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Access logs were requested.', '2026-12-15T11:00:00', '22222222-2222-2222-2222-222222222222');
IF NOT EXISTS (SELECT 1 FROM dbo.[Comment] WHERE Id = 'aaaaaaaa-0000-0000-0000-000000000002')
    INSERT INTO dbo.[Comment] (Id, TicketId, [Text], CreatedAt, CreatedBy) VALUES ('aaaaaaaa-0000-0000-0000-000000000002', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'Identity provider is being checked.', '2026-12-15T12:00:00', '11111111-1111-1111-1111-111111111111');
IF NOT EXISTS (SELECT 1 FROM dbo.[Comment] WHERE Id = 'cccccccc-0000-0000-0000-000000000001')
    INSERT INTO dbo.[Comment] (Id, TicketId, [Text], CreatedAt, CreatedBy) VALUES ('cccccccc-0000-0000-0000-000000000001', 'cccccccc-cccc-cccc-cccc-cccccccccccc', N'Timeout was resolved after retrying the adapter.', '2026-11-02T10:00:00', '11111111-1111-1111-1111-111111111111');
IF NOT EXISTS (SELECT 1 FROM dbo.[Comment] WHERE Id = 'dddddddd-0000-0000-0000-000000000001')
    INSERT INTO dbo.[Comment] (Id, TicketId, [Text], CreatedAt, CreatedBy) VALUES ('dddddddd-0000-0000-0000-000000000001', 'dddddddd-dddd-dddd-dddd-dddddddddddd', N'Closure was approved.', '2026-11-20T15:00:00', '33333333-3333-3333-3333-333333333333');
IF NOT EXISTS (SELECT 1 FROM dbo.[Comment] WHERE Id = 'dddddddd-0000-0000-0000-000000000002')
    INSERT INTO dbo.[Comment] (Id, TicketId, [Text], CreatedAt, CreatedBy) VALUES ('dddddddd-0000-0000-0000-000000000002', 'dddddddd-dddd-dddd-dddd-dddddddddddd', N'Customer was notified.', '2026-11-20T16:00:00', '22222222-2222-2222-2222-222222222222');
IF NOT EXISTS (SELECT 1 FROM dbo.[Comment] WHERE Id = 'dddddddd-0000-0000-0000-000000000003')
    INSERT INTO dbo.[Comment] (Id, TicketId, [Text], CreatedAt, CreatedBy) VALUES ('dddddddd-0000-0000-0000-000000000003', 'dddddddd-dddd-dddd-dddd-dddddddddddd', N'Case was archived.', '2026-11-21T10:00:00', '33333333-3333-3333-3333-333333333333');

COMMIT TRANSACTION;
