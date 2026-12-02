#!/usr/bin/env bash
# Sao lưu database HotelDesk mỗi đêm, giữ BACKUP_KEEP_DAYS ngày gần nhất.
#   bash backup.sh        chạy mãi: mỗi ngày sao lưu lúc BACKUP_HOUR giờ (dùng trong container "backup")
#   bash backup.sh now    sao lưu ngay một lần rồi thoát
# Mật khẩu đọc từ biến MYSQL_PWD (không đưa vào dòng lệnh để không lộ qua danh sách tiến trình).
set -euo pipefail

DB_HOST="${DB_HOST:-db}"
DB_PORT="${DB_PORT:-3306}"
DB_USER="${DB_USER:-root}"
DB_NAME="${DB_NAME:-hoteldesk}"
BACKUP_DIR="${BACKUP_DIR:-/backups}"
BACKUP_HOUR="${BACKUP_HOUR:-2}"
BACKUP_KEEP_DAYS="${BACKUP_KEEP_DAYS:-14}"
DUMP_BIN="${DUMP_BIN:-mariadb-dump}"

backup_once() {
  mkdir -p "$BACKUP_DIR"
  local file="$BACKUP_DIR/${DB_NAME}_$(date +%Y-%m-%d_%H%M%S).sql.gz"
  # --single-transaction: bản sao nhất quán mà không khóa bảng, lễ tân vẫn làm việc bình thường.
  # Ghi ra file tạm rồi mới đổi tên: một bản sao lưu dở dang không bao giờ mang tên file hợp lệ.
  if "$DUMP_BIN" -h "$DB_HOST" -P "$DB_PORT" -u "$DB_USER" \
      --single-transaction --routines --triggers --default-character-set=utf8mb4 \
      --databases "$DB_NAME" | gzip > "$file.part"; then
    mv "$file.part" "$file"
    echo "$(date '+%F %T') Đã sao lưu: $file ($(du -h "$file" | cut -f1))"
  else
    rm -f "$file.part"
    echo "$(date '+%F %T') LỖI: sao lưu thất bại" >&2
    return 1
  fi
  find "$BACKUP_DIR" -name "${DB_NAME}_*.sql.gz" -mtime +"$BACKUP_KEEP_DAYS" -print -delete | sed 's/^/Đã xóa bản cũ: /'
}

if [[ "${1:-}" == "now" ]]; then
  backup_once
  exit
fi

echo "Sao lưu mỗi ngày lúc ${BACKUP_HOUR}:00 ($(date +%Z)), giữ ${BACKUP_KEEP_DAYS} ngày, thư mục $BACKUP_DIR"
while true; do
  target=$(date -d "today ${BACKUP_HOUR}:00" +%s)
  (( target > $(date +%s) )) || target=$(date -d "tomorrow ${BACKUP_HOUR}:00" +%s)
  sleep $(( target - $(date +%s) ))
  # Lỗi một đêm không được làm dừng lịch sao lưu các đêm sau.
  backup_once || true
done
