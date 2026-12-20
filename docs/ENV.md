# Змінні середовища

Усі секрети задаються лише через змінні середовища (файл `.env` на сервері, GitHub Secrets для CI/CD). У репозиторії зберігається тільки шаблон `.env.example`. Файл `.env` додано до `.gitignore`.

## Файл `.env` (docker compose)

| Змінна | Призначення | Приклад |
|---|---|---|
| `DOMAIN` | Домен для Nginx та сертифіката Let's Encrypt | `news.example.com` |
| `DOCKERHUB_REPO` | Образ застосунку | `sorrycode/news-module` |
| `IMAGE_TAG` | Тег версії (на сервері виставляє `deploy.sh`) | `v1.0.0` |
| `APP_TIMEZONE` | Часовий пояс відображення дат | `Europe/Kyiv` |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | База даних (у паролі не використовуйте `;` і `=`) | — |
| `SEED_EDITOR_EMAIL`, `SEED_EDITOR_PASSWORD` | Обліковий запис ролі Editor, що створюється при першому запуску | — |
| `SEED_ADMIN_EMAIL`, `SEED_ADMIN_PASSWORD` | Обліковий запис ролі Admin | — |
| `SEED_DEMO_DATA` | `true` — додати 24 демонстраційні новини в порожню базу | `false` |
| `GRAFANA_ADMIN_USER`, `GRAFANA_ADMIN_PASSWORD` | Адміністратор Grafana | — |

Вимоги до пароля облікових записів: щонайменше 10 символів, велика й мала літери, цифра.

## Змінні всередині контейнера `app` (формує `docker-compose.yml`)

| Змінна | Значення |
|---|---|
| `ConnectionStrings__Default` | `Host=db;Port=5432;Database=…;Username=…;Password=…` |
| `Storage__UploadsPath` | `/app/uploads` (том `uploads`) |
| `DataProtection__KeysPath` | `/app/keys` (том `dpkeys`; потрібен, щоб сесії переживали перезапуск) |
| `Loki__Url` | `http://loki:3100` |
| `App__TimeZone` | з `APP_TIMEZONE` |

## GitHub Secrets (Settings → Secrets and variables → Actions)

| Секрет | Призначення |
|---|---|
| `DOCKERHUB_USERNAME` | `sorrycode` |
| `DOCKERHUB_TOKEN` | Access Token з Docker Hub (Account Settings → Security) |
| `SSH_HOST` | IP або домен сервера |
| `SSH_USER` | Користувач на сервері (у групі `docker`) |
| `SSH_KEY` | Приватний SSH-ключ для розгортання |
| `SSH_PORT` | Необов'язково, за замовчуванням 22 |
| `DEPLOY_PATH` | Каталог із клоном репозиторію на сервері, напр. `/opt/news-module` |
