# Моніторинг: журнали, метрики, дашборд, сповіщення

## Логи (Serilog → консоль JSON + Grafana Loki)
- Формат: компактний JSON (`docker compose logs app`).
- Події новин мають вигляд `News {Action}: id=… slug=… status=… user=…`, де `Action` — `created`, `updated`, `published`, `unpublished`, `archived`, `deleted`, `restored`; `user` — email редактора.
- Усі помилки пишуться з трасуванням стеку. Входи й невдалі спроби входу також журналюються.
- Пошук: Grafana → Explore → Loki, запит `{app="news-module"} |= "published"` або рівень: `|= "Error"`. На дашборді є панель «Журнал застосунку» з текстовим фільтром.
- Зберігання в Loki — 7 діб (`deploy/loki/loki-config.yml`).

## Метрики (`/metrics`, prometheus-net)
| Метрика | Зміст |
|---|---|
| `http_requests_received_total{code=…}` | кількість HTTP-запитів за кодом відповіді |
| `http_request_duration_seconds_bucket` | час відповіді (гістограма) |
| `news_published_count` | кількість опублікованих новин (оновлюється кожні 30 с) |
| `process_cpu_seconds_total`, `process_working_set_bytes`, `dotnet_*` | CPU, пам'ять і стан середовища .NET |
| `up{job="news-app"}` | чи збирає Prometheus метрики із застосунку |

Ендпоінт `/metrics` доступний лише всередині Docker-мережі; Nginx повертає на нього 404.

## `/health`
Повертає `Healthy` (200), якщо застосунок працює і база даних відповідає; інакше `Unhealthy` (503). Використовується Docker `HEALTHCHECK` і скриптом розгортання.

## Дашборд Grafana «News-модуль: стан сервісу»
Адреса: `https://<DOMAIN>/grafana/` (у розробці — <http://localhost:3000>). Створюється автоматично (provisioning).

| Панель | Що показує |
|---|---|
| Стан сервісу | ПРАЦЮЄ / НЕДОСТУПНИЙ |
| Запитів за секунду | поточне навантаження |
| Частка помилок 5xx (5 хв) | зелений до 1 %, жовтий від 1 %, червоний від 5 % |
| Опубліковано новин, Активні сповіщення, Час роботи | службові показники |
| Запити за кодом, Час відповіді p50/p95 | якість обслуговування |
| Частка помилок 5xx, Помилки за секунду | динаміка помилок (червона лінія — поріг 5 %) |
| Навантаження CPU, Пам'ять застосунку | ресурси |
| Журнал застосунку | логи з Loki із фільтром |

## Сповіщення
Правила — `deploy/prometheus/alerts.yml`:

| Правило | Умова | Серйозність |
|---|---|---|
| `HighServerErrorRate` | частка 5xx > 5 % протягом 5 хвилин (вимога ТУ) | critical |
| `ServiceDown` | `up == 0` понад 1 хвилину | critical |
| `SlowResponses` | p95 > 1 с протягом 10 хвилин | warning |

Стан правил видно у Prometheus (`/alerts`) і на панелі «Активні сповіщення». Щоб отримувати повідомлення (email, Telegram), додайте Alertmanager або перенесіть правило в Grafana Alerting із контактною точкою.

### Як перевірити правило
Імітуйте помилки (наприклад, зупиніть базу `docker compose stop db` і робіть запити до `/`), за 5 хвилин `HighServerErrorRate` перейде в стан `Firing`. Потім `docker compose start db`.
