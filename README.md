# QuanLyKTX — EduHub Backend (PostgreSQL + EF Core + JWT)

Backend quản lý ký túc xá: quản lý tài khoản/phòng ở, chỉ số điện nước, hóa đơn, thanh toán QR, yêu cầu dịch vụ, thông báo, khách thăm, nhật ký ra/vào và nhật ký hệ thống.

## 1. Yêu cầu

- .NET 10 SDK
- PostgreSQL 15+ (đang chạy ở `localhost:5432`)
- Công cụ: `psql` hoặc pgAdmin 4, Swagger UI (có sẵn trong app), Postman (tùy chọn)

## 2. Tạo database từ `ktx.sql`

Script `ktx.sql` tạo toàn bộ 19 bảng, ràng buộc/khóa ngoại và dữ liệu mẫu (cấu hình hệ thống, tòa nhà, tầng, phòng, giường, tài khoản, hồ sơ sinh viên, phân bổ ở...).

```powershell
# Tạo DB mới (nếu chưa có)
psql -U postgres -c "CREATE DATABASE quan_ly_ktx;"

# Nạp schema + dữ liệu mẫu (chú ý lưu file UTF-8)
psql -U postgres -d quan_ly_ktx -f ktx.sql
```

Hoặc dùng pgAdmin 4: tạo database `quan_ly_ktx` → Query Tool → mở và thực thi `ktx.sql`.

> Lưu ý: các cột trạng thái dùng chuỗi **có dấu** khớp check constraint trong `ktx.sql` (ví dụ `"Đã thanh toán"`, `"Chờ xác nhận"`, `"Đã xác nhận"`, `"Thất bại"`, `"Chờ duyệt"`, `"Đã duyệt"`, `"Từ chối"`, `"Vào"`, `"Ra"`).

## 3. Cấu hình connection string

Mặc định trong `src/EduHub.API/appsettings.json`:

```json
"ConnectionStrings": {
  "Default": "Host=localhost;Port=5432;Database=ktx.sql;Username=postgres;Password=123456"
}
```

Khi chạy local, tạo **`src/EduHub.API/appsettings.Development.json`** (file này **giữ ngoài commit**) và trỏ tới DB đã tạo ở bước 2:

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=quan_ly_ktx;Username=postgres;Password=<mật_khẩu_postgres>"
  }
}
```

Cấu hình JWT cũng nằm trong `appsettings.json` (`Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key` tối thiểu 32 ký tự UTF-8, `Jwt:ExpiryMinutes`). Đổi `Jwt:Key` khi deploy.

## 4. Chạy backend

```powershell
dotnet restore EduHub.sln
dotnet build EduHub.sln
dotnet run --project src/EduHub.API
```

- URL mặc định: `http://localhost:5288` (có thể đổi bằng `--urls http://localhost:5000`)
- Swagger UI: `http://localhost:5288/swagger`
- OpenAPI JSON: `http://localhost:5288/openapi/v1.json`
- Kiểm tra DB: `GET /health` → `{ "status": "ok", "database": "quan_ly_ktx", ... }`
- Khi khởi động, ứng dụng tự chạy seed idempotent (không ghi đè dữ liệu đã có).

### Cách gọi API có xác thực

1. `POST /api/auth/login` với `{"email": "...", "matKhau": "123"}` → lấy `accessToken`.
2. Với mọi endpoint ngoài `/api/auth/login`: gửi header `Authorization: Bearer <accessToken>`.
3. Trên Swagger: bấm **Authorize**, dán token (không cần thêm chữ `Bearer`), sau đó **Authorize** → thực thi.

## 5. Tài khoản mẫu

| Email | Vai trò | Mật khẩu |
| --- | --- | --- |
| `admin@a.com` | Quản trị viên | `123` |
| `nv@a.com` | Nhân viên | `123` |
| `sv@a.com` | Sinh viên (SV001) | `123` |
| `sv002@a.com` … `sv006@a.com` | Sinh viên | `123` |

**Phân quyền:**
- `Sinh viên`: chỉ xem/sửa dữ liệu của chính mình (`/me`, `GET /{id}` có kiểm tra ownership → 403 nếu lạ); tự tạo đơn/đề xuất/thanh toán cho mình.
- `Nhân viên`: xem danh sách và xử lý nghiệp vụ (nhập chỉ số, tạo hóa đơn, xác nhận thanh toán, xử lý yêu cầu, duyệt chuyển phòng, check-in/out, ghi nhận ra/vào, gửi thông báo).
- `Quản trị viên`: toàn quyền, gồm xóa và xem `GET /api/nhat-ky-he-thong`.

