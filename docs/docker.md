# Chạy bằng Docker

Yêu cầu: Docker Desktop (hoặc Docker Engine) có Docker Compose, ở chế độ **Linux containers**.

## Chạy

```powershell
Copy-Item .env.example .env      # rồi mở .env điền giá trị
docker compose up --build
```

Mở http://localhost:8080. Lần đầu mất khoảng một phút vì SQL Server khởi động và ứng dụng tự tạo cơ sở dữ liệu.

Dừng: `docker compose down` (thêm `-v` nếu muốn xóa cả dữ liệu).

## Ghi chú

- Video để trong thư mục `VideosStorage` ở gốc repo, được gắn vào container ở chế độ chỉ đọc.
- Đăng nhập, giỏ hàng dùng phiên làm việc nằm trong bộ nhớ nên container khởi động lại thì người dùng phải đăng nhập lại.
- Địa chỉ IPN của VnPay cần máy chủ truy cập được từ internet; chạy trên `localhost` thì VnPay không gọi tới được.
- SQL Server trong Docker chỉ chạy trên CPU x64 (máy Mac chip Apple cần bật giả lập).
- Image công khai (sau khi CI đẩy lên): `ghcr.io/<tên-github-viết-thường>/movieticket:<phiên-bản>`. Image này cần chuỗi kết nối SQL Server qua biến `ConnectionStrings__DefaultConnectionStrings`.
