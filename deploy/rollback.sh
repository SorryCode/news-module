#!/usr/bin/env bash
# Відкат до попередньої версії однією командою:
#
#   ./deploy/rollback.sh            # до версії, що була перед поточною
#   ./deploy/rollback.sh v1.0.0     # до конкретної версії
#
# Використовує той самий процес, що й розгортання (включно з перевіркою /health).

set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

target="${1:-}"
if [[ -z "$target" ]]; then
  if [[ ! -f .deploy/previous_tag ]]; then
    echo "Немає збереженої попередньої версії. Вкажіть тег явно: $0 v1.0.0" >&2
    exit 1
  fi
  target="$(cat .deploy/previous_tag)"
fi

echo "==> Відкат до $target"
exec ./deploy/deploy.sh "$target"
