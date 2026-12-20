#!/usr/bin/env bash
# Самопідписаний сертифікат для локального «сервера» (наприклад, Mac або віртуальна машина).
#   ./deploy/make-self-signed.sh localhost
# Файли створюються у deploy/certs/live/<домен>/ у тій самій структурі, що й у Let's Encrypt.
set -euo pipefail
domain="${1:-localhost}"
cd "$(dirname "${BASH_SOURCE[0]}")/.."
dir="deploy/certs/live/$domain"
mkdir -p "$dir"
cnf="$(mktemp)"
cat > "$cnf" <<CNF
[req]
distinguished_name = dn
x509_extensions = v3
prompt = no
[dn]
CN = $domain
[v3]
subjectAltName = DNS:$domain, DNS:localhost, IP:127.0.0.1
CNF
openssl req -x509 -newkey rsa:2048 -nodes -days 90 -config "$cnf" \
  -keyout "$dir/privkey.pem" -out "$dir/fullchain.pem"
rm -f "$cnf"
echo "Готово: $dir (діє 90 днів)"
