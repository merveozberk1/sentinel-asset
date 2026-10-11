#!/usr/bin/env bash
# Veritabanı şifresini yeniler:
#   1) yeni rastgele (32 karakter) şifre üretir
#   2) PostgreSQL'de kullanıcının şifresini değiştirir
#   3) SentinelAsset.App/appsettings.json dosyasına yazar
# Şifre ekrana YAZDIRILMAZ; sadece appsettings.json içinde durur (o dosya git'e gönderilmez).
#
# Kullanım:   ./scripts/rotate-db-password.sh [container-adı]
#             (varsayılan container adı: sentinel-postgres)
set -euo pipefail

CONTAINER="${1:-sentinel-postgres}"
DB_USER="sentinel"
SETTINGS="${SETTINGS_FILE:-$(cd "$(dirname "$0")/.." && pwd)/SentinelAsset.App/appsettings.json}"

[ -f "$SETTINGS" ] || { echo "HATA: appsettings.json bulunamadı: $SETTINGS"; exit 1; }
docker exec "$CONTAINER" pg_isready -U "$DB_USER" -q \
  || { echo "HATA: '$CONTAINER' çalışmıyor. Önce: docker start $CONTAINER"; exit 1; }

NEW="$(python3 -c 'import secrets,string;print("".join(secrets.choice(string.ascii_letters+string.digits) for _ in range(32)))')"

# Yeni dosyayı önce geçici olarak yaz; veritabanı değişikliği başarılı olursa yerine koy.
TMP="$(mktemp)"
trap 'rm -f "$TMP"' EXIT
NEWPW="$NEW" SRC="$SETTINGS" DST="$TMP" python3 - <<'PY'
import json, os
cfg = json.load(open(os.environ["SRC"]))
parts = dict(p.split("=", 1) for p in cfg["ConnectionStrings"]["Default"].split(";") if "=" in p)
parts["Password"] = os.environ["NEWPW"]
cfg["ConnectionStrings"]["Default"] = ";".join(f"{k}={v}" for k, v in parts.items())
with open(os.environ["DST"], "w") as f:
    json.dump(cfg, f, indent=2)
    f.write("\n")
PY

docker exec "$CONTAINER" psql -U "$DB_USER" -d postgres -v ON_ERROR_STOP=1 -q \
  -c "ALTER USER $DB_USER WITH PASSWORD '$NEW';"

cp "$TMP" "$SETTINGS"
chmod 600 "$SETTINGS"
echo "Tamam: veritabanı şifresi yenilendi ve appsettings.json güncellendi. (Şifre ekrana yazdırılmadı.)"
echo "Uygulama açıksa kapatıp yeniden başlatın."
