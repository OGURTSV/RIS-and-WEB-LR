BEGIN;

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
    role varchar(20) NOT NULL,
    password_hash varchar NOT NULL,
    CONSTRAINT users_role_check CHECK (role IN ('Analyst', 'Coordinator', 'SysAdmin'))
);

CREATE TABLE IF NOT EXISTS risk_tasks (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    number varchar(20) NOT NULL UNIQUE,
    title varchar(80) NOT NULL,
    description varchar(500) NOT NULL,
    status varchar(20) NOT NULL DEFAULT 'New',
    service_account_id integer NOT NULL REFERENCES service_accounts (id),
    created_by_user_id integer NOT NULL REFERENCES users (id),
    assignee_user_id integer REFERENCES users (id),
    due_date date,
    result varchar(1000),
    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT risk_tasks_status_check
        CHECK (status IN ('New', 'InProgress', 'Closed', 'Cancelled')),
    CONSTRAINT risk_tasks_title_check CHECK (char_length(btrim(title)) BETWEEN 5 AND 80),
    CONSTRAINT risk_tasks_description_check CHECK (char_length(btrim(description)) BETWEEN 10 AND 500),
    CONSTRAINT risk_tasks_assignee_check
        CHECK (assignee_user_id IS DISTINCT FROM created_by_user_id),
    CONSTRAINT risk_tasks_in_progress_assignee_check
        CHECK (status <> 'InProgress' OR assignee_user_id IS NOT NULL),
    CONSTRAINT risk_tasks_closed_result_check
        CHECK (status <> 'Closed' OR NULLIF(btrim(result), '') IS NOT NULL)
);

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
