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




/* Дополнительные демонстрационные данные. Все ИНН/контакты вымышлены.
   Блок можно запускать повторно: существующие записи не дублируются. */
INSERT dbo.Taxpayers(TaxpayerType,FullName,TaxNumber,Phone,Email,RegisteredOn)
SELECT v.TaxpayerType,v.FullName,v.TaxNumber,v.Phone,v.Email,v.RegisteredOn
FROM (VALUES
(N'Физическое лицо',N'Петрова Анна Сергеевна',N'770200200201',N'+7 900 301-10-01',N'petrova@example.ru',CONVERT(date,'2024-02-12')),
(N'Физическое лицо',N'Сидоров Павел Андреевич',N'770300300302',N'+7 900 301-10-02',N'sidorov@example.ru',CONVERT(date,'2024-03-08')),
(N'Физическое лицо',N'Кузнецова Мария Игоревна',N'770400400403',N'+7 900 301-10-03',N'kuznetsova@example.ru',CONVERT(date,'2024-04-19')),
(N'Физическое лицо',N'Смирнов Дмитрий Олегович',N'770500500504',N'+7 900 301-10-04',N'smirnov@example.ru',CONVERT(date,'2024-06-03')),
(N'Физическое лицо',N'Волкова Елена Павловна',N'770600600605',N'+7 900 301-10-05',N'volkova@example.ru',CONVERT(date,'2024-07-22')),
(N'Физическое лицо',N'Морозов Кирилл Денисович',N'770700700706',N'+7 900 301-10-06',N'morozov@example.ru',CONVERT(date,'2024-09-11')),
(N'Организация',N'ООО Вектор',N'7702002002',N'+7 900 401-20-01',N'info@vector.example',CONVERT(date,'2023-10-05')),
(N'Организация',N'ООО Альфа',N'7703003003',N'+7 900 401-20-02',N'office@alpha.example',CONVERT(date,'2023-11-17')),
(N'Организация',N'ООО Горизонт',N'7704004004',N'+7 900 401-20-03',N'hello@gorizont.example',CONVERT(date,'2024-01-29')),
(N'Организация',N'АО ТехноСервис',N'7705005005',N'+7 900 401-20-04',N'contact@technoservice.example',CONVERT(date,'2024-05-14')),
(N'Организация',N'ООО Маяк',N'7706006006',N'+7 900 401-20-05',N'mail@mayak.example',CONVERT(date,'2024-08-08')),
(N'Организация',N'ООО Север',N'7707007007',N'+7 900 401-20-06',N'office@sever.example',CONVERT(date,'2024-10-21'))
) v(TaxpayerType,FullName,TaxNumber,Phone,Email,RegisteredOn)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Taxpayers t WHERE t.TaxNumber=v.TaxNumber);
GO

/* Декларации по существующим видам налогов и налогоплательщикам. */
INSERT dbo.Declarations(TaxpayerId,TaxTypeId,TaxYear,FiledOn,DeclaredAmount,Status)
SELECT t.TaxpayerId,tt.TaxTypeId,v.TaxYear,v.FiledOn,v.DeclaredAmount,v.Status
FROM (VALUES
(N'770200200201',N'Налог на доходы физических лиц',2025,CONVERT(date,'2026-03-12'),640000.00,N'Принята'),
(N'770300300302',N'Налог на доходы физических лиц',2025,CONVERT(date,'2026-03-18'),910000.00,N'На проверке'),
(N'770400400403',N'Налог на доходы физических лиц',2025,CONVERT(date,'2026-03-21'),520000.00,N'Принята'),
(N'770500500504',N'Налог на доходы физических лиц',2025,CONVERT(date,'2026-04-02'),780000.00,N'Отклонена'),
(N'770600600605',N'Налог на доходы физических лиц',2025,CONVERT(date,'2026-04-07'),1150000.00,N'Принята'),
(N'770700700706',N'Налог на доходы физических лиц',2025,CONVERT(date,'2026-04-11'),430000.00,N'На проверке'),
(N'7702002002',N'Налог на прибыль организаций',2025,CONVERT(date,'2026-03-16'),1850000.00,N'Принята'),
(N'7703003003',N'Налог на прибыль организаций',2025,CONVERT(date,'2026-03-22'),2640000.00,N'На проверке'),
(N'7704004004',N'Налог на прибыль организаций',2025,CONVERT(date,'2026-03-28'),1320000.00,N'Принята'),
(N'7705005005',N'Налог на прибыль организаций',2025,CONVERT(date,'2026-04-04'),3190000.00,N'Принята'),
(N'7706006006',N'Налог на прибыль организаций',2025,CONVERT(date,'2026-04-09'),970000.00,N'Отклонена'),
(N'7707007007',N'Налог на прибыль организаций',2025,CONVERT(date,'2026-04-13'),2210000.00,N'На проверке'),
(N'7702002002',N'Налог на имущество',2025,CONVERT(date,'2026-03-25'),410000.00,N'Принята'),
(N'7704004004',N'Налог на имущество',2025,CONVERT(date,'2026-04-01'),285000.00,N'На проверке'),
(N'7706006006',N'Налог на имущество',2025,CONVERT(date,'2026-04-10'),360000.00,N'Принята')
) v(TaxNumber,TypeName,TaxYear,FiledOn,DeclaredAmount,Status)
INNER JOIN dbo.Taxpayers t ON t.TaxNumber=v.TaxNumber
INNER JOIN dbo.TaxTypes tt ON tt.TypeName=v.TypeName
WHERE NOT EXISTS (
 SELECT 1 FROM dbo.Declarations d
 WHERE d.TaxpayerId=t.TaxpayerId AND d.TaxTypeId=tt.TaxTypeId AND d.TaxYear=v.TaxYear
);
GO

