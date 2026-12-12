# CineNote

![CI](https://github.com/Clxvr/NewCineNote/actions/workflows/ci.yml/badge.svg)

CineNote — веб-приложение для сценаристов и режиссёров: разработка кинопроекта от логлайна
до готового сценария в PDF. Приложение ведёт проект по этапам: концепция, сцены, персонажи,
план съёмок и чистовой сценарий.

## Возможности

- **Проекты**: карточки фильмов, жанр, логлайн до 250 символов, синопсис с редактором.
- **Сцены и таймлайн**: автонумерация, драматургические акты, статусы сцен, группировка
  по актам и локациям, перетаскивание карточек, вставка после выбранной сцены, дублирование
  с переносом персонажей и реквизита, поиск и фильтрация.
- **Персонажи**: анкеты, привязка к сценам, матрица занятости с процентом участия.
- **Сценарий и PDF**: сценарные блоки в киноформате, экспорт в PDF и печать сцены.
- **Хронометраж**: расчёт экранного времени и объёма по нормативам 150 слов в минуту
  и 250 слов на страницу, прогресс готовности проекта.
- **Совместная работа**: доступ к проекту по email с ролями «Редактор» и «Читатель».
- **Администрирование**: роль администратора, список пользователей, тикеты обратной связи.
- **Интерфейс**: светлая и тёмная темы, адаптивная вёрстка для телефона.
- **Обработка ошибок**: ErrorBoundary с возможностью повторить загрузку раздела.

## Стек

| Часть | Технологии |
| --- | --- |
| Приложение | C#, ASP.NET Core 8, Blazor Server (Razor Components) |
| Данные | Entity Framework Core 8, Microsoft SQL Server (LocalDB) |
| Документы | QuestPDF, HTML-редактор Quill |
| Аккаунты | BCrypt для паролей, MailKit для писем подтверждения |
| Тесты | xUnit, Microsoft.EntityFrameworkCore.Sqlite (база в памяти) |
| CI | GitHub Actions: сборка, тесты, публикация артефакта |

## Структура репозитория

```
CineNote/            приложение (Components, Models, Services, Data, Migrations)
CineNote.Tests/      модульные тесты xUnit
.github/workflows/   ci.yml - сборка и тесты на каждый push
ОБПРОЕКТЕ/           проектная документация и отчёты по практике
```

## Запуск

Требования: .NET 8 SDK, SQL Server LocalDB, PowerShell.

```powershell
git clone https://github.com/Clxvr/NewCineNote.git
cd NewCineNote
dotnet restore
```

Строка подключения задаётся в `CineNote/appsettings.json` (`ConnectionStrings:DefaultConnection`):

```json
"Server=(localdb)\\mssqllocaldb;Database=CineNoteDb;Trusted_Connection=True;MultipleActiveResultSets=true"
```

Создание или обновление схемы базы данных:

```powershell
dotnet ef database update --project CineNote
```

Запуск приложения:

```powershell
dotnet run --project CineNote
```

Адрес: http://localhost:5144

Регистрация нового пользователя отправляет письмо с кодом подтверждения через SMTP,
настройки которого находятся в разделе `EmailSettings` файла `appsettings.json`.

## Тесты

```powershell
dotnet test CineNote.sln
```

Сорок два модульных теста проверяют хронометраж, роли пользователей и порядок сцен.
Для тестов поднимается SQLite в памяти, SQL Server не требуется.

## Непрерывная интеграция

Файл `.github/workflows/ci.yml` запускается при push и pull request в ветку `main`,
а также вручную. Шаги: восстановление пакетов, сборка в конфигурации Release, прогон
тестов с отчётом `.trx` и публикация артефактов. Для ветки `main` дополнительно
собирается пакет приложения `cinenote-app`.
