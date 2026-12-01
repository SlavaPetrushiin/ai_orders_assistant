# Служба поддержки магазина

Веб-сервис, в котором агент отвечает покупателю и помнит разговор между HTTP-запросами и после перезапуска. История диалога лежит в Postgres. Имя и удобное время доставки берутся из карточки покупателя. Срок и статус заказа агент читает из таблицы `orders`, а не выдумывает.

Нужен .NET SDK 10. Команды выполняются из этой папки. Сервис слушает `http://localhost:5184`.

## Что делает

`POST /api/chat` принимает `dialogId` и `message`, прогоняет реплику через агента и возвращает `{ "response": "..." }`. Сессия сохраняется по паре `(user_id, dialog_id)`.

`DELETE /api/chat/{dialogId}` удаляет этот диалог и возвращает `204`. Следующее сообщение с тем же ключом начинает разговор заново.

Оба метода требуют заголовок `X-User-Id` с числовым id из таблицы `users`. Без заголовка или с нечисловым значением API отвечает **400**.

## Переменные

Скопируйте `.env.example` в `.env`. При старте `Program.cs` читает переменные и сразу создаёт клиент модели. Если какой-то нет, приложение останавливается.

| Переменная | Зачем |
|---|---|
| `API_KEY` | ключ провайдера модели |
| `MODEL` | имя модели, например `deepseek/deepseek-v4.1-flash-1017` |
| `BASE_URL_POLZA` | базовый URL API, например `https://polza.ai/api/v1` |

Строка подключения к Postgres лежит в `appsettings.json`: хост `localhost`, порт `5433`, база, пользователь и пароль — `support`.

## Как запустить

```bash
docker compose up -d
docker compose ps
# STATUS должен быть healthy

cp .env.example .env
# заполните API_KEY, MODEL и BASE_URL_POLZA

dotnet run
```

Остановить базу: `docker compose down`. Удалить данные: `docker compose down -v`.

## Схема таблиц

Скрипт `db/init.sql` выполняется при первом создании базы.

```sql
users (
    id                       serial PRIMARY KEY,
    name                     varchar(100) NOT NULL,
    email                    varchar(100) UNIQUE NOT NULL,
    preferred_delivery_time  time
)

dialogs (
    dialog_id    text NOT NULL,
    user_id      integer NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    session_json text NOT NULL,
    updated_at   timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (dialog_id, user_id)
)

orders (
    id                     serial PRIMARY KEY,
    user_id                integer NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    city                   varchar(100) NOT NULL,
    address                text NOT NULL,
    status                 varchar(50) DEFAULT 'new',
    expected_delivery_date date,
    created_at             timestamp DEFAULT now()
)
```

`session_json` хранится как `text`, не `jsonb`: десериализатор сессии требует, чтобы поле `$type` шло первым, а `jsonb` переставляет ключи.

В базе уже есть покупатели. `X-User-Id: 1` — Иван Иванов. У него два заказа, id `1` и `2`.

## Как проверить

```bash
# первая реплика с номером заказа
curl -s http://localhost:5184/api/chat -H 'Content-Type: application/json' -H 'X-User-Id: 1' \
  -d '{"dialogId":"order-77104","message":"Добрый день! Мой заказ 1, когда он приедет?"}'

# номер не повторяется, агент помнит диалог
curl -s http://localhost:5184/api/chat -H 'Content-Type: application/json' -H 'X-User-Id: 1' \
  -d '{"dialogId":"order-77104","message":"А можно поменять адрес доставки?"}'

# перезапустите сервис (Ctrl+C, затем dotnet run) и спросите снова
curl -s http://localhost:5184/api/chat -H 'Content-Type: application/json' -H 'X-User-Id: 1' \
  -d '{"dialogId":"order-77104","message":"Напомни, какой у меня номер заказа?"}'

# другой диалог этого же покупателя пустой
curl -s http://localhost:5184/api/chat -H 'Content-Type: application/json' -H 'X-User-Id: 1' \
  -d '{"dialogId":"order-00001","message":"Напомни, какой у меня номер заказа?"}'

# удаление
curl -s -X DELETE http://localhost:5184/api/chat/order-77104 -H 'X-User-Id: 1' -w '%{http_code}\n'
# 204

# после удаления агент заказ не помнит
curl -s http://localhost:5184/api/chat -H 'Content-Type: application/json' -H 'X-User-Id: 1' \
  -d '{"dialogId":"order-77104","message":"Напомни, какой у меня номер заказа?"}'
```

Сохранённые диалоги:

```bash
docker compose exec db psql -U support -d support \
  -c "select user_id, dialog_id, updated_at, length(session_json) from dialogs;"
```
