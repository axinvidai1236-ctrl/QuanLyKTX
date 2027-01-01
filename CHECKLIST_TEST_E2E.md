# Checklist Test End-to-End (Swagger / Postman) — B1 → B8

Chạy sau khi đã tạo DB từ `ktx.sql`, cấu hình connection string và `dotnet run --project src/EduHub.API` (`http://localhost:5288`, Swagger `/swagger`).

## Chuẩn bị chung

- [ ] `GET /health` → `200`, `status = "ok"`.
- [ ] Mở `http://localhost:5288/swagger` → `POST /api/auth/login` → lấy `accessToken` cho 3 tài khoản:
  - `admin@a.com` / `123` (`Quản trị viên`)
  - `nv@a.com` / `123` (`Nhân viên`)
  - `sv@a.com` / `123` (`Sinh viên` SV001); có thể dùng thêm `sv002@a.com` … `sv006@a.com` để test ownership.
- [ ] Swagger: **Authorize** → dán token → gọi các endpoint có ổ khóa. Postman: thêm header `Authorization: Bearer <accessToken>`.
- [ ] Ghi chú ID mẫu thường dùng (từ `ktx.sql` / seed):
  - Nhân viên: `289edc14-64ae-ff2a-78a7-a0451a99edaf`
  - SV001: `e97494c9-59a6-4489-d9a5-84505a513633`
  - Phòng A-101: `e5becd24-8eb8-5215-cb57-6ecb3b128641`
  - Phân bổ ở của SV001: `dc2dae62-a069-48d9-f21b-4b2ed11ceaca`
  - Lấy ID thực tế qua `GET /api/catalog/...` nếu DB đã thay đổi.

> **Về phần A (tòa nhà / phòng / cấu hình / duyệt đơn / hợp đồng):** các endpoint CRUD của A nằm ở nhánh A và sẽ có sau khi merge. Khi đã merge, làm các bước A4–A8 bên dưới; trên nhánh `b-backend` hiện tại, dùng phòng/phân bổ/hợp đồng có sẵn trong `ktx.sql`.

---

## B1 — Đăng nhập & phân quyền

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 1.1 | `POST /api/auth/login` (`admin@a.com` / `123`) | `200`, có `accessToken`, `vaiTro = "Quản trị viên"` |
| 1.2 | `GET /api/auth/me` với token Admin / NV / SV | `200`, trả đúng thông tin người dùng |
| 1.3 | `GET /api/auth/me` không có token | `401` |
| 1.4 | `POST /api/auth/login` sai mật khẩu | `401`, JSON lỗi rõ ràng |
| 1.5 | SV gọi `GET /api/nguoi-dung` | `403` |
| 1.6 | NV gọi `GET /api/nguoi-dung` | `200` |

## B2 — Tài khoản & hồ sơ sinh viên

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 2.1 | Admin `POST /api/nguoi-dung` tạo tài khoản SV mới | `201`, không trả `matKhauHash` |
| 2.2 | Admin `POST /api/nguoi-dung` dùng email trùng | `400/409` |
| 2.3 | Admin `PUT /api/nguoi-dung/{id}`; `PATCH /api/nguoi-dung/{id}/trang-thai` khóa/mở | `200` |
| 2.4 | SV `GET /api/ho-so-sinh-vien/me` | `200`, đúng hồ sơ mình |
| 2.5 | SV `GET /api/ho-so-sinh-vien/{id_cua_SV_khac}` | `403` (ownership) |
| 2.6 | NV `GET /api/ho-so-sinh-vien`, `GET /api/ho-so-sinh-vien/{id}` | `200` |
| 2.7 | NV `POST /api/ho-so-sinh-vien`, `PUT /api/ho-so-sinh-vien/{id}`; Admin `DELETE` | `201` / `200` / `204` |
| 2.8 | Tài khoản bị khóa đăng nhập | `403/401` |

