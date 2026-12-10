IF DB_ID(N'TaxOfficeDB') IS NULL CREATE DATABASE TaxOfficeDB;
GO
USE TaxOfficeDB;
GO
IF OBJECT_ID(N'dbo.vw_NotesApi', N'V') IS NOT NULL DROP VIEW dbo.vw_NotesApi;
GO
IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL
CREATE TABLE dbo.Payments (
    PaymentId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
    DeclarationId int NOT NULL,
    TaxpayerId int NOT NULL,
    PaymentDate date NOT NULL,
    Amount decimal(12,2) NOT NULL,
    PaymentStatus nvarchar(30) NOT NULL
);
IF OBJECT_ID(N'dbo.Inspections', N'U') IS NULL
CREATE TABLE dbo.Inspections (
    InspectionId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Inspections PRIMARY KEY,
    TaxpayerId int NOT NULL,
    StartedOn date NOT NULL,
    CompletedOn date NOT NULL,
    InspectionStatus nvarchar(30) NOT NULL,
    Result nvarchar(500) NOT NULL
);
IF OBJECT_ID(N'dbo.Declarations', N'U') IS NULL
CREATE TABLE dbo.Declarations (
    DeclarationId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Declarations PRIMARY KEY,
    TaxpayerId int NOT NULL,
    TaxTypeId int NOT NULL,
    TaxYear int NOT NULL,
    FiledOn date NOT NULL,
    DeclaredAmount decimal(12,2) NOT NULL,
    Status nvarchar(30) NOT NULL,
    CONSTRAINT UQ_Declarations_TaxpayerYearType UNIQUE (TaxpayerId, TaxTypeId, TaxYear)
);
IF OBJECT_ID(N'dbo.TaxTypes', N'U') IS NULL
CREATE TABLE dbo.TaxTypes (
    TaxTypeId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaxTypes PRIMARY KEY,
    TypeName nvarchar(100) NOT NULL CONSTRAINT UQ_TaxTypes_TypeName UNIQUE,
    RatePercent decimal(5,2) NOT NULL,
    Description nvarchar(300) NOT NULL
);
IF OBJECT_ID(N'dbo.Taxpayers', N'U') IS NULL
CREATE TABLE dbo.Taxpayers (
    TaxpayerId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Taxpayers PRIMARY KEY,
    TaxpayerType nvarchar(30) NOT NULL,
    FullName nvarchar(160) NOT NULL,
    TaxNumber nvarchar(20) NOT NULL CONSTRAINT UQ_Taxpayers_TaxNumber UNIQUE,
    Phone nvarchar(30) NOT NULL,
    Email nvarchar(120) NOT NULL,
    RegisteredOn date NOT NULL
);
IF OBJECT_ID(N'dbo.Accounts', N'U') IS NULL
CREATE TABLE dbo.Accounts (
    AccountId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Accounts PRIMARY KEY,
    Login nvarchar(50) NOT NULL CONSTRAINT UQ_Accounts_Login UNIQUE,
    PasswordHash char(64) NOT NULL,
    DisplayName nvarchar(100) NOT NULL,
    RoleName nvarchar(30) NOT NULL,
    FailedAttempts int NOT NULL CONSTRAINT DF_Accounts_FailedAttempts DEFAULT 0,
    LockedUntil datetime2 NOT NULL CONSTRAINT DF_Accounts_LockedUntil DEFAULT ('19000101')
);
IF OBJECT_ID(N'dbo.Notes', N'U') IS NULL
CREATE TABLE dbo.Notes (
    NoteId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notes PRIMARY KEY,
    Login nvarchar(50) NOT NULL,
    Title nvarchar(120) NOT NULL,
    NoteText nvarchar(1000) NOT NULL,
    CreatedAt datetime2 NOT NULL,
    DueDate date NOT NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Declarations_Taxpayers') ALTER TABLE dbo.Declarations ADD CONSTRAINT FK_Declarations_Taxpayers FOREIGN KEY(TaxpayerId) REFERENCES dbo.Taxpayers(TaxpayerId);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Declarations_TaxTypes') ALTER TABLE dbo.Declarations ADD CONSTRAINT FK_Declarations_TaxTypes FOREIGN KEY(TaxTypeId) REFERENCES dbo.TaxTypes(TaxTypeId);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Payments_Declarations') ALTER TABLE dbo.Payments ADD CONSTRAINT FK_Payments_Declarations FOREIGN KEY(DeclarationId) REFERENCES dbo.Declarations(DeclarationId);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Payments_Taxpayers') ALTER TABLE dbo.Payments ADD CONSTRAINT FK_Payments_Taxpayers FOREIGN KEY(TaxpayerId) REFERENCES dbo.Taxpayers(TaxpayerId);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Inspections_Taxpayers') ALTER TABLE dbo.Inspections ADD CONSTRAINT FK_Inspections_Taxpayers FOREIGN KEY(TaxpayerId) REFERENCES dbo.Taxpayers(TaxpayerId);
