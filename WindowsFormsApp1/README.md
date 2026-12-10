# Налоговая инспекция

WinForms-приложение, SQL Server база, API заметок и запросы Postman по демо-экзаменационному гайду.

## Состав
- `TaxOfficeWinForms` — приложение WinForms на .NET Framework 4.8.
- `Database/TaxOfficeDB.sql` — создание базы `TaxOfficeDB`, семь связанных таблиц, демо-данные и запросы.
- `TaxOfficeApi` — ASP.NET API на .NET 10 для заметок.
- `nuget-local` — Microsoft.Data.SqlClient 8.0.0 и локальные зависимости из прежнего набора.
- `Postman` — коллекция проверок API.
- `Docs/TaxOfficeDB_ER_Diagram.pdf` — упрощенная ER-диаграмма.

## Запуск WinForms-приложения (основное окно)

1. Открой именно `TaxOffice.sln` в этой папке (`WindowsFormsApp1/TaxOffice.sln`). Это классический формат решения Visual Studio; `TaxOffice.slnx` оставлен для новых версий VS.
2. Установи workload **.NET desktop development** и **.NET Framework 4.8 Developer Pack** через Visual Studio Installer.
3. В Solution Explorer нажми правой кнопкой на `TaxOfficeWinForms` → **Set as Startup Project**.
4. Выбери конфигурацию Debug и нажми F5.
5. Для входа сначала выполни SQL-скрипт из `Database/TaxOfficeDB.sql` в SSMS и проверь строку подключения в `TaxOfficeWinForms/App.config`.

Не запускай `TaxOfficeApi`, если нужно открыть именно графическое приложение WinForms.

## Запуск API отдельно

1. Установи .NET 10 SDK.
2. Из папки `WindowsFormsApp1` выполни:
   `dotnet restore TaxOfficeApi/TaxOfficeApi.csproj --source nuget-local`
3. Затем:
   `dotnet run --project TaxOfficeApi/TaxOfficeApi.csproj --launch-profile TaxOfficeApi`
4. API будет доступен по адресу `http://localhost:5000`. Профиль не открывает браузер автоматически.

## База данных

1. В SSMS открой `Database/TaxOfficeDB.sql` и выполни скрипт. Создается администратор `admin`, пароль `admin123`; смени его перед реальным использованием.
2. Если SQL Server не использует имя `.` или Windows-аутентификация отличается, поправь `Data Source` в `TaxOfficeWinForms/App.config` и `TaxOfficeApi/appsettings.json`.

Импортируй коллекцию `Postman/TaxOfficeNotes.postman_collection.json` для проверки API. Проверка HTTP 500 рассчитана на отключенную/недоступную БД.

В WinForms используется обычный нейтральный интерфейс без декоративного оформления. CAPTCHA проверяется сдвигом фрагмента изображения к пустому слоту.