## (A4–A8, sau khi merge nhánh A) — Cấu hình, phòng, đăng ký, duyệt đơn, hợp đồng

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| A.1 | Admin `GET/PUT /api/cau-hinh-he-thong`: đổi đơn giá điện/nước, `soTaiKhoan`, `tenNganHang`, `soNgayHanHoaDon` | `200`, áp dụng cho hóa đơn/QR; có bản ghi `"Cập nhật cấu hình hệ thống"` trong `NhatKyHeThong` |
| A.2 | Admin/NV CRUD `ToaNha` / `Tang` / `Phong` / `Giuong`; kiểm tra xóa phòng đang có người ở | `201/200`, xóa bị chặn (`400/409`) |
| A.3 | SV `POST /api/don-dang-ky` (phòng/giường trống) và `GET /me` | `201`, `trangThai = "Chờ duyệt"` |
| A.4 | NV `PATCH /api/don-dang-ky/{id}/duyet` | `200`, sinh `PhanBoO`, cập nhật giường/phòng; có log `"Duyệt đơn"` |
| A.5 | NV từ chối đơn khác với lý do; thử duyệt giường đã có người | `200` / bị chặn double-booking |
| A.6 | NV/Admin `GET/POST/PATCH /api/hop-dong` | `200/201`, tự tính hạn hợp đồng & tiền cọc theo cấu hình |

## B3 — Nhập chỉ số điện/nước

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 3.1 | NV `GET /api/chi-so-dien-nuoc/goi-y-chi-so-cu?phongId=<A-101>&ky=2026-12` | `200`, gợi ý chỉ số cu kỳ trước |
| 3.2 | NV `POST /api/chi-so-dien-nuoc` (`phongId`, `kyTinhTien = "2026-12"`, `chiSoDienCu/Moi`, `chiSoNuocCu/Moi`) | `201`, tự tính `soDienTieuThu`/`soNuocTieuThu`, lấy đơn giá từ cấu hình |
| 3.3 | Nhập lại trùng phòng+kỳ, hoặc `chiSoMoi < chiSoCu` | `400/409` |
| 3.4 | SV gọi `POST /api/chi-so-dien-nuoc` | `403` |
| 3.5 | NV `PUT /api/chi-so-dien-nuoc/{id}`; Admin `DELETE` | `200` / `204` |

## B4 — Hóa đơn (chia điện/nước theo số người thực tế trong kỳ)

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 4.1 | NV `POST /api/hoa-don` (`sinhVienId`, `chiSoDienNuocId`, `kyHoaDon = "2026-12"`) | `201`, `tienPhong` + `phiDichVu` đúng cấu hình; `hanThanhToan` tự tính |
| 4.2 | Tạo hóa đơn thứ 2 cho SV khác cùng phòng/kỳ dùng cùng `chiSoDienNuocId` | `201`, cả 2 hóa đơn được **cân chỉnh lại** `tienDien`, `tienNuoc`, `tongTien` |
| 4.3 | Kiểm tra tổng: `SUM(tienDien)` của các hóa đơn phòng/kỳ = `soDienTieuThu × donGiaDien`; tương tự nước | Khớp chính xác (VD: `65 × 3500 = 227500` → `113750 + 113750`) |
| 4.4 | SV `GET /api/hoa-don/me`, `GET /api/hoa-don/{id_cua_minh}` | `200` |
| 4.5 | SV `GET /api/hoa-don`, `GET /api/hoa-don/{id_cua_SV_khac}` | `403` |
| 4.6 | NV `PATCH /api/hoa-don/{id}/trang-thai`; Admin `DELETE /api/hoa-don/{id}` | `200` / `204` |

