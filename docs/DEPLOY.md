# Розгортання

## 1. Локальний запуск (розробка)

1. Встановіть Docker Desktop та .NET 8 SDK.
2. `cp .env.example .env` і заповніть значення.
3. `docker compose up -d --build` — збирає образ, піднімає застосунок, PostgreSQL, Prometheus, Loki, Grafana. Nginx у розробці не запускається.
4. Відкрийте <http://localhost:8080>, увійдіть обліковим записом із `SEED_EDITOR_*` (сторінка «Вхід для редактора»).
5. Зупинка: `docker compose down` (дані зберігаються в томах; `docker compose down -v` видаляє їх).

> На Mac з чипом Apple Silicon локальний образ збирається під `arm64`. Образ для сервера збирає GitHub Actions під `amd64` — це нормально.

## 2. Розгортання на чистому сервері (≈ 20 хв)

Потрібно: VPS Debian 12, 2 vCPU, 4 ГБ RAM, 30 ГБ SSD, домен із A-записом на IP сервера.

**1. Docker (≈ 3 хв)**
```bash
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker $USER && newgrp docker
```

**2. Код і конфігурація (≈ 3 хв)**
```bash
sudo git clone https://github.com/SorryCode/news-module.git /opt/news-module
sudo chown -R $USER /opt/news-module && cd /opt/news-module
cp .env.example .env && nano .env      # DOMAIN, паролі, SEED_*, IMAGE_TAG
```

**3. Сертифікат Let's Encrypt (≈ 3 хв)** — порт 80 має бути вільний
```bash
sudo apt-get install -y certbot
sudo certbot certonly --standalone -d <DOMAIN> -m <ваш-email> --agree-tos -n
echo "0 4 * * 1 root /opt/news-module/deploy/renew-cert.sh >> /var/log/certbot-renew.log 2>&1" | sudo tee /etc/cron.d/news-cert
```

**4. Файрвол (≈ 1 хв)** — відкрити лише 22, 80, 443
```bash
sudo apt-get install -y ufw
sudo ufw allow 22/tcp && sudo ufw allow 80/tcp && sudo ufw allow 443/tcp && sudo ufw --force enable
```

**5. Секрети GitHub Actions (≈ 3 хв)** — перелік у [ENV.md](ENV.md). Для SSH створіть окремий ключ:
`ssh-keygen -t ed25519 -f deploy_key -N ""`, публічну частину додайте в `~/.ssh/authorized_keys` на сервері, приватну — у секрет `SSH_KEY`.

**6. Перший випуск (≈ 5 хв)** — з локального комп'ютера:
```bash
git tag v1.0.0 && git push origin v1.0.0
```
Pipeline `Release` виконає тести, збере образ, перевірить його Trivy, опублікує в Docker Hub і запустить на сервері `deploy/deploy.sh v1.0.0`, який перевіряє `/health`.

**Перевірка:** `https://<DOMAIN>/` відкривається, `https://<DOMAIN>/health` повертає `Healthy`, `https://<DOMAIN>/grafana/` показує дашборд «News-модуль: стан сервісу».

Ручний запуск без pipeline: `./deploy/deploy.sh v1.0.0`. Усі команди compose на сервері виконуйте з прапорцем `-f docker-compose.yml`, щоб не підключався файл для розробки.

## 3. Оновлення

`git tag v1.1.0 && git push origin v1.1.0`. Якщо після оновлення `/health` не відповідає, `deploy.sh` автоматично повертає попередню версію. Див. [ROLLBACK.md](ROLLBACK.md).

## 4. Резервне копіювання

```bash
docker compose -f docker-compose.yml exec -T db pg_dump -U $POSTGRES_USER $POSTGRES_DB > backup-$(date +%F).sql
docker run --rm -v news-module_uploads:/data -v $PWD:/backup alpine tar czf /backup/uploads-$(date +%F).tgz -C /data .
```

## Розгортання на локальній машині (Mac / віртуальна машина) замість VPS

Той самий процес, що й на VPS, але без публічного домену й Let's Encrypt. Підходить для демонстрації та перевірки.

1. Зупиніть режим розробки: `docker compose down` (звільняє порти й контейнери).
2. У `.env` задайте `DOMAIN=localhost`, `CERTS_DIR=./deploy/certs`, `DOCKERHUB_REPO=sorrycode/news-module`.
3. Створіть самопідписаний сертифікат: `./deploy/make-self-signed.sh localhost`.
4. Створіть тег і дочекайтесь публікації образу в Docker Hub (workflow `Release`): `git tag v1.0.0 && git push origin v1.0.0`.
5. Розгорніть версію: `./deploy/deploy.sh v1.0.0`. Скрипт перемкне файли на тег, завантажить образ, перевірить `/health` і за помилки сам відкотиться.
6. Відкрийте `https://localhost` (браузер попередить про самопідписаний сертифікат, це очікувано), Grafana: `https://localhost/grafana/`.
7. Відкат: `./deploy/rollback.sh`.

Автоматичний деплой через SSH з GitHub Actions на домашній машині неможливий (немає публічної адреси), тому крок `deploy` у `release.yml` виконується лише за змінної репозиторію `SSH_DEPLOY=true`.
