# ИС «Учёт и оценка рисков сервисных учётных записей AD»

Курс Б1.В.ДЭ.01.02.02 · КГЭУ · семестр 1 · 2026/2027

## О проекте

Веб-система для инвентаризации сервисных учётных записей Active Directory, оценки связанных с ними рисков информационной безопасности и контроля устранения выявленных нарушений. Система ведёт единый реестр сервисных учётных записей, автоматически рассчитывает балл и уровень риска учётной записи по семи факторам с весами, определёнными методом Саати и формирует задачи для системных администраторов с полным жизненным циклом: создание → назначение → выполнение → закрытие.

## Студент

- **ФИО:** Огурцов Егор Алексеевич
- **Группа:** ТРИС-3-23
- **Тема:** Разработка системы инвентаризации и оценки рисков сервисных учётных записей в среде Active Directory (своя тема)
- **Организация:** Отдел информационной безопасности ООО «Софт решения» (учебный контур)
- **Статус темы:** на проверке (заявка: docs/project-proposal.md)
- **Стек:** Vue 3 + ASP.NET Core + PostgreSQL

## Развёртывание стенда (ЛР12)

Проверено с Node.js 22.20, Vue 3.5, Vite 8.3, .NET SDK 9.0, EF Core 9.0 и PostgreSQL 17.4. На чистом рабочем месте сначала запустите PostgreSQL, затем выполните разделы ниже по порядку. Для существующей базы с настроенными локальным подключением и учебными паролями достаточно снова запустить API и Vue.

| Узел | Адрес |
|---|---|
| Vue | `http://localhost:5173` |
| API и Swagger | `http://localhost:5000`, `http://localhost:5000/swagger` |
| PostgreSQL | `localhost:5432`, база `risk_tasks_lab10` |

## Запуск сервера (ASP.NET Core)

### Первый запуск с PostgreSQL (ЛР10)

Команды выполняются из корня репозитория в Git Bash. На Windows со стандартной установкой PostgreSQL 17 добавьте в PATH папку клиента:

```bash
export PATH="/c/Program Files/PostgreSQL/17/bin:$PATH"
```

Возьмите строку `ConnectionStrings:Default` из шаблона и замените `{PUT_YOUR_PASSWORD_HERE}` на локальный пароль PostgreSQL. User Secrets хранит строку вне репозитория. Выполните `read`, вставьте строку в скрытый ввод и нажмите Enter. [Шаблон строки подключения](backend/appsettings.Development.json.example).

```bash
read -rs -p 'Строка подключения PostgreSQL: ' ris_pg_connection
```

```bash
printf '\n'
dotnet user-secrets set "ConnectionStrings:Default" "$ris_pg_connection" --project backend
unset ris_pg_connection
dotnet restore backend
dotnet tool restore
dotnet ef database update --project backend
psql -X -v ON_ERROR_STOP=1 -h localhost -U postgres -d risk_tasks_lab10 -f db/seed.sql
```

Первый `database update` создаёт базу и применяет миграции. Для базы `risk_tasks_lab10` схема управляется EF Core. Команда `seed.sql` добавляет учебные справочники, пользователей и задачи. База `risk_tasks_lab09` используется отдельно для прогона SQL-файлов ЛР9.

### Обновление базы для модели риска

Для обновления уже настроенного стенда остановите API и выполните команды из корня репозитория. Если учебные данные модели риска уже загружены, достаточно `dotnet ef database update --project backend`. Миграция `AddRoleAndStatusLookups` заполнит справочники и создаст внешние ключи `users.role → roles.code` и `risk_tasks.status → statuses.code`. После обновления запустите API снова.

```bash
export PATH="/c/Program Files/PostgreSQL/17/bin:$PATH"
dotnet ef database update --project backend
psql -X -v ON_ERROR_STOP=1 -h localhost -U postgres -d risk_tasks_lab10 -f db/seed.sql
```

Миграция добавляет четыре поля к справочнику. `seed.sql` заполняет их для исходных учебных учёток. Существующие задачи и пароли сохраняются. После входа как `ivanova` откройте «Создать задачу», выберите учётку и разверните «Расчёт по факторам». Формулы, матрица Саати и примеры приведены в [описании модели риска](docs/risk-model.md).

### Вход и учебные пользователи (ЛР11)

После миграции и `seed.sql` один раз задайте локальный учебный пароль длиной 12–128 символов. Выполните `read`, введите пароль и нажмите Enter.