## B5 — Thanh toán + mã QR + xác nhận

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 5.1 | SV `POST /api/thanh-toan` `{"hoaDonId": "<id>"}` | `201`, `trangThai = "Chờ xác nhận"`, có `maGiaoDich` và `vietQrUrl` (chứa amount/addInfo = `KTX <kỳ> <MSSV>`) |
| 5.2 | SV khác tạo thanh toán cho hóa đơn của SV001 | `403` |
| 5.3 | SV tự `PATCH /api/thanh-toan/{id}/xac-nhan` | `403` |
| 5.4 | NV `PATCH /api/thanh-toan/{id}/xac-nhan` | `200`, `trangThai = "Đã xác nhận"`, có `nguoiXacNhanId`, `thoiGianThanhToan`; `GET /api/hoa-don/{id}` → `"Đã thanh toán"` |
| 5.5 | NV `PATCH /api/thanh-toan/{id_khac}/tu-choi` `{"lyDoTuChoi": "Sai nội dung CK"}` | `200`, `trangThai = "Thất bại"`, có `ghiChu`, `nguoiXacNhanId`, `thoiGianThanhToan` |
| 5.6 | Xác nhận lại giao dịch đã xử lý / tạo giao dịch mới khi đã có giao dịch chờ | `409` |
| 5.7 | SV `GET /api/thanh-toan/me`, `GET /api/thanh-toan/{id}`; NV `GET /api/thanh-toan` | `200`; SV gọi `GET /api/thanh-toan` → `403` |

## B6 — Yêu cầu sửa chữa & chuyển phòng

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 6.1 | SV `POST /api/yeu-cau-sua-chua` (`phongId` đang ở, `tieuDe`, `moTa`, `mucDoUuTien = "Thấp"`) | `201`, `trangThai = "Chờ xử lý"` |
| 6.2 | SV khác `GET /api/yeu-cau-sua-chua/{id}`, hoặc SV tự `PATCH /.../xu-ly` | `403` |
| 6.3 | NV `PATCH /api/yeu-cau-sua-chua/{id}/xu-ly` (`trangThai = "Đang xử lý"`, `chiPhi`, `ghiChuXuLy`) | `200`, có `nguoiPhuTrachId`, `chiPhi`, `ghiChuXuLy` |
| 6.4 | SV `POST /api/yeu-cau-chuyen-phong` (`phanBoHienTaiId`, `loaiYeuCau = "Trả phòng"`, `ngayMongMuon`, `lyDo`) | `201`, `trangThai = "Chờ duyệt"` |
| 6.5 | SV khác `GET /api/yeu-cau-chuyen-phong/{id}`, hoặc SV tự `PATCH /.../duyet` | `403` |
| 6.6 | NV `PATCH /api/yeu-cau-chuyen-phong/{id}/duyet` / `tu-choi` | `200`, `trangThai = "Đã duyệt"` / `"Từ chối"`, có `nguoiDuyetId`, `thoiGianDuyet`, `ghiChuDuyet` |
| 6.7 | Admin `DELETE` một yêu cầu | `204`; NV xóa → `403` |

## B7 — Thông báo, khách thăm, nhật ký ra/vào

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 7.1 | NV `POST /api/thong-bao` (`nguoiDungId`, `tieuDe`, `noiDung`, `loai = "Thông tin"`) | `201`, `daDoc = false`; `loai` sai → `400` |
| 7.2 | Admin `POST /api/thong-bao/nhieu` (`nguoiDungIds: [...]`) | `201`, số bản ghi = số user hợp lệ |
| 7.3 | SV `GET /api/thong-bao/me?daDoc=false` | `200`, chỉ thông báo của mình; `GET /api/thong-bao` → `403` |
| 7.4 | SV khác `GET /api/thong-bao/{id}` hoặc `PATCH /api/thong-bao/{id}/da-doc` | `403` |
| 7.5 | SV `PATCH /api/thong-bao/{id}/da-doc` và `PATCH /api/thong-bao/me/doc-tat-ca` | `200`, `daDoc = true` |
| 7.6 | NV `POST /api/khach-tham` (`sinhVienId`, `hoTenKhach`, `mucDich`) | `201`, `thoiGianVao` có giá trị, `nguoiGhiNhanId` = NV; `thoiGianRa = null` |
| 7.7 | SV `GET /api/khach-tham/me`, SV khác `GET /api/khach-tham/{id}` | `200` / `403` |
| 7.8 | NV `PATCH /api/khach-tham/{id}/check-out` | `200`, có `thoiGianRa`; check-out lần 2 → `409` |
| 7.9 | NV `POST /api/nhat-ky-ra-vao` (`sinhVienId`, `loai = "Vào"`, `cong`) | `201`, `loai` sai → `400`; `KetQua` mặc định `"Thành công"` |
| 7.10 | NV `GET /api/nhat-ky-ra-vao?sinhVienId=...&loai=Vào&tuNgay=...&denNgay=...` | `200`, lọc đúng |
| 7.11 | SV `GET /api/nhat-ky-ra-vao/me`, SV khác `GET /api/nhat-ky-ra-vao/{id}` | `200` / `403` |

