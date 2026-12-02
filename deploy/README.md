# Triển khai HotelDesk

Bản chạy thật gồm 4 container (Docker Compose):

| Container | Vai trò |
| --- | --- |
| `web` | Caddy: HTTPS tự động, phục vụ giao diện, chuyển `/api` sang `api` |
| `api` | ASP.NET Core. Khi khởi động tự áp migration database |
| `db` | MariaDB 10.11. Dữ liệu nằm trong volume `db-data` |
| `backup` | Sao lưu database mỗi đêm vào `deploy/backups/` |

Chỉ cổng 80 và 443 được mở ra ngoài. Database và API không nhận kết nối trực tiếp từ bên ngoài.

Mặc định `GUEST_SITE=off`: chỉ mở trang quản trị `/admin` cho lễ tân. Trang web đặt phòng của khách bị tắt cho tới khi sẵn sàng mở.

## 1. Chuẩn bị máy chủ

- Máy Linux (Ubuntu 22.04/24.04 hoặc tương đương), tối thiểu 2 GB RAM, đã cài Docker Engine và Docker Compose plugin.
- Chọn một trong hai cách truy cập:
  - **Có tên miền** (ví dụ `quanly.khachsan.vn`): trỏ bản ghi DNS A về IP máy chủ và mở cổng 80, 443. Caddy tự lấy chứng chỉ Let's Encrypt.
  - **Chỉ trong mạng khách sạn**: dùng IP nội bộ của máy chủ (ví dụ `192.168.1.10`). Caddy tự cấp chứng chỉ nội bộ (xem mục 4).

## 2. Cài đặt lần đầu

```bash
git clone https://github.com/npnthanh/HotelDesk.git
cd HotelDesk/deploy
cp .env.example .env
nano .env
```

Điền `.env`. Mật khẩu và khóa chỉ dùng chữ và số. Có thể tạo bằng `openssl rand -hex 24`:

```bash
SITE_ADDRESS=quanly.khachsan.vn       # hoặc 192.168.1.10
TLS_MODE=email-cua-ban@example.com    # hoặc internal khi dùng IP nội bộ
DB_ROOT_PASSWORD=...
DB_PASSWORD=...
JWT_SIGNING_KEY=...                   # tối thiểu 32 ký tự
INITIAL_ADMIN_PASSWORD=...            # mật khẩu tài khoản admin đầu tiên
```

Khởi động:

```bash
docker compose up -d --build
docker compose logs -f api            # chờ dòng "Đã tạo tài khoản quản trị đầu tiên: admin", Ctrl+C để thoát
```

Mở `https://<SITE_ADDRESS>/admin` và đăng nhập `admin` với `INITIAL_ADMIN_PASSWORD`. Sau đó:

1. Vào **Tài khoản**: đặt lại mật khẩu cho `admin`, rồi tạo tài khoản cho từng lễ tân.
2. Vào **Hạng phòng & giá**, rồi **Sơ đồ phòng** (nút **+ Thêm phòng**), rồi **Dịch vụ**: nhập dữ liệu thật của khách sạn.
3. Xóa giá trị `INITIAL_ADMIN_PASSWORD` trong `.env`. Biến này chỉ có tác dụng khi chưa có tài khoản nào.

## 3. Cập nhật phiên bản mới

```bash
cd HotelDesk
git pull
cd deploy
docker compose up -d --build
```

Nên sao lưu ngay trước khi cập nhật (mục 5). Migration database chạy tự động khi `api` khởi động lại.

## 4. HTTPS trong mạng nội bộ (TLS_MODE=internal)

Caddy tự tạo một chứng chỉ gốc. Trình duyệt sẽ cảnh báo cho tới khi máy lễ tân tin chứng chỉ gốc đó:

```bash
docker compose cp web:/data/caddy/pki/authorities/local/root.crt ./caddy-root.crt
```

Chép `caddy-root.crt` sang từng máy lễ tân rồi cài đặt:

- **Windows**: nhấp đúp file, chọn **Install Certificate**, chọn **Local Machine**, rồi chọn kho **Trusted Root Certification Authorities**.
- **macOS**: mở bằng Keychain Access và đặt **Always Trust**.

## 5. Sao lưu và khôi phục

Container `backup` sao lưu mỗi ngày lúc `BACKUP_HOUR` giờ (giờ Việt Nam) vào `deploy/backups/` và giữ `BACKUP_KEEP_DAYS` ngày.

```bash
docker compose exec backup bash /backup.sh now   # sao lưu ngay
docker compose logs backup                       # xem lịch sử sao lưu
ls -lh backups/
```

**Bản sao lưu đang nằm trên chính máy chủ.** Hỏng ổ đĩa hoặc mất máy là mất cả dữ liệu lẫn bản sao lưu. Hãy chép thư mục `deploy/backups/` ra nơi khác mỗi ngày, ví dụ một máy khác, ổ ngoài hoặc dịch vụ lưu trữ đám mây (`rclone`, `rsync`).

Khôi phục từ một bản sao lưu. Thao tác này **ghi đè toàn bộ dữ liệu hiện tại**:

```bash
docker compose stop api
gunzip -c backups/hoteldesk_2026-12-02_020000.sql.gz | docker compose exec -T db sh -c 'mariadb -u root -p"$MARIADB_ROOT_PASSWORD"'
docker compose start api
```

Nên thử khôi phục định kỳ, ví dụ mỗi quý, vào một máy thử để chắc bản sao lưu dùng được.

## 6. Vận hành

```bash
docker compose ps                  # trạng thái các container
docker compose logs -f api         # log ứng dụng (lỗi 500 được ghi tại đây)
docker compose restart api
```

Các container tự khởi động lại khi máy chủ khởi động lại (`restart: unless-stopped`).

## 7. Mở trang web cho khách

Khi đã sẵn sàng nhận đặt phòng online, đặt `GUEST_SITE=on` trong `.env`, rồi chạy `docker compose up -d`.