/* Платежи по части деклараций: есть оплаченные, ожидающие и просроченные. */
INSERT dbo.Payments(DeclarationId,TaxpayerId,PaymentDate,Amount,PaymentStatus)
SELECT d.DeclarationId,d.TaxpayerId,v.PaymentDate,v.Amount,v.PaymentStatus
FROM (VALUES
(N'770200200201',N'Налог на доходы физических лиц',N'Оплачен',CONVERT(date,'2026-04-15'),83200.00),
(N'770300300302',N'Налог на доходы физических лиц',N'Ожидает оплаты',CONVERT(date,'2026-04-20'),118300.00),
(N'770400400403',N'Налог на доходы физических лиц',N'Оплачен',CONVERT(date,'2026-04-22'),67600.00),
(N'770500500504',N'Налог на доходы физических лиц',N'Просрочен',CONVERT(date,'2026-04-25'),101400.00),
(N'770600600605',N'Налог на доходы физических лиц',N'Оплачен',CONVERT(date,'2026-04-27'),149500.00),
(N'7702002002',N'Налог на прибыль организаций',N'Оплачен',CONVERT(date,'2026-04-18'),370000.00),
(N'7703003003',N'Налог на прибыль организаций',N'Ожидает оплаты',CONVERT(date,'2026-04-23'),528000.00),
(N'7704004004',N'Налог на прибыль организаций',N'Оплачен',CONVERT(date,'2026-04-29'),264000.00),
(N'7705005005',N'Налог на прибыль организаций',N'Просрочен',CONVERT(date,'2026-05-03'),638000.00),
(N'7706006006',N'Налог на прибыль организаций',N'Оплачен',CONVERT(date,'2026-05-08'),194000.00),
(N'7702002002',N'Налог на имущество',N'Ожидает оплаты',CONVERT(date,'2026-05-12'),90200.00),
(N'7704004004',N'Налог на имущество',N'Оплачен',CONVERT(date,'2026-05-15'),62700.00)
) v(TaxNumber,TypeName,PaymentStatus,PaymentDate,Amount)
INNER JOIN dbo.Taxpayers t ON t.TaxNumber=v.TaxNumber
INNER JOIN dbo.TaxTypes tt ON tt.TypeName=v.TypeName
INNER JOIN dbo.Declarations d ON d.TaxpayerId=t.TaxpayerId AND d.TaxTypeId=tt.TaxTypeId AND d.TaxYear=2025
WHERE NOT EXISTS (SELECT 1 FROM dbo.Payments p WHERE p.DeclarationId=d.DeclarationId);
GO

