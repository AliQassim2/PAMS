-- =============================================================
-- PAMS database schema
-- Run by the app on first start (environment/schemaDB.cs) against an
-- empty database. Batches are separated by GO.
-- Column names match what the C# code reads (views feed the grids).
-- =============================================================

-- ---------- Tables ----------

CREATE TABLE Users (
    ID          INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Username    NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    [Password]  NVARCHAR(200) NOT NULL,           -- pbkdf2$<iterations>$<salt>$<hash>
    [Type]      TINYINT       NOT NULL CONSTRAINT CK_Users_Type CHECK ([Type] BETWEEN 0 AND 3),
    Created_at  DATETIME2(0)  NOT NULL CONSTRAINT DF_Users_Created_at DEFAULT SYSUTCDATETIME(),
    Who_added   INT NULL CONSTRAINT FK_Users_WhoAdded REFERENCES Users(ID)
);
GO

CREATE TABLE Beneficiaries (
    id   INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL CONSTRAINT UQ_Beneficiaries_Name UNIQUE
);
GO

CREATE TABLE Executors (
    id   INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL CONSTRAINT UQ_Executors_Name UNIQUE
);
GO

CREATE TABLE Project (
    ID              INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(100)  NOT NULL,
    [Type]          TINYINT        NOT NULL CONSTRAINT CK_Project_Type CHECK ([Type] IN (0, 1)),  -- 0 استثماري, 1 تنفيذي
    StartDate       DATE           NOT NULL,
    AllocatedAmount DECIMAL(18, 2) NOT NULL CONSTRAINT CK_Project_Amount CHECK (AllocatedAmount >= 0),
    BeneficiaryID   INT            NOT NULL CONSTRAINT FK_Project_Beneficiary REFERENCES Beneficiaries(id),
    add_by          INT            NOT NULL CONSTRAINT FK_Project_User REFERENCES Users(ID),
    CreatedAt       DATETIME2(0)   NOT NULL CONSTRAINT DF_Project_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE PaymentVoucher (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    [Date]     DATE           NOT NULL,
    Amount     DECIMAL(18, 2) NOT NULL CONSTRAINT CK_PaymentVoucher_Amount CHECK (Amount > 0),
    Notes      NVARCHAR(500)  NULL,
    ProjectID  INT NOT NULL CONSTRAINT FK_PaymentVoucher_Project  REFERENCES Project(ID),
    ExecutorID INT NOT NULL CONSTRAINT FK_PaymentVoucher_Executor REFERENCES Executors(id)
);
GO

CREATE TABLE ReceiptVoucher (
    id        INT IDENTITY(1,1) PRIMARY KEY,
    [Date]    DATE           NOT NULL,
    Amount    DECIMAL(18, 2) NOT NULL CONSTRAINT CK_ReceiptVoucher_Amount CHECK (Amount > 0),
    Notes     NVARCHAR(500)  NULL,
    ProjectID INT NOT NULL CONSTRAINT FK_ReceiptVoucher_Project REFERENCES Project(ID)
);
GO

-- ---------- Views (what the grids show) ----------

CREATE VIEW infoUsers AS
SELECT  u.ID, u.Name, u.Username, u.[Type],
        CASE u.[Type] WHEN 0 THEN N'ادمن' WHEN 1 THEN N'مسؤول المشاريع'
                      WHEN 2 THEN N'مسؤول المالي' ELSE N'مراقب' END AS UserType,
        u.[Password], u.Created_at,
        w.Name AS who_added,
        CASE w.[Type] WHEN 0 THEN N'ادمن' WHEN 1 THEN N'مسؤول المشاريع'
                      WHEN 2 THEN N'مسؤول المالي' WHEN 3 THEN N'مراقب' END AS WhoAddedType
FROM Users u
LEFT JOIN Users w ON w.ID = u.Who_added;
GO

CREATE VIEW infoProjects AS
SELECT  p.ID, p.Name, p.[Type],
        CASE p.[Type] WHEN 0 THEN N'استثماري' ELSE N'تنفيذي' END AS TypeName,
        p.StartDate, p.AllocatedAmount, p.BeneficiaryID,
        b.Name AS BeneficiarieName,
        p.add_by, u.Username AS UsernameAdded, p.CreatedAt
FROM Project p
JOIN Beneficiaries b ON b.id = p.BeneficiaryID
JOIN Users u ON u.ID = p.add_by;
GO

CREATE VIEW PaymentVouchers AS
SELECT  v.id, v.[Date], v.Amount, v.Notes, v.ProjectID, v.ExecutorID,
        p.Name AS [Project Name], e.Name AS [Executor Name]
FROM PaymentVoucher v
JOIN Project p   ON p.ID = v.ProjectID
JOIN Executors e ON e.id = v.ExecutorID;
GO

CREATE VIEW ReceiptVouchers AS
SELECT  v.id, v.[Date], v.Amount, v.Notes, v.ProjectID, p.Name AS [Project Name]
FROM ReceiptVoucher v
JOIN Project p ON p.ID = v.ProjectID;
GO

-- ---------- Users ----------

CREATE PROCEDURE AddUser @name NVARCHAR(100), @username NVARCHAR(50), @type TINYINT,
                         @password NVARCHAR(200), @whoAdded INT = NULL
AS
    INSERT INTO Users (Name, Username, [Type], [Password], Who_added)
    VALUES (@name, @username, @type, @password, @whoAdded);
GO

CREATE PROCEDURE UpdateUser @name NVARCHAR(100), @username NVARCHAR(50), @type TINYINT,
                            @password NVARCHAR(200), @id INT
AS
    UPDATE Users SET Name = @name, Username = @username, [Type] = @type, [Password] = @password
    WHERE ID = @id;
GO

CREATE PROCEDURE SetUserPassword @id INT, @password NVARCHAR(200)
AS
    UPDATE Users SET [Password] = @password WHERE ID = @id;
GO

CREATE PROCEDURE DeleteUser @id INT
AS
    DELETE FROM Users WHERE ID = @id;
GO

-- ---------- Projects ----------

CREATE PROCEDURE AddProject @name NVARCHAR(100), @type TINYINT, @date DATE,
                            @amount DECIMAL(18, 2), @benid INT, @userId INT
AS
    INSERT INTO Project (Name, [Type], StartDate, AllocatedAmount, BeneficiaryID, add_by)
    VALUES (@name, @type, @date, @amount, @benid, @userId);
GO

CREATE PROCEDURE UpdateProject @name NVARCHAR(100), @type TINYINT, @date DATE,
                               @amount DECIMAL(18, 2), @benid INT, @Id INT
AS
    UPDATE Project
    SET Name = @name, [Type] = @type, StartDate = @date, AllocatedAmount = @amount, BeneficiaryID = @benid
    WHERE ID = @Id;
GO

CREATE PROCEDURE DeleteProject @Id INT
AS
    DELETE FROM Project WHERE ID = @Id;
GO

-- ---------- Payment vouchers ----------

CREATE PROCEDURE AddPayment @date DATE, @amount DECIMAL(18, 2), @note NVARCHAR(500),
                            @projectId INT, @executorId INT
AS
    INSERT INTO PaymentVoucher ([Date], Amount, Notes, ProjectID, ExecutorID)
    VALUES (@date, @amount, @note, @projectId, @executorId);
GO

CREATE PROCEDURE UpdatePayment @date DATE, @amount DECIMAL(18, 2), @note NVARCHAR(500),
                               @projectId INT, @executorId INT, @id INT
AS
    UPDATE PaymentVoucher
    SET [Date] = @date, Amount = @amount, Notes = @note, ProjectID = @projectId, ExecutorID = @executorId
    WHERE id = @id;
GO

CREATE PROCEDURE DeletePayment @id INT
AS
    DELETE FROM PaymentVoucher WHERE id = @id;
GO

-- ---------- Receipt vouchers ----------

CREATE PROCEDURE AddReceipt @date DATE, @amount DECIMAL(18, 2), @notes NVARCHAR(500), @projectId INT
AS
    INSERT INTO ReceiptVoucher ([Date], Amount, Notes, ProjectID)
    VALUES (@date, @amount, @notes, @projectId);
GO

CREATE PROCEDURE UpdateReceipt @date DATE, @amount DECIMAL(18, 2), @notes NVARCHAR(500),
                               @projectId INT, @id INT
AS
    UPDATE ReceiptVoucher
    SET [Date] = @date, Amount = @amount, Notes = @notes, ProjectID = @projectId
    WHERE id = @id;
GO

CREATE PROCEDURE DeleteReceipt @id INT
AS
    DELETE FROM ReceiptVoucher WHERE id = @id;
GO

-- ---------- Report functions ----------
-- (The "Totle" spelling is kept because the C# report queries use it.)

-- Receipt totals per project in a date range.
CREATE FUNCTION ReceiptVouchersTotle (@fromdate DATE, @todate DATE)
RETURNS TABLE AS RETURN
    SELECT ProjectID, SUM(Amount) AS [Totle amount]
    FROM ReceiptVoucher
    WHERE [Date] BETWEEN @fromdate AND @todate
    GROUP BY ProjectID;
GO

-- Payment totals in a date range: @type 0 = per project (ID = project), 1 = per executor (ID = executor).
CREATE FUNCTION PaymentVouchersTotle (@fromdate DATE, @todate DATE, @type TINYINT)
RETURNS TABLE AS RETURN
    SELECT CASE WHEN @type = 0 THEN ProjectID ELSE ExecutorID END AS ID,
           SUM(Amount) AS [Totle amount]
    FROM PaymentVoucher
    WHERE [Date] BETWEEN @fromdate AND @todate
    GROUP BY CASE WHEN @type = 0 THEN ProjectID ELSE ExecutorID END;
GO

-- Allocated amounts per beneficiary for projects that start in a date range.
CREATE FUNCTION ProjectTotle (@fromdate DATE, @todate DATE)
RETURNS TABLE AS RETURN
    SELECT BeneficiaryID, SUM(AllocatedAmount) AS [Totle amount]
    FROM Project
    WHERE StartDate BETWEEN @fromdate AND @todate
    GROUP BY BeneficiaryID;
GO

-- =============================================================
-- Audit log
-- Every insert/update/delete on the main tables is recorded by a trigger.
-- The app puts the logged-in user's id in SESSION_CONTEXT('user_id') on each
-- connection (DB.cs / AppDbContext), so the trigger knows who did it.
-- The log is append-only: updates and deletes on it are refused.
-- =============================================================

CREATE TABLE AuditLog (
    id        BIGINT IDENTITY(1,1) PRIMARY KEY,
    At        DATETIME2(0)  NOT NULL CONSTRAINT DF_AuditLog_At DEFAULT SYSUTCDATETIME(), -- UTC: the server may run in another time zone (Docker = UTC)
    UserID    INT           NULL,          -- no FK: the log must survive user deletion
    [Action]  NVARCHAR(10)  NOT NULL,      -- INSERT / UPDATE / DELETE
    TableName NVARCHAR(50)  NOT NULL,
    RecordID  INT           NOT NULL,
    OldValues NVARCHAR(MAX) NULL,          -- JSON
    NewValues NVARCHAR(MAX) NULL           -- JSON
);
GO

CREATE TRIGGER trg_AuditLog_ReadOnly ON AuditLog INSTEAD OF UPDATE, DELETE
AS
    THROW 50001, N'سجل التدقيق لا يمكن تعديله او حذفه', 1;
GO

CREATE TRIGGER trg_Project_Audit ON Project AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLog (UserID, [Action], TableName, RecordID, OldValues, NewValues)
    SELECT CAST(SESSION_CONTEXT(N'user_id') AS INT),
           CASE WHEN i.ID IS NOT NULL AND d.ID IS NOT NULL THEN N'UPDATE' WHEN i.ID IS NOT NULL THEN N'INSERT' ELSE N'DELETE' END,
           N'Project', COALESCE(i.ID, d.ID),
           (SELECT x.* FROM deleted x  WHERE x.ID = d.ID FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
           (SELECT x.* FROM inserted x WHERE x.ID = i.ID FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i FULL OUTER JOIN deleted d ON i.ID = d.ID;
END
GO

CREATE TRIGGER trg_PaymentVoucher_Audit ON PaymentVoucher AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLog (UserID, [Action], TableName, RecordID, OldValues, NewValues)
    SELECT CAST(SESSION_CONTEXT(N'user_id') AS INT),
           CASE WHEN i.id IS NOT NULL AND d.id IS NOT NULL THEN N'UPDATE' WHEN i.id IS NOT NULL THEN N'INSERT' ELSE N'DELETE' END,
           N'PaymentVoucher', COALESCE(i.id, d.id),
           (SELECT x.* FROM deleted x  WHERE x.id = d.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
           (SELECT x.* FROM inserted x WHERE x.id = i.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i FULL OUTER JOIN deleted d ON i.id = d.id;
END
GO

CREATE TRIGGER trg_ReceiptVoucher_Audit ON ReceiptVoucher AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLog (UserID, [Action], TableName, RecordID, OldValues, NewValues)
    SELECT CAST(SESSION_CONTEXT(N'user_id') AS INT),
           CASE WHEN i.id IS NOT NULL AND d.id IS NOT NULL THEN N'UPDATE' WHEN i.id IS NOT NULL THEN N'INSERT' ELSE N'DELETE' END,
           N'ReceiptVoucher', COALESCE(i.id, d.id),
           (SELECT x.* FROM deleted x  WHERE x.id = d.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
           (SELECT x.* FROM inserted x WHERE x.id = i.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i FULL OUTER JOIN deleted d ON i.id = d.id;
END
GO

CREATE TRIGGER trg_Beneficiaries_Audit ON Beneficiaries AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLog (UserID, [Action], TableName, RecordID, OldValues, NewValues)
    SELECT CAST(SESSION_CONTEXT(N'user_id') AS INT),
           CASE WHEN i.id IS NOT NULL AND d.id IS NOT NULL THEN N'UPDATE' WHEN i.id IS NOT NULL THEN N'INSERT' ELSE N'DELETE' END,
           N'Beneficiaries', COALESCE(i.id, d.id),
           (SELECT x.* FROM deleted x  WHERE x.id = d.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
           (SELECT x.* FROM inserted x WHERE x.id = i.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i FULL OUTER JOIN deleted d ON i.id = d.id;
END
GO

CREATE TRIGGER trg_Executors_Audit ON Executors AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLog (UserID, [Action], TableName, RecordID, OldValues, NewValues)
    SELECT CAST(SESSION_CONTEXT(N'user_id') AS INT),
           CASE WHEN i.id IS NOT NULL AND d.id IS NOT NULL THEN N'UPDATE' WHEN i.id IS NOT NULL THEN N'INSERT' ELSE N'DELETE' END,
           N'Executors', COALESCE(i.id, d.id),
           (SELECT x.* FROM deleted x  WHERE x.id = d.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
           (SELECT x.* FROM inserted x WHERE x.id = i.id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i FULL OUTER JOIN deleted d ON i.id = d.id;
END
GO

-- Users: the password hash is deliberately left out of the log.
CREATE TRIGGER trg_Users_Audit ON Users AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLog (UserID, [Action], TableName, RecordID, OldValues, NewValues)
    SELECT CAST(SESSION_CONTEXT(N'user_id') AS INT),
           CASE WHEN i.ID IS NOT NULL AND d.ID IS NOT NULL THEN N'UPDATE' WHEN i.ID IS NOT NULL THEN N'INSERT' ELSE N'DELETE' END,
           N'Users', COALESCE(i.ID, d.ID),
           (SELECT x.ID, x.Name, x.Username, x.[Type], x.Who_added FROM deleted x  WHERE x.ID = d.ID FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
           (SELECT x.ID, x.Name, x.Username, x.[Type], x.Who_added FROM inserted x WHERE x.ID = i.ID FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i FULL OUTER JOIN deleted d ON i.ID = d.ID;
END
GO

CREATE VIEW infoAuditLog AS
SELECT  a.id, a.At, ISNULL(u.Username, N'النظام') AS Username,
        CASE a.[Action] WHEN N'INSERT' THEN N'اضافة' WHEN N'UPDATE' THEN N'تعديل' ELSE N'حذف' END AS ActionName,
        a.[Action], a.TableName, a.RecordID, a.OldValues, a.NewValues
FROM AuditLog a
LEFT JOIN Users u ON u.ID = a.UserID;
GO

-- =============================================================
-- Dashboard: money per project
-- =============================================================

CREATE VIEW ProjectBalances AS
SELECT  p.ID, p.Name, b.Name AS BeneficiaryName, p.AllocatedAmount,
        ISNULL(pay.Total, 0) AS Paid,
        ISNULL(rec.Total, 0) AS Received,
        p.AllocatedAmount - ISNULL(pay.Total, 0) AS Remaining
FROM Project p
JOIN Beneficiaries b ON b.id = p.BeneficiaryID
OUTER APPLY (SELECT SUM(Amount) AS Total FROM PaymentVoucher v WHERE v.ProjectID = p.ID) pay
OUTER APPLY (SELECT SUM(Amount) AS Total FROM ReceiptVoucher v WHERE v.ProjectID = p.ID) rec;
GO
