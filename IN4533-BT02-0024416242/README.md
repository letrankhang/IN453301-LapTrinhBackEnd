# IN4533 – Bài tập 02: EduHub mini

- Họ tên: Lê Trần Khang
- MSSV: 0024416242

## 1.1 Cách cài PostgreSQL

Cài bằng Docker Desktop (image `postgres:16-alpine`). Container map ra cổng **5433** của máy, vì cổng 5432 đã bị một bản PostgreSQL cài trên Windows chiếm:

    docker run --name eduhub-pg -e POSTGRES_PASSWORD=<mật_khẩu> -p 5433:5432 -d postgres:16-alpine
    docker exec -it eduhub-pg psql -U postgres -c "CREATE DATABASE eduhub;"

Kết nối bằng psql trong container:

    docker exec -it eduhub-pg psql -U postgres -d eduhub

![Kết nối thành công](docs/images/ket-noi-postgres.png)

## Cách chạy

### 1. Tạo bảng và nạp dữ liệu mẫu

Chạy trong Git Bash, tại thư mục gốc của repo. Lệnh này xoá bảng cũ và nạp lại từ đầu:

    cat sql/01-schema.sql sql/02-seed.sql | docker exec -i eduhub-pg psql -U postgres -d eduhub -v ON_ERROR_STOP=1

Chạy ba truy vấn của mục 1.4:

    docker exec -i eduhub-pg psql -U postgres -d eduhub < sql/03-queries.sql

### 2. Chạy API (`src/EduHub.Api`)

Yêu cầu .NET SDK 10. Mật khẩu database không nằm trong repo; lưu connection string vào user-secrets một lần:

    cd src/EduHub.Api
    dotnet user-secrets set "ConnectionStrings:EduHub" "Host=localhost;Port=5433;Database=eduhub;Username=postgres;Password=<mật_khẩu>"
    dotnet run

API chạy tại `http://localhost:5000`, gồm các endpoint:

| Method  | URI                                        | Chức năng                |
| ------- | ------------------------------------------ | ------------------------ |
| `GET`   | `/api/v1/courses/{courseId}/registrations` | Xem đăng ký của khoá học |
| `POST`  | `/api/v1/courses/{courseId}/registrations` | Tạo đăng ký              |
| `PATCH` | `/api/v1/registrations/{id}`               | Xác nhận / huỷ đăng ký   |

### 3. Kiểm thử

Các lệnh curl và mã trạng thái dự kiến nằm trong [`docs/requests.md`](docs/requests.md), kèm ảnh chụp kết quả gọi thử bằng Postman cho từng request (thư mục [`docs/images/`](docs/images/)). Thiết kế API nằm trong [`docs/api.md`](docs/api.md).