## 6. Danh sách endpoint chính

### Xác thực & danh mục
| Module | Endpoint chính | Quyền |
| --- | --- | --- |
| Auth | `POST /api/auth/login`, `GET /api/auth/me` | Public / mọi role |
| Catalog | `GET /api/catalog/{cau-hinh-he-thong,nguoi-dung,ho-so-sinh-vien,toa-nha,tang,phong,phong-trong,giuong,don-dang-ky,phan-bo-o,hop-dong,chi-so-dien-nuoc,hoa-don,thanh-toan,yeu-cau-sua-chua,yeu-cau-chuyen-phong,thong-bao,khach-tham,nhat-ky-ra-vao,nhat-ky-he-thong}` | xem danh mục |

### B1–B2: Tài khoản & hồ sơ
| Method & Path | Mô tả | Quyền |
| --- | --- | --- |
| `GET /api/nguoi-dung`, `GET /api/nguoi-dung/{id}` | Danh sách / chi tiết tài khoản | NV/Admin |
| `POST /api/nguoi-dung`, `PUT /api/nguoi-dung/{id}`, `PATCH /api/nguoi-dung/{id}/trang-thai` | Tạo / sửa / khóa-mở tài khoản | Admin |
| `GET /api/ho-so-sinh-vien/me`, `GET /api/ho-so-sinh-vien/{id}` | Hồ sơ của mình / chi tiết | SV (ownership) / NV/Admin |
| `GET /api/ho-so-sinh-vien`, `POST /api/ho-so-sinh-vien`, `PUT /api/ho-so-sinh-vien/{id}`, `DELETE /api/ho-so-sinh-vien/{id}` | Quản lý hồ sơ SV | NV/Admin / Admin (xóa) |

### B3–B4: Chỉ số & hóa đơn
| Method & Path | Mô tả | Quyền |
| --- | --- | --- |
| `GET /api/chi-so-dien-nuoc`, `GET /api/chi-so-dien-nuoc/{id}`, `GET /api/chi-so-dien-nuoc/goi-y-chi-so-cu` | Xem chỉ số, gợi ý chỉ số cũ theo phòng/kỳ | NV/Admin |
| `POST /api/chi-so-dien-nuoc`, `PUT /api/chi-so-dien-nuoc/{id}`, `DELETE /api/chi-so-dien-nuoc/{id}` | Nhập/sửa/xóa chỉ số | NV/Admin / Admin (xóa) |
| `GET /api/hoa-don/me`, `GET /api/hoa-don/{id}` | Hóa đơn của mình / chi tiết | SV (ownership) / NV/Admin |
| `GET /api/hoa-don`, `POST /api/hoa-don`, `PATCH /api/hoa-don/{id}/trang-thai`, `DELETE /api/hoa-don/{id}` | Quản lý hóa đơn; **chia tiền điện/nước đều cho số người thực tế ở trong kỳ** (`PhanBoO` "Đang ở" giao đoạn kỳ), đảm bảo tổng = tiêu thụ × đơn giá | NV/Admin / Admin (xóa) |

### B5: Thanh toán
| Method & Path | Mô tả | Quyền |
| --- | --- | --- |
| `GET /api/thanh-toan/me`, `GET /api/thanh-toan/{id}` | Giao dịch của mình / chi tiết | SV (ownership) / NV/Admin |
| `GET /api/thanh-toan` | Danh sách giao dịch (lọc `sinhVienId`, `hoaDonId`, `trangThai`) | NV/Admin |
| `POST /api/thanh-toan` | Tạo giao dịch + trả `vietQrUrl` (VietQR từ `CauHinhHeThong`) | SV |
| `PATCH /api/thanh-toan/{id}/xac-nhan` | Xác nhận, ghi `nguoiXacNhanId` + `thoiGianThanhToan`, chuyển hóa đơn sang `"Đã thanh toán"` | NV/Admin |
| `PATCH /api/thanh-toan/{id}/tu-choi` | Từ chối, ghi lý do + người xử lý | NV/Admin |

