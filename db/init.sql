CREATE TABLE IF NOT EXISTS users
(
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    email VARCHAR(100) UNIQUE NOT NULL,
    preferred_delivery_time TIME 
);

-- Схема создаётся автоматически при первом запуске контейнера.
-- Один диалог — одна строка: ключ разговора и сериализованная сессия агента.
CREATE TABLE IF NOT EXISTS dialogs
(
    dialog_id text NOT NULL, 
    user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    -- Именно text, а не jsonb: jsonb нормализует объект и меняет порядок ключей,
    -- а десериализатор сессии требует служебное поле $type первым
    session_json text        NOT NULL,
    updated_at   timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (dialog_id, user_id)
);

-- Пригодится, когда дойдёте до чистки старых разговоров
CREATE INDEX IF NOT EXISTS dialogs_updated_at_idx ON dialogs (updated_at);



CREATE TABLE IF NOT EXISTS orders
(
    id SERIAL PRIMARY KEY,
    user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, 
    city VARCHAR(100) NOT NULL,                                     
    address TEXT NOT NULL,                                         
    status VARCHAR(50) DEFAULT 'new' CHECK (status IN ('new', 'processing', 'shipped', 'delivered', 'cancelled')), 
    expected_delivery_date DATE,                                
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP                  
);

INSERT INTO users (name, email, preferred_delivery_time) VALUES
('Иван Иванов',  'ivan.ivanov@example.com',   '18:00:00'),
('Петр Петров',  'petr.petrov@example.com',   '10:00:00'),
('Анна Смирнова','anna.smirnova@example.com', NULL)
ON CONFLICT (email) DO NOTHING; 


INSERT INTO orders (user_id, city, address, status, expected_delivery_date) VALUES
(1, 'Москва', 'ул. Ленина, д. 10, кв. 5', 'delivered', '2023-10-25'),
(1, 'Москва', 'Ленинградский проспект, д. 25', 'processing', '2023-11-05'),
(2, 'Санкт-Петербург', 'Невский проспект, д. 100, кв. 12', 'shipped', '2023-11-02'),
(2, 'Казань', 'ул. Баумана, д. 15', 'new', '2023-11-10');
