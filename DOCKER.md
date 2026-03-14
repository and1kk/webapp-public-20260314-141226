# Docker запуск проекта

В репозитории добавлен `docker-compose.yml` для запуска всего стека:

- `mongo` — MongoDB
- `api` — ASP.NET Core Web API (`WebApiP33`)
- `frontend` — Vue + Nginx (`vueproject1`)

## Как запустить

Из корня проекта (`WebApp`):

```bash
docker compose up --build
```

Если у тебя старая версия Compose:

```bash
docker-compose up --build
```

## Адреса

- Frontend: `http://localhost:52356`
- API: `http://localhost:5203`
- Swagger: `http://localhost:5203/swagger`
- MongoDB: `mongodb://localhost:27017`

## Остановка

```bash
docker compose down
```

С удалением тома БД:

```bash
docker compose down -v
```
