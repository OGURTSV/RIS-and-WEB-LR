BEGIN;

CREATE TABLE IF NOT EXISTS roles (
    code varchar(20) PRIMARY KEY,
    name varchar(80) NOT NULL
);

CREATE TABLE IF NOT EXISTS statuses (
    code varchar(20) PRIMARY KEY,
    name varchar(80) NOT NULL
);

-- При обновлении существующей базы коды нужны до проверки внешних ключей.
INSERT INTO roles (code, name) VALUES
    ('Analyst', 'Аналитик ИБ'),
    ('Coordinator', 'Координатор'),
    ('SysAdmin', 'Системный администратор')
ON CONFLICT (code) DO NOTHING;

INSERT INTO statuses (code, name) VALUES
    ('New', 'Зарегистрирована'),
    ('InProgress', 'В работе'),
    ('Closed', 'Риск устранён'),
    ('Cancelled', 'Отменена')
ON CONFLICT (code) DO NOTHING;

CREATE TABLE IF NOT EXISTS service_accounts (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    sam_account_name varchar(64) NOT NULL UNIQUE,
    owner_name varchar(150),
    related_systems varchar(300),
    is_privileged boolean NOT NULL,
    password_never_expires boolean NOT NULL,
    is_gmsa_compatible boolean NOT NULL,
    is_enabled boolean NOT NULL
);

ALTER TABLE service_accounts
    ADD COLUMN IF NOT EXISTS password_changed_at timestamptz,
    ADD COLUMN IF NOT EXISTS last_logon_at timestamptz,
    ADD COLUMN IF NOT EXISTS has_spn boolean,
    ADD COLUMN IF NOT EXISTS has_unconstrained_delegation boolean;

CREATE TABLE IF NOT EXISTS users (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    login varchar(50) NOT NULL UNIQUE,
    full_name varchar(150) NOT NULL,
    role varchar(20) NOT NULL REFERENCES roles (code),
    password_hash varchar NOT NULL
);

CREATE TABLE IF NOT EXISTS risk_tasks (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    number varchar(20) NOT NULL UNIQUE,
    title varchar(80) NOT NULL,
    description varchar(500) NOT NULL,
    status varchar(20) NOT NULL DEFAULT 'New' REFERENCES statuses (code),
    service_account_id integer NOT NULL REFERENCES service_accounts (id),
    created_by_user_id integer NOT NULL REFERENCES users (id),
    assignee_user_id integer REFERENCES users (id),
    due_date date,
    result varchar(1000),
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT risk_tasks_title_check CHECK (char_length(btrim(title)) BETWEEN 5 AND 80),
    CONSTRAINT risk_tasks_description_check CHECK (char_length(btrim(description)) BETWEEN 10 AND 500),
    CONSTRAINT risk_tasks_assignee_check
        CHECK (assignee_user_id IS DISTINCT FROM created_by_user_id),
    CONSTRAINT risk_tasks_in_progress_assignee_check
        CHECK (status <> 'InProgress' OR assignee_user_id IS NOT NULL),
    CONSTRAINT risk_tasks_closed_result_check
        CHECK (status <> 'Closed' OR NULLIF(btrim(result), '') IS NOT NULL)
);

-- CREATE TABLE IF NOT EXISTS пропускает таблицы из исходной схемы ЛР9.
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint
                   WHERE conrelid = 'users'::regclass AND conname = 'users_role_fkey') THEN
        ALTER TABLE users ADD CONSTRAINT users_role_fkey FOREIGN KEY (role) REFERENCES roles (code);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint
                   WHERE conrelid = 'risk_tasks'::regclass AND conname = 'risk_tasks_status_fkey') THEN
        ALTER TABLE risk_tasks ADD CONSTRAINT risk_tasks_status_fkey FOREIGN KEY (status) REFERENCES statuses (code);
    END IF;
END $$;

ALTER TABLE users DROP CONSTRAINT IF EXISTS users_role_check;
ALTER TABLE risk_tasks DROP CONSTRAINT IF EXISTS risk_tasks_status_check;

CREATE TABLE IF NOT EXISTS task_history (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    task_id integer NOT NULL REFERENCES risk_tasks (id),
    changed_by_user_id integer NOT NULL REFERENCES users (id),
    action varchar(20) NOT NULL,
    old_value varchar(50),
    new_value varchar(50),
    changed_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT task_history_action_check
        CHECK (action IN ('Created', 'Assigned', 'StatusChanged'))
);

-- Ускоряет отбор задач по статусу в первом запросе queries.sql.
CREATE INDEX IF NOT EXISTS risk_tasks_status_idx ON risk_tasks (status);

-- Ускоряет поиск задач для конкретной учётки по service_account_id.
CREATE INDEX IF NOT EXISTS risk_tasks_service_account_id_idx ON risk_tasks (service_account_id);

COMMIT;