/* История проверок для разных категорий налогоплательщиков. */
INSERT dbo.Inspections(TaxpayerId,StartedOn,CompletedOn,InspectionStatus,Result)
SELECT t.TaxpayerId,v.StartedOn,v.CompletedOn,v.InspectionStatus,v.Result
FROM (VALUES
(N'770200200201',CONVERT(date,'2026-05-02'),CONVERT(date,'2026-05-12'),N'Завершена',N'Документы представлены полностью, нарушений не выявлено.'),
(N'770300300302',CONVERT(date,'2026-05-06'),CONVERT(date,'1900-01-01'),N'В работе',N'Ожидается подтверждение заявленных расходов.'),
(N'770500500504',CONVERT(date,'2026-05-09'),CONVERT(date,'2026-05-19'),N'Завершена',N'Обнаружено расхождение в сумме дохода.'),
(N'770600600605',CONVERT(date,'2026-05-14'),CONVERT(date,'2026-05-22'),N'Завершена',N'Данные декларации подтверждены.'),
(N'7702002002',CONVERT(date,'2026-05-03'),CONVERT(date,'2026-05-24'),N'Завершена',N'Проверка бухгалтерской отчетности завершена.'),
(N'7703003003',CONVERT(date,'2026-05-11'),CONVERT(date,'1900-01-01'),N'В работе',N'Запрошены первичные документы и договоры.'),
(N'7705005005',CONVERT(date,'2026-05-17'),CONVERT(date,'1900-01-01'),N'В работе',N'Проводится сверка платежных поручений.'),
(N'7707007007',CONVERT(date,'2026-05-20'),CONVERT(date,'2026-05-29'),N'Завершена',N'Нарушений не выявлено.')
) v(TaxNumber,StartedOn,CompletedOn,InspectionStatus,Result)
INNER JOIN dbo.Taxpayers t ON t.TaxNumber=v.TaxNumber
WHERE NOT EXISTS (
 SELECT 1 FROM dbo.Inspections i
 WHERE i.TaxpayerId=t.TaxpayerId AND i.StartedOn=v.StartedOn
);
GO


/* Гарантируем минимум 5 строк в справочниках, аккаунтах и заметках.
   Вставки идемпотентны: повторный запуск не создаёт дубликаты. */
INSERT dbo.TaxTypes(TypeName,RatePercent,Description)
SELECT v.TypeName,v.RatePercent,v.Description
FROM (VALUES
(N'Транспортный налог',1.50,N'Налог на зарегистрированные транспортные средства'),
(N'Земельный налог',1.50,N'Налог на земельные участки')
) v(TypeName,RatePercent,Description)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TaxTypes tt WHERE tt.TypeName=v.TypeName);
GO

INSERT dbo.Accounts(Login,PasswordHash,DisplayName,RoleName)
SELECT v.Login,CONVERT(varchar(64),HASHBYTES('SHA2_256',v.PlainPassword),2),v.DisplayName,v.RoleName
FROM (VALUES
(N'inspector1',N'demo123',N'Анна Петрова',N'Инспектор'),
(N'inspector2',N'demo123',N'Павел Сидоров',N'Инспектор'),
(N'inspector3',N'demo123',N'Мария Кузнецова',N'Инспектор'),
(N'admin2',N'demo123',N'Дмитрий Смирнов',N'Администратор')
) v(Login,PlainPassword,DisplayName,RoleName)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Accounts a WHERE a.Login=v.Login);
GO

INSERT dbo.Notes(Login,Title,NoteText,CreatedAt,DueDate)
SELECT v.Login,v.Title,v.NoteText,v.CreatedAt,v.DueDate
FROM (VALUES
(N'admin',N'Сверить поступившие платежи',N'Сопоставить платежные поручения с декларациями за 2025 год.',CONVERT(datetime2,'2026-06-02T10:00:00'),CONVERT(date,'2026-06-12')),
(N'inspector1',N'Проверка ООО Вектор',N'Проверить документы по налогу на прибыль и запросить недостающие сведения.',CONVERT(datetime2,'2026-06-03T11:30:00'),CONVERT(date,'2026-06-14')),
(N'inspector2',N'Уточнить декларацию',N'Связаться с налогоплательщиком для уточнения суммы дохода.',CONVERT(datetime2,'2026-06-04T09:15:00'),CONVERT(date,'2026-06-16')),
(N'inspector3',N'Подготовить отчет',N'Сформировать сводку по завершенным и текущим проверкам.',CONVERT(datetime2,'2026-06-05T14:00:00'),CONVERT(date,'2026-06-18'))
) v(Login,Title,NoteText,CreatedAt,DueDate)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Notes n WHERE n.Login=v.Login AND n.Title=v.Title);
GO

/* Контроль: после выполнения в каждой таблице должно быть не меньше 5 строк. */
SELECT N'Taxpayers' AS TableName, COUNT(*) AS RowCount FROM dbo.Taxpayers
UNION ALL SELECT N'TaxTypes', COUNT(*) FROM dbo.TaxTypes
UNION ALL SELECT N'Declarations', COUNT(*) FROM dbo.Declarations
UNION ALL SELECT N'Payments', COUNT(*) FROM dbo.Payments
UNION ALL SELECT N'Inspections', COUNT(*) FROM dbo.Inspections
UNION ALL SELECT N'Accounts', COUNT(*) FROM dbo.Accounts
UNION ALL SELECT N'Notes', COUNT(*) FROM dbo.Notes;
GO
