#!/usr/bin/env bash
# Розгортання версії на сервері та перевірка /health.
#
#   ./deploy/deploy.sh v1.2.0
#
# 1. переключає конфігураційні файли на git-тег версії;
# 2. виставляє IMAGE_TAG у .env, завантажує образ із Docker Hub та перезапускає сервіси;
# 3. очікує, поки /health відповість 200 (перевіряється і застосунок, і база даних);
# 4. якщо перевірка не пройшла — автоматично повертає попередню версію.
#
# Усю логіку обгорнуто у функцію main, яка викликається в кінці файлу: так bash прочитає
# скрипт повністю ще до виконання, і git checkout не зіпсує файл, що зараз виконується.

set -euo pipefail

main() {
  cd "$(dirname "${BASH_SOURCE[0]}")/.."

  local tag="${1:-}"
  if [[ -z "$tag" ]]; then
    echo "Використання: $0 <тег-версії>, наприклад: $0 v1.0.0" >&2
    exit 2
  fi

  if [[ ! -f .env ]]; then
    echo "Не знайдено файл .env. Створіть його за шаблоном .env.example." >&2
    exit 1
  fi

  local compose="docker compose -f docker-compose.yml"
  local state_dir=".deploy"
  mkdir -p "$state_dir"

  local current=""
  [[ -f "$state_dir/current_tag" ]] && current="$(cat "$state_dir/current_tag")"

  echo "==> Версія: ${current:-<немає>} -> $tag"
  git fetch --tags --force --quiet
  git checkout --quiet "tags/$tag"

  apply_version "$tag" "$compose"

  if wait_for_health; then
    [[ -n "$current" && "$current" != "$tag" ]] && echo "$current" > "$state_dir/previous_tag"
    echo "$tag" > "$state_dir/current_tag"
    echo "==> Розгортання $tag успішне."
    return 0
  fi

  echo "!!! /health не відповів 200 після оновлення." >&2
  $compose logs --tail=50 app >&2 || true

  if [[ -n "$current" && "$current" != "$tag" ]]; then
    echo "==> Автоматичний відкат до $current" >&2
    git checkout --quiet "tags/$current"
    apply_version "$current" "$compose"
    if wait_for_health; then
      echo "==> Відкат до $current виконано." >&2
    else
      echo "!!! Після відкату /health також не відповідає. Потрібне втручання." >&2
    fi
  fi
  return 1
}

set_env_value() { # $1 = ключ, $2 = значення
  # Без sed -i: його синтаксис відрізняється на Linux і macOS.
  local tmp
  tmp="$(mktemp)"
  if grep -q "^$1=" .env; then
    awk -v k="$1" -v v="$2" 'BEGIN{FS=OFS="="} $1==k {print k "=" v; next} {print}' .env > "$tmp"
  else
    cat .env > "$tmp"
    echo "$1=$2" >> "$tmp"
  fi
  cat "$tmp" > .env
  rm -f "$tmp"
}

apply_version() { # $1 = тег, $2 = команда compose
  set_env_value IMAGE_TAG "$1"
  $2 pull app
  $2 up -d --remove-orphans
}

wait_for_health() {
  local domain
  domain="$(grep -E '^DOMAIN=' .env | head -n1 | cut -d= -f2-)"
  if [[ -z "$domain" ]]; then
    echo "У .env не задано DOMAIN." >&2
    return 1
  fi

  echo "==> Очікування /health (до 120 с)…"
  local i
  for i in $(seq 1 40); do
    if curl -fsSk --max-time 5 --resolve "${domain}:443:127.0.0.1" "https://${domain}/health" > /dev/null 2>&1; then
      echo "    /health відповів 200 (спроба $i)."
      return 0
    fi
    sleep 3
  done
  return 1
}

main "$@"
exit $?
