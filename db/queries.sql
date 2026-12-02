-- 1. Новые задачи, от самой свежей к самой старой.
SELECT number, title, status, created_at
FROM risk_tasks
WHERE status = 'New'
ORDER BY created_at DESC, id DESC;

-- 2. Имя учётки берётся из справочника по внешнему ключу.
SELECT t.number, t.title, a.sam_account_name AS service_account_name, t.status
FROM risk_tasks AS t
JOIN service_accounts AS a ON a.id = t.service_account_id
ORDER BY t.created_at DESC, t.id DESC;

-- 3. Количество задач по каждому статусу.
SELECT status, COUNT(*) AS count
FROM risk_tasks
GROUP BY status
ORDER BY status;
