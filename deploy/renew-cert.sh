#!/usr/bin/env bash
# Поновлення сертифіката Let's Encrypt. Запускається за розкладом (cron) від root:
#   0 4 * * 1  /opt/news-module/deploy/renew-cert.sh >> /var/log/certbot-renew.log 2>&1
#
# Порт 80 зайнятий Nginx, тому на час перевірки контейнер Nginx коротко зупиняється
# (certbot у режимі standalone). Якщо сертифікат ще не потрібно оновлювати — нічого не відбувається.

set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

certbot renew \
  --pre-hook "docker compose -f docker-compose.yml stop nginx" \
  --post-hook "docker compose -f docker-compose.yml start nginx"
