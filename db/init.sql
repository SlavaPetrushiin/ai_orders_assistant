-- Схема создаётся автоматически при первом запуске контейнера.
-- Один диалог — одна строка: ключ разговора и сериализованная сессия агента.
CREATE TABLE IF NOT EXISTS dialogs
(
    dialog_id    text PRIMARY KEY,
    -- Именно text, а не jsonb: jsonb нормализует объект и меняет порядок ключей,
    -- а десериализатор сессии требует служебное поле $type первым
    session_json text        NOT NULL,
    updated_at   timestamptz NOT NULL DEFAULT now()
);

-- Пригодится, когда дойдёте до чистки старых разговоров
CREATE INDEX IF NOT EXISTS dialogs_updated_at_idx ON dialogs (updated_at);