## B8 — Nhật ký hệ thống (Audit Log)

| # | Yêu cầu | Kỳ vọng |
| --- | --- | --- |
| 8.1 | Sau các thao tác B1–B7 (và A duyệt đơn / đổi cấu hình nếu đã merge), Admin `GET /api/nhat-ky-he-thong?limit=100` | `200`, thấy các `hanhDong`: `"Duyệt đơn"`, `"Cập nhật cấu hình hệ thống"`, `"Xác nhận thanh toán"`, `"Từ chối thanh toán"`, `"Duyệt yêu cầu chuyển phòng"`, `"Xử lý yêu cầu sửa chữa"`, `"Gửi thông báo"`, `"Check-in khách thăm"`, `"Check-out khách thăm"`, `"Ghi nhận ra/vào cổng"`… |
| 8.2 | Kiểm tra từng bản ghi log | Có `nguoiThucHienId`, `hanhDong`, `tenBang`, `maBanGhi`, `chiTiet` (giá trị cũ → mới), `ngayTao` |
| 8.3 | `GET /api/nhat-ky-he-thong?tenBang=thanh_toan&tuNgay=2026-12-01` | `200`, chỉ trả log bảng `thanh_toan` trong khoảng thời gian |
| 8.4 | `GET /api/nhat-ky-he-thong/{id}` | `200`, khớp bản ghi trong danh sách; ID không tồn tại → `404` |
| 8.5 | NV hoặc SV gọi `GET /api/nhat-ky-he-thong` | `403` (chỉ Quản trị viên) |

---

## Mẫu curl nhanh

```powershell
# 1. Đăng nhập
$login = Invoke-RestMethod http://localhost:5288/api/auth/login -Method Post `
  -ContentType "application/json; charset=utf-8" `
  -Body '{"email":"sv@a.com","matKhau":"123"}'
$h = @{ Authorization = "Bearer $($login.accessToken)" }

# 2. B5: tạo thanh toán (thay <HOA_DON_ID> bằng id lấy từ /api/hoa-don/me)
Invoke-RestMethod http://localhost:5288/api/thanh-toan -Method Post -Headers $h `
  -ContentType "application/json; charset=utf-8" `
  -Body '{"hoaDonId":"<HOA_DON_ID>"}'

# 3. B7: gửi thông báo (dùng token NV/Admin)
Invoke-RestMethod http://localhost:5288/api/thong-bao -Method Post -Headers $hNV `
  -ContentType "application/json; charset=utf-8" `
  -Body '{"nguoiDungId":"<USER_ID>","tieuDe":"Thông báo","noiDung":"Nội dung","loai":"Thông tin"}'

# 4. B8: xem audit log (token Admin)
Invoke-RestMethod "http://localhost:5288/api/nhat-ky-he-thong?limit=50" -Headers $hAdmin
```

## Tiêu chí đạt

- [ ] Chạy được toàn bộ luồng B1 → B8 trên Swagger/Postman không lỗi 5xx.
- [ ] Mọi endpoint đều có `[Authorize(Roles = ...)]`; SV không truy cập được dữ liệu của người khác (403).
- [ ] Tiền điện/nước chia đúng số người thực tế trong kỳ, tổng khớp tiêu thụ × đơn giá.
- [ ] Xác nhận thanh toán cập nhật đủ người/thời gian và chuyển hóa đơn sang `"Đã thanh toán"`.
- [ ] `NhatKyHeThong` ghi nhận đủ thao tác quan trọng và chỉ Admin xem được.