```bash
read -rs -p 'Учебный пароль ЛР11: ' ris_demo_password
```

```bash
printf '\n'
Lab11__DemoPassword="$ris_demo_password" dotnet run --project backend -- --seed-lab11-passwords
unset ris_demo_password
```

Команда работает в `Development` и записывает в PostgreSQL отдельный хэш ASP.NET Core Identity для каждого логина. Для входа используется введённый учебный пароль.

| Логины | Роль |
|---|---|
| `ivanova`, `sokolova` | Аналитик ИБ |
| `morozov` | Координатор |
| `petrov`, `volkov` | Системный администратор |

### Запуск API

```bash
dotnet run --project backend
```

Дождитесь `Now listening on: http://localhost:5000`. `GET /info` для ЛР12 возвращает версию `0.12.0`. ASP.NET Core выдаёт `HttpOnly` cookie на два часа. В Swagger для защищённых запросов сначала выполните `POST /api/auth/login`.

## Запуск клиента (Vue)

Во втором терминале из корня проекта выполните:

```bash
cd frontend
test -f .env || cp .env.example .env
npm ci
npm run dev
```

Откройте `http://localhost:5173`. Если этот адрес не открывается, используйте `http://127.0.0.1:5173`. В обоих случаях запросы Vue идут прямо на порт API `5000`. Клиент использует `VITE_API_BASE_URL`, отправляет cookie через `credentials: 'include'` и выбирает тот же loopback-хост, что у страницы. ASP.NET Core разрешает два указанных origin в `backend/appsettings.Development.json`. После изменения `.env` перезапустите Vite. Учебная заглушка ЛР6 доступна в истории проекта, а текущий клиент использует API.

### Быстрая проверка стенда

Войдите как `ivanova` и создайте задачу. Выйдите, войдите как `morozov` и назначьте Петрова со сроком из карточки. Войдите как `petrov`, откройте задачу по её номеру и нажмите «Взять в работу». Проверьте один и тот же ID в карточке, ответах Network и таблице `risk_tasks`. [Пошаговая приёмка](docs/acceptance-check.md) · [Известные ограничения](docs/known-defects.md).

## Маршруты API

Главный объект — **задача по устранению риска** (`RiskTask`), ресурс `/api/tasks`. Имена полей — из [docs/data-model.md](docs/data-model.md), подробный контракт — [docs/api-contract.md](docs/api-contract.md).

| Метод и путь | Тело | Успех | Отказы |
|---|---|---|---|
| `GET /api/tasks` | — | `200`, список по роли | `401` |
| `GET /api/tasks/{id}` | — | `200` | `401`, `403`, `404` |
| `POST /api/tasks` | `title` (5–80), `serviceAccountId` (> 0, есть в справочнике), `description` (10–500) | `201`, `id`, `number`, `status: "New"` | `400`, `401`, `403` |
| `PATCH /api/tasks/{id}/assignee` | `assigneeUserId`, `dueDate` (необязательно) | `200`, статус не меняется | `400`, `401`, `403`, `404`, `409` |
| `PATCH /api/tasks/{id}/status` | `status`, `result` (для `Closed`) | `200`, исполнитель не меняется | `400`, `401`, `403`, `404`, `409` |
| `GET /api/service-accounts` | — | `200`, учётки с `riskScore`, `riskLevel`, `riskFactors` и `riskBreakdown` | `401` |

- Статусы: `New`, `InProgress`, `Closed`, `Cancelled`. Переходы и условия доступа приведены в [матрице ролей](docs/role-matrix.md). Для входа используется cookie, а для закрытия нужен `result`.
- Исполнитель — только пользователь с ролью `SysAdmin` (например, Волков С. Е. или Петров И. В.; текущие id возвращает `GET /api/users?role=SysAdmin`) и только у задачи в статусе `New`; иначе `409`.
- `id`, `number`, `status` и автора задаёт сервер: если клиент их пришлёт, они игнорируются. Автор определяется по текущей сессии аналитика.
- Удаления (`DELETE`) нет: задача отменяется статусом `Cancelled`.
- Неожиданный сбой → `500` с общим сообщением, без подробностей; причина пишется одной строкой в лог сервера.

## Учебная база PostgreSQL (ЛР9)

Нужен запущенный PostgreSQL и доступные в терминале `createdb` и `psql`. Если PostgreSQL 17 установлен в стандартную папку Windows, добавьте его в PATH текущего окна Git Bash:

```bash
export PATH="/c/Program Files/PostgreSQL/17/bin:$PATH"
```

Из корня репозитория выполните команды ниже. При необходимости замените `postgres` своим локальным пользователем PostgreSQL. Пароль вводится в терминале по запросу.

```bash
createdb -h localhost -U postgres -E UTF8 risk_tasks_lab09
psql -X -v ON_ERROR_STOP=1 -h localhost -U postgres -d risk_tasks_lab09 -f db/schema.sql
psql -X -v ON_ERROR_STOP=1 -h localhost -U postgres -d risk_tasks_lab09 -f db/seed.sql
psql -X -v ON_ERROR_STOP=1 -h localhost -U postgres -d risk_tasks_lab09 -f db/queries.sql
```

`createdb` выполняется один раз. Повторные запуски схемы сохраняют существующие таблицы, а повторное заполнение пропускает строки с уже существующими логинами и номерами задач. Чтобы проверить создание с нуля, создайте ещё одну учебную БД с отдельным именем и используйте её в аргументе `-d`.

В pgAdmin создайте `risk_tasks_lab09`, откройте для неё Query Tool и выполните те же три файла по порядку. Для просмотра результатов запускайте каждый запрос из `queries.sql` отдельно.

## Документы

### ЛР1. Анализ и требования

- [docs/project-proposal.md](docs/project-proposal.md) — заявка на тему
- [docs/lab-01-requirements.md](docs/lab-01-requirements.md) — требования (ТЗ)

### ЛР2. Архитектура и модель данных

- [docs/architecture.md](docs/architecture.md) — схема из трёх узлов: Vue `:5173` → ASP.NET Core `:5000` → PostgreSQL `:5432`
- [docs/data-model.md](docs/data-model.md) — словарь проекта, сущности, ER-диаграмма, проверка 3НФ
- [docs/api-contract.md](docs/api-contract.md) — таблица API, статусы и переходы, примеры JSON
- [docs/requirements-matrix.md](docs/requirements-matrix.md) — критерий ЛР1 → поле → запрос

### ЛР3. Каркас Vue и три экрана

- [frontend/](frontend/) — проект Vue 3 + Vite (JavaScript): экраны «Задачи», «Создать задачу», «Вход»

### ЛР4. Компоненты и маршруты Vue

- [frontend/src/router.js](frontend/src/router.js) — маршруты `/`, `/new`, `/login`
- [frontend/src/App.vue](frontend/src/App.vue) — `AppHeader` снаружи `router-view`
- [frontend/src/components/](frontend/src/components/) — `AppHeader` (меню на `router-link`), `TaskTable` (таблица, данные через prop `items`)
- [frontend/src/pages/](frontend/src/pages/) — страницы `TaskList` и `TaskNew`; экран входа с ЛР11 находится в `views/LoginView.vue`
- [frontend/src/tasksStore.js](frontend/src/tasksStore.js) — единственный общий массив задач

### ЛР5. Форма и список в памяти

- [frontend/src/pages/TaskNew.vue](frontend/src/pages/TaskNew.vue) — форма на `v-model`, проверка полей, ошибки у полей, переход к списку
- `frontend/src/tasksStore.js` — `addItem`: новая задача со статусом `New` и уникальным `id` (в ЛР6 заменено на `createTask` из API-модуля)
- [docs/reports/lab-05.md](docs/reports/lab-05.md) — отчёт: три проверки (успех, отказ, память)

### ЛР6. Клиент API, mock и состояния интерфейса

- [frontend/src/api/tasks.js](frontend/src/api/tasks.js) — запросы списка и создания. В ЛР6 проверялись на заглушке, с ЛР11 работают через API.
- [frontend/src/api/mockTasks.js](frontend/src/api/mockTasks.js) — заглушка сервера с задержкой и учебными отказами
- [frontend/src/pages/TaskList.vue](frontend/src/pages/TaskList.vue) — состояния «загрузка / пусто / данные / ошибка»
- [frontend/src/pages/TaskNew.vue](frontend/src/pages/TaskNew.vue) — блокировка кнопки на время запроса, сообщения об отказах
- [frontend/.env.example](frontend/.env.example) — образец `.env` с адресом API
- [docs/reports/lab-06.md](docs/reports/lab-06.md) — отчёт: проверки состояний и отказов, Network

### ЛР7. Каркас ASP.NET Core Web API