### B6: Yêu cầu dịch vụ
| Method & Path | Mô tả | Quyền |
| --- | --- | --- |
| `GET /api/yeu-cau-sua-chua/me`, `GET /api/yeu-cau-sua-chua`, `GET /api/yeu-cau-sua-chua/{id}`, `POST /api/yeu-cau-sua-chua` | SV xem/tạo yêu cầu của mình; NV/Admin xem tất cả | SV / NV/Admin |
| `PATCH /api/yeu-cau-sua-chua/{id}/xu-ly` | Cập nhật trạng thái, `chiPhi`, `ghiChuXuLy`, `nguoiPhuTrachId` | NV/Admin |
| `DELETE /api/yeu-cau-sua-chua/{id}` | Xóa | Admin |
| `GET /api/yeu-cau-chuyen-phong/me`, `GET /api/yeu-cau-chuyen-phong`, `GET /api/yeu-cau-chuyen-phong/{id}`, `POST /api/yeu-cau-chuyen-phong` | SV xem/tạo yêu cầu chuyển/trả phòng | SV / NV/Admin |
| `PATCH /api/yeu-cau-chuyen-phong/{id}/duyet`, `PATCH /api/yeu-cau-chuyen-phong/{id}/tu-choi` | Duyệt/từ chối, ghi `nguoiDuyetId`, `thoiGianDuyet`, `ghiChuDuyet` | NV/Admin |
| `DELETE /api/yeu-cau-chuyen-phong/{id}` | Xóa | Admin |

### B7: Thông báo, khách thăm, nhật ký ra/vào
| Method & Path | Mô tả | Quyền |
| --- | --- | --- |
| `GET /api/thong-bao/me`, `PATCH /api/thong-bao/{id}/da-doc`, `PATCH /api/thong-bao/me/doc-tat-ca` | Xem thông báo của mình, đánh dấu đã đọc | SV/NV/Admin (ownership) |
| `GET /api/thong-bao`, `POST /api/thong-bao`, `POST /api/thong-bao/nhieu`, `DELETE /api/thong-bao/{id}` | Gửi 1/nhiều thông báo; danh sách; xóa | NV/Admin / Admin (xóa) |
| `GET /api/khach-tham/me`, `GET /api/khach-tham/{id}` | Lịch sử khách thăm của mình | SV (ownership) / NV/Admin |
| `GET /api/khach-tham`, `POST /api/khach-tham`, `PATCH /api/khach-tham/{id}/check-out` | Check-in / check-out khách thăm | NV/Admin |
| `GET /api/nhat-ky-ra-vao/me`, `GET /api/nhat-ky-ra-vao/{id}` | Lịch sử vào/ra của mình (lọc `loai`, `cong`, `tuNgay`, `denNgay`) | SV (ownership) / NV/Admin |
| `GET /api/nhat-ky-ra-vao`, `POST /api/nhat-ky-ra-vao` | Ghi nhận vào/ra, lọc theo `sinhVienId`/thời gian | NV/Admin |

### B8: Nhật ký hệ thống
| Method & Path | Mô tả | Quyền |
| --- | --- | --- |
| `GET /api/nhat-ky-he-thong`, `GET /api/nhat-ky-he-thong/{id}` | Xem audit log (lọc `hanhDong`, `tenBang`, `maBanGhi`, `nguoiThucHienId`, `tuNgay`, `denNgay`, `limit`) | **Admin** |

`NhatKyHeThong` được ghi **tự động** qua EF Core `AuditSaveChangesInterceptor` (đăng ký trong `Program.cs`) cho các thao tác quan trọng: duyệt/từ chối đơn đăng ký, đổi cấu hình hệ thống, xác nhận/từ chối thanh toán, xử lý yêu cầu sửa chữa/chuyển phòng, gửi thông báo, check-in/out khách thăm, ghi nhận ra/vào, nhập chỉ số, cập nhật tài khoản/phòng/giường/phân bổ/hợp đồng. Mỗi bản ghi lưu `nguoiThucHienId`, `hanhDong`, `tenBang`, `maBanGhi`, `chiTiet` (thay đổi trước → sau), `ngayTao`.

## 7. Checklist test end-to-end

Xem [`CHECKLIST_TEST_E2E.md`](CHECKLIST_TEST_E2E.md) cho kịch bản Swagger/Postman từ B1 đến B8 (kèm curl mẫu và kỳ vọng HTTP status).
