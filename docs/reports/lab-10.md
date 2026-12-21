# ЛР10. EF Core и PostgreSQL

Курс: Б1.В.ДЭ.01.02.02 · КГЭУ · семестр 1 · 2026/2027

Студент: Огурцов Егор Алексеевич · Группа: ТРИС-3-23

## Хранение данных

ASP.NET Core использует EF Core 9 с провайдером Npgsql. `AppDbContext` читает задачи, пользователей и сервисные учётки из PostgreSQL. Новый `id` выдаёт PostgreSQL. Сервер присваивает номер на основе этого `id` в той же транзакции. Два отдельных `PATCH` сохраняют назначение и статус. Если запросы одновременно меняют одну задачу, EF проверяет версию строки и устаревший запрос получает `409`.

Строку подключения сервер читает по ключу `ConnectionStrings:Default`. Для локального запуска используется User Secrets или переменная `ConnectionStrings__Default`. [Команды для локального запуска](../../README.md#запуск-сервера-aspnet-core).

## Сопоставление с ЛР9

| Поле C# | Столбец PostgreSQL | Смысл |
|---|---|---|
| `RiskTask.Id` | `risk_tasks.id` | PK, IDENTITY |
| `RiskTask.ServiceAccountId` | `risk_tasks.service_account_id` | Обязательный FK на `service_accounts.id` |
| `RiskTask.CreatedByUserId` | `risk_tasks.created_by_user_id` | Обязательный FK на `users.id` |
| `RiskTask.AssigneeUserId` | `risk_tasks.assignee_user_id` | FK на `users.id`, допускает NULL |
| `RiskTask.CreatedAt` | `risk_tasks.created_at` | `timestamptz` |
| `RiskTask.UpdatedAt` | `risk_tasks.updated_at` | `timestamptz` |
| `RiskTask.Status` | `risk_tasks.status` | FK на `statuses.code` |
| `User.Role` | `users.role` | FK на `roles.code` |

Миграция `20261203143703_InitialCreate` создаёт `service_accounts`, `users`, `risk_tasks` и `task_history`. Уникальность логинов и номеров EF задаёт уникальными индексами. При доработке [SQL-схемы ЛР9](../../db/schema.sql) добавлена миграция `AddRoleAndStatusLookups`. Она заполняет справочники и связывает существующие коды ролей и статусов с их первичными ключами.

## Проверка миграции

Использованы .NET SDK 9.0.306, EF Core 9.0.23 и PostgreSQL 17.4. Миграция применена через `dotnet ef database update --project backend` в отдельной учебной базе `risk_tasks_lab10`. В `__EFMigrationsHistory` появилась одна запись `20261203143703_InitialCreate`. Повторный запуск подтвердил, что база актуальна. `dotnet ef migrations has-pending-model-changes --project backend` подтвердил соответствие снимка модели. После миграции выполнены `db/seed.sql` и `db/queries.sql`.

## API и перезапуск

API запущен на `http://localhost:5000`. Запросы из коллекции выполнены по порядку. После создания API перезапущен при работающем PostgreSQL.

| Момент | HTTP | `id` | `number` | `title` | `status` |
|---|---:|---:|---|---|---|
| `POST /api/tasks` | 201 | 6 | SAR-2026-0006 | Бессрочный пароль у svc_backup | New |
| `GET /api/tasks/6` после перезапуска | 200 | 6 | SAR-2026-0006 | Бессрочный пароль у svc_backup | New |
| `GET /api/tasks/6` после назначения, закрытия и повторного перезапуска | 200 | 6 | SAR-2026-0006 | Бессрочный пароль у svc_backup | Closed |

При попытке перевести новую задачу в работу без исполнителя API вернул `409`. После назначения пользователя 5 статус остался `New`. Следующие запросы перевели задачу в `InProgress` и `Closed`. После второго перезапуска у задачи остались исполнитель 5 и результат закрытия.

```sql
SELECT id, number, title, status, assignee_user_id
FROM risk_tasks
WHERE id = 6;
```

PostgreSQL вернул одну строку с номером `SAR-2026-0006`, статусом `Closed` и исполнителем `5`. Короткий заголовок по-прежнему дал `400`, отсутствующий id — `404`, попытка повторно взять закрытую задачу в работу — `409`.
