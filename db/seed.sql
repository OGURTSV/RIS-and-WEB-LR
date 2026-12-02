BEGIN;

INSERT INTO service_accounts (
    sam_account_name, owner_name, related_systems, is_privileged,
    password_never_expires, is_gmsa_compatible, is_enabled
)
VALUES
    ('svc_sql_1c', 'Смирнов П. А.', '1С, СУБД бухгалтерии', false, false, true, true),
    ('svc_web', 'Кузнецова Е. В.', 'Корпоративный портал', false, true, true, true),
    ('svc_backup', NULL, 'Система резервного копирования', true, true, true, true)
ON CONFLICT (sam_account_name) DO NOTHING;

-- Учебные хэши ASP.NET Identity. Для каждого использован случайный пароль, который не сохранён.
INSERT INTO users (login, full_name, role, password_hash)
VALUES
    ('morozov', 'Морозов Д. А.', 'Coordinator',
     'AQAAAAIAAYagAAAAEK0DM4UXjx5OFdm+8tf9fBfXEHeOej1SJbT0wUrred2fJXG9DeEgAaFr8hzIKc1/LA=='),
    ('ivanova', 'Иванова А. С.', 'Analyst',
     'AQAAAAIAAYagAAAAEGbaVeFInBsUoq/+O27JYd/A9JhuI4cvlW0TZ4KOkL1EgERDpEJ0Hx2Xfz2lIUBlKg=='),
    ('sokolova', 'Соколова М. Н.', 'Analyst',
     'AQAAAAIAAYagAAAAEGNDgrNTZa7r4GEVDmfOvTqAd2FJibxRktBYaj5CDBsRyfn3aZ60d27Yf+5R8cxoeA=='),
    ('volkov', 'Волков С. Е.', 'SysAdmin',
     'AQAAAAIAAYagAAAAEFQEFh/U0QGimkoHodcnjydgyKD5c/wN2zmrCvy6/Mz/jM/rLoAEGIUIraCHx3a1Bg=='),
    ('petrov', 'Петров И. В.', 'SysAdmin',
     'AQAAAAIAAYagAAAAELQOxHWKftEJdUm7j6hjr/onhR3la6OI63pRbrXNoN0YERLXs6EO+nHqvhn87oa8Vg==')
ON CONFLICT (login) DO NOTHING;

-- Ссылки разрешаются по уникальным логинам, поэтому числовые ID назначает PostgreSQL.
WITH demo_tasks (
    number, title, description, status, account_login, author_login,
    assignee_login, due_date, result, created_at, updated_at
) AS (
    VALUES
        ('SAR-2026-0001', 'Назначить владельца svc_backup',
         'Уточнить ответственного за резервное копирование и записать его в справочник.',
         'New', 'svc_backup', 'ivanova', NULL, NULL, NULL,
         TIMESTAMPTZ '2026-11-20 09:00:00+03', TIMESTAMPTZ '2026-11-20 09:00:00+03'),
        ('SAR-2026-0002', 'Проверить привилегии svc_backup',
         'Сверить текущие разрешения с требованиями системы резервного копирования.',
         'InProgress', 'svc_backup', 'ivanova', 'petrov', DATE '2026-12-10', NULL,
         TIMESTAMPTZ '2026-11-20 10:00:00+03', TIMESTAMPTZ '2026-11-24 10:00:00+03'),
        ('SAR-2026-0003', 'Уточнить владельца svc_web',
         'Сверить сведения о владельце портала и подтвердить ответственного за сервисную учётку.',
         'Closed', 'svc_web', 'sokolova', 'volkov', DATE '2026-11-27',
         'Подтверждено, что за учётку отвечает Кузнецова Е. В.',
         TIMESTAMPTZ '2026-11-21 09:00:00+03', TIMESTAMPTZ '2026-11-26 13:00:00+03'),
        ('SAR-2026-0004', 'Проверить доступ svc_sql_1c',
         'Проверить заявку о доступе к СУБД и удалить лишние разрешения при подтверждении.',
         'Cancelled', 'svc_sql_1c', 'sokolova', NULL, NULL, NULL,
         TIMESTAMPTZ '2026-11-22 09:00:00+03', TIMESTAMPTZ '2026-11-22 16:00:00+03'),
        ('SAR-2026-0005', 'Рассмотреть переход svc_backup на gMSA',
         'Проверить совместимость системы резервного копирования с управляемой учёткой.',
         'New', 'svc_backup', 'ivanova', NULL, NULL, NULL,
         TIMESTAMPTZ '2026-11-23 09:00:00+03', TIMESTAMPTZ '2026-11-23 09:00:00+03')
)
INSERT INTO risk_tasks (
    number, title, description, status, service_account_id, created_by_user_id,
    assignee_user_id, due_date, result, created_at, updated_at
)
SELECT t.number, t.title, t.description, t.status, account.id, author.id,
       assignee.id, t.due_date, t.result, t.created_at, t.updated_at
FROM demo_tasks AS t
JOIN service_accounts AS account ON account.sam_account_name = t.account_login
JOIN users AS author ON author.login = t.author_login
LEFT JOIN users AS assignee ON assignee.login = t.assignee_login
ON CONFLICT (number) DO NOTHING;

COMMIT;
