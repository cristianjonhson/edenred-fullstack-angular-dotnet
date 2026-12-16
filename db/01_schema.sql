-- Dialecto SQL Server. La aplicación práctica usa SQL Server como proveedor principal y SQLite como alternativa aislada.
CREATE TABLE dbo.[User]
(
    Id          UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_User PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),
    Email       NVARCHAR(320) NOT NULL
        CONSTRAINT UQ_User_Email UNIQUE,
    DisplayName NVARCHAR(120) NOT NULL,
    CreatedAt   DATETIME2(3) NOT NULL
        CONSTRAINT DF_User_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.Ticket
(
    Id          UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_Ticket PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),
    Title       NVARCHAR(120) NOT NULL,
    Description NVARCHAR(2000) NOT NULL,
    Priority    NVARCHAR(10) NOT NULL
        CONSTRAINT CK_Ticket_Priority
        CHECK (Priority IN ('Low', 'Medium', 'High', 'Critical')),
    Status      NVARCHAR(12) NOT NULL
        CONSTRAINT CK_Ticket_Status
        CHECK (Status IN ('Open', 'InProgress', 'Resolved', 'Closed')),
    CreatedAt   DATETIME2(3) NOT NULL
        CONSTRAINT DF_Ticket_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt   DATETIME2(3) NOT NULL
        CONSTRAINT DF_Ticket_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy   UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT FK_Ticket_User
        FOREIGN KEY (CreatedBy) REFERENCES dbo.[User](Id)
);
GO

CREATE TABLE dbo.[Comment]
(
    Id        UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_Comment PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),
    TicketId  UNIQUEIDENTIFIER NOT NULL,
    [Text]    NVARCHAR(1000) NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL
        CONSTRAINT DF_Comment_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT FK_Comment_Ticket
        FOREIGN KEY (TicketId) REFERENCES dbo.Ticket(Id),
    CONSTRAINT FK_Comment_User
        FOREIGN KEY (CreatedBy) REFERENCES dbo.[User](Id)
);
GO

CREATE INDEX IX_Ticket_Status_Priority_CreatedAt
    ON dbo.Ticket (Status, Priority, CreatedAt DESC);
GO

CREATE INDEX IX_Comment_TicketId
    ON dbo.[Comment] (TicketId);
GO