- [backend/](backend/) — проект ASP.NET Core (`net9.0`), порт `5000`, Swagger
- [backend/Program.cs](backend/Program.cs) — регистрация сервисов (DI), Swagger, контроллеры
- [backend/Controllers/SystemController.cs](backend/Controllers/SystemController.cs) — `GET /health`, `GET /info`
- [backend/Services/](backend/Services/) — `IAppInfoService` и его реализация `AppInfoService`
- [backend/Models/AppInfo.cs](backend/Models/AppInfo.cs) — модель ответа `/info`; [backend/Data/](backend/Data/) — заготовка под хранение данных
- [docs/reports/lab-07.md](docs/reports/lab-07.md) — отчёт: проверки, чеклист «/health ≠ создание», DI
### ЛР8. REST: создание, чтение, назначение и статус

- [backend/Controllers/TasksController.cs](backend/Controllers/TasksController.cs) — `/api/tasks`: список, одна задача, создание, два отдельных `PATCH` (`/assignee`, `/status`)
- [backend/Controllers/ServiceAccountsController.cs](backend/Controllers/ServiceAccountsController.cs) — `GET /api/service-accounts` с уровнем риска
- [backend/Dtos/](backend/Dtos/) — что клиент присылает (`CreateTaskRequest`, `AssignTaskRequest`, `ChangeTaskStatusRequest`) и получает (`TaskResponse`, `ServiceAccountResponse`)
- [backend/Services/TaskService.cs](backend/Services/TaskService.cs) — правила процесса (переходы статусов, кого можно назначить)
- [backend/Services/RiskCalculator.cs](backend/Services/RiskCalculator.cs) — расчёт уровня риска учётной записи
- В ЛР8 задачи хранились в памяти. Начиная с ЛР10 данные сохраняются в PostgreSQL.
- [docs/api-collection/tasks.postman_collection.json](docs/api-collection/tasks.postman_collection.json) — коллекция запросов: `201`, `400`, `404`, `409`
- В ЛР8 клиент отправлял `PATCH` без идентификатора текущего пользователя, а с ЛР11 после `POST /api/auth/login` клиент передаёт cookie `RiskTasks.Session` в заголовке `Cookie`.
- [docs/reports/lab-08.md](docs/reports/lab-08.md) — отчёт: проверки, лог неожиданной ошибки

### ЛР9. PostgreSQL и SQL

- [db/schema.sql](db/schema.sql) — таблицы, ключи, ограничения и индексы.
- [db/seed.sql](db/seed.sql) — учебные учётки, пользователи и задачи всех четырёх статусов.
- [db/queries.sql](db/queries.sql) — фильтр с сортировкой, `JOIN` и `GROUP BY`.
- [docs/reports/lab-09.md](docs/reports/lab-09.md) — проверка внешних ключей ролей и статусов, ограничений и сохранения данных.

### ЛР10. EF Core и PostgreSQL

- [backend/Data/AppDbContext.cs](backend/Data/AppDbContext.cs) — модель EF Core, сопоставленная со схемой ЛР9.
- [backend/Migrations/](backend/Migrations/) — миграции схемы, модели риска и справочников, снимок модели.
- [docs/reports/lab-10.md](docs/reports/lab-10.md) — команды, проверка маршрутов и результат перезапуска API.

### ЛР11. Вход и права доступа

- [backend/Auth/](backend/Auth/) — текущий пользователь и локальное задание учебных паролей.
- [frontend/src/views/LoginView.vue](frontend/src/views/LoginView.vue) — экран входа.
- [docs/role-matrix.md](docs/role-matrix.md) — доступ к действиям по ролям.
- [docs/reports/lab-11.md](docs/reports/lab-11.md) — проверки API, паролей и экрана Vue.

### ЛР12. Сквозная сборка

- [Приёмочный сценарий](docs/acceptance-check.md) — три критерия ТЗ на одной записи.
- [Известные ограничения](docs/known-defects.md) — границы учебного стенда.
- [Отчёт ЛР12](docs/reports/lab-12.md) — связка карточки, Network, PostgreSQL и проверка после перезапуска.

### ЛР13. Предзащита

- [Сценарий на семь минут](docs/predefense-check.md) — порядок показа и запросы для проверки.
- [Пояснительная записка](docs/kursovaya-zapiska.md) — архитектура, оценка риска, реализация и проверка требований.
- [Отчёт ЛР13](docs/reports/lab-13.md) — результаты прогона на отдельной базе, отказы и перезапуск API.
