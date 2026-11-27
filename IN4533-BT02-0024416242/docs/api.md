# Thiết kế API đăng ký khoá học

## Nguyên tắc

Mấu chốt của bài này là **URI không được chứa động từ**. Vì vậy không dùng `/confirm` hay `/cancel`.

Thay vào đó, xác nhận và huỷ đều là thao tác **đổi trạng thái** của phiếu đăng ký bằng `PATCH`.

Không dùng `DELETE`, vì phiếu bị huỷ vẫn được giữ lại trong bảng `registrations` với trạng thái `cancelled`.

## Bảng endpoint

| Chức năng | Method | URI | Body | Thành công | Lỗi có thể gặp |
|---|---|---|---|---|---|
| Xem đăng ký của khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | — | `200 OK` | `404` (khoá không tồn tại) |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | `{"memberId": 1}` | `201 Created` (+ header `Location`) | `400` (thiếu/sai `memberId`), `404` (khoá/thành viên không tồn tại), `409` (đã đăng ký) |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{id}` | `{"status": "confirmed"}` | `200 OK` | `400` (status sai), `404` (phiếu không tồn tại), `409` (phiếu đã huỷ) |
| Huỷ đăng ký | `PATCH` | `/api/v1/registrations/{id}` | `{"status": "cancelled"}` | `200 OK` | `400` (status sai), `404` (phiếu không tồn tại), `409` (đã huỷ trước đó) |

## JSON mẫu cho chức năng tạo đăng ký

Các ví dụ dưới đây dựa trên dữ liệu trong `sql/02-seed.sql`.

### Thành công: `201 Created`

Thành viên 5 (Võ Thị Em) đăng ký khoá 4 (Docker nhập môn), là cặp chưa có trong bảng.

Request:

```http
POST /api/v1/courses/4/registrations
Content-Type: application/json

{
  "memberId": 5
}
```

Response:

```http
HTTP/1.1 201 Created
Content-Type: application/json
Location: /api/v1/registrations/7

{
  "id": 7,
  "memberId": 5,
  "courseId": 4,
  "status": "pending"
}
```

- `status` là `pending` vì cột `status` có giá trị mặc định `'pending'`.
- Header `Location` trỏ tới phiếu vừa tạo.

### Lỗi trùng đăng ký: `409 Conflict`

Thành viên 3 đăng ký lại khoá 2. Cặp `(3, 2)` đã tồn tại, nên vi phạm ràng buộc `UNIQUE (member_id, course_id)`.

Request:

```http
POST /api/v1/courses/2/registrations
Content-Type: application/json

{
  "memberId": 3
}
```

Response theo định dạng Problem Details (RFC 9457):

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://eduhub.example/problems/duplicate-registration",
  "title": "Thành viên đã đăng ký khoá học này",
  "status": 409,
  "detail": "Thành viên 3 đã có phiếu đăng ký cho khoá học 2.",
  "instance": "/api/v1/courses/2/registrations"
}
```

| Trường | Ý nghĩa |
|---|---|
| `type` | URI định danh loại lỗi. Mọi lỗi trùng đăng ký dùng chung một `type`. |
| `title` | Mô tả ngắn của loại lỗi, không đổi giữa các lần xảy ra. |
| `status` | Mã trạng thái HTTP, trùng với status line. |
| `detail` | Giải thích cụ thể cho lần lỗi này. |
| `instance` | URI của request gây lỗi. |