GO
IF NOT EXISTS (SELECT 1 FROM dbo.TaxTypes) INSERT dbo.TaxTypes(TypeName,RatePercent,Description) VALUES
(N'Налог на доходы физических лиц',13,N'Налог с доходов физических лиц'),
(N'Налог на прибыль организаций',20,N'Налог на прибыль организаций'),
(N'Налог на имущество',2.2,N'Налог на имущество организаций');
IF NOT EXISTS (SELECT 1 FROM dbo.Taxpayers) INSERT dbo.Taxpayers(TaxpayerType,FullName,TaxNumber,Phone,Email,RegisteredOn) VALUES
(N'Физическое лицо',N'Иванов Иван Иванович',N'770100100100',N'+7 900 111-22-33',N'ivanov@example.ru','2024-01-10'),
(N'Организация',N'ООО Ромашка',N'7701001001',N'+7 900 222-33-44',N'office@romashka.example','2023-09-14');
IF NOT EXISTS (SELECT 1 FROM dbo.Declarations) INSERT dbo.Declarations(TaxpayerId,TaxTypeId,TaxYear,FiledOn,DeclaredAmount,Status) VALUES
(1,1,2025,'2026-03-15',850000,N'Принята'),(2,2,2025,'2026-03-20',2400000,N'На проверке');
IF NOT EXISTS (SELECT 1 FROM dbo.Payments) INSERT dbo.Payments(DeclarationId,TaxpayerId,PaymentDate,Amount,PaymentStatus) VALUES
(1,1,'2026-04-15',110500,N'Оплачен'),(2,2,'2026-04-20',480000,N'Ожидает оплаты');
IF NOT EXISTS (SELECT 1 FROM dbo.Inspections) INSERT dbo.Inspections(TaxpayerId,StartedOn,CompletedOn,InspectionStatus,Result) VALUES
(1,'2026-05-01','2026-05-18',N'Завершена',N'Нарушений не выявлено'),(2,'2026-05-10','1900-01-01',N'В работе',N'Запрошены документы');
IF NOT EXISTS (SELECT 1 FROM dbo.Accounts WHERE Login=N'admin') INSERT dbo.Accounts(Login,PasswordHash,DisplayName,RoleName) VALUES(N'admin',CONVERT(varchar(64),HASHBYTES('SHA2_256','admin123'),2),N'Администратор',N'Администратор');
IF NOT EXISTS (SELECT 1 FROM dbo.Notes) INSERT dbo.Notes(Login,Title,NoteText,CreatedAt,DueDate) VALUES
(N'admin',N'Проверить декларацию',N'Подготовить документы по камеральной проверке','2026-06-01T09:00:00','2026-06-10');
GO
CREATE VIEW dbo.vw_NotesApi AS
SELECT NoteId, Login, Title, NoteText, CreatedAt, DueDate,
       CONCAT(Title, N' — ', Login) AS TitleWithLogin,
       CONVERT(char(10), DueDate, 23) AS DueDateFormatted
FROM dbo.Notes;
GO
-- Простая выборка
SELECT TaxpayerId, FullName, TaxNumber FROM dbo.Taxpayers ORDER BY FullName;
-- Групповой запрос: количество деклараций и сумма начислений по типам налога
SELECT tt.TypeName, COUNT(d.DeclarationId) AS DeclarationCount,
       COALESCE(SUM(d.DeclaredAmount), 0) AS TotalDeclared
FROM dbo.TaxTypes tt LEFT JOIN dbo.Declarations d ON d.TaxTypeId=tt.TaxTypeId
GROUP BY tt.TypeName ORDER BY TotalDeclared DESC;
GO


