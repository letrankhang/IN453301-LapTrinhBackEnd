# Lệnh kiểm thử API bằng curl

## Chuẩn bị

- API chạy tại `http://localhost:5000`.
- Database vừa được nạp lại từ đầu bằng `sql/01-schema.sql` → `sql/02-seed.sql`, để mã trạng thái dự kiến bên dưới đúng.
- Chạy các lệnh **theo thứ tự** trong Git Bash (hoặc terminal Linux/macOS). Trên Windows PowerShell, dùng `curl.exe` thay cho `curl`, vì `curl` ở đó là bí danh của `Invoke-WebRequest`.
- Cờ `-i` in cả status line và header để thấy mã trạng thái.

## Bảng tóm tắt

| # | Chức năng | Lệnh | Mã dự kiến |
|---|---|---|---|
| 1 | Xem đăng ký của khoá học | `GET /api/v1/courses/2/registrations` | `200 OK` |
| 2 | Tạo đăng ký | `POST /api/v1/courses/4/registrations` | `201 Created` |
| 3 | Xác nhận đăng ký | `PATCH /api/v1/registrations/7` → `confirmed` | `200 OK` |
| 4 | Huỷ đăng ký | `PATCH /api/v1/registrations/7` → `cancelled` | `200 OK` |
| 5 | Xem đăng ký – khoá không tồn tại | `GET /api/v1/courses/99/registrations` | `404 Not Found` |
| 6 | Tạo đăng ký – trùng | `POST /api/v1/courses/2/registrations` | `409 Conflict` |
| 7 | Tạo đăng ký – thiếu `memberId` | `POST /api/v1/courses/4/registrations` | `400 Bad Request` |
| 8 | Xác nhận phiếu đã huỷ | `PATCH /api/v1/registrations/4` → `confirmed` | `409 Conflict` |

## Bốn chức năng chính

### 1. Xem danh sách đăng ký của khoá học → `200 OK`

```bash
curl -i http://localhost:5000/api/v1/courses/2/registrations
```

Kết quả dự kiến: mảng JSON gồm 2 phiếu của khoá 2 (member 1 `pending`, member 3 `confirmed`).

Kết quả chạy thử trên Postman:

![Request 1](images/01-get-registrations-200.png)

### 2. Tạo đăng ký → `201 Created`

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/4/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 5}'
```

Kết quả dự kiến: header `Location: /api/v1/registrations/7`, body `{"id":7,"memberId":5,"courseId":4,"status":"pending"}`.

Kết quả chạy thử trên Postman:

![Request 2](images/02-post-registration-201.jpg)

### 3. Xác nhận đăng ký → `200 OK`

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/7 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

Kết quả dự kiến: phiếu 7 có `"status": "confirmed"`.

Kết quả chạy thử trên Postman:

![Request 3](images/03-patch-confirm-200.jpg)

### 4. Huỷ đăng ký → `200 OK`

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/7 \
  -H "Content-Type: application/json" \
  -d '{"status": "cancelled"}'
```

Kết quả dự kiến: phiếu 7 có `"status": "cancelled"`. Phiếu vẫn còn trong bảng, không bị xoá.

Kết quả chạy thử trên Postman:

![Request 4](images/04-patch-cancel-200.jpg)

## Các trường hợp lỗi

### 5. Khoá học không tồn tại → `404 Not Found`

```bash
curl -i http://localhost:5000/api/v1/courses/99/registrations
```

Kết quả chạy thử trên Postman:

![Request 5](images/05-get-course-not-found-404.jpg)

### 6. Trùng đăng ký → `409 Conflict`

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 3}'
```

Cặp (member 3, course 2) đã có trong seed. Response có `Content-Type: application/problem+json` như trong `docs/api.md`.

Kết quả chạy thử trên Postman:

![Request 6](images/06-post-duplicate-409.jpg)

### 7. Thiếu `memberId` → `400 Bad Request`

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/4/registrations \
  -H "Content-Type: application/json" \
  -d '{}'
```

Kết quả chạy thử trên Postman:

![Request 7](images/07-post-missing-memberid-400.jpg)

### 8. Xác nhận phiếu đã huỷ → `409 Conflict`

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/4 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

Phiếu 4 (member 2, course 3) có trạng thái `cancelled` trong seed.

Kết quả chạy thử trên Postman:

![Request 8](images/08-patch-cancelled-409.jpg)
