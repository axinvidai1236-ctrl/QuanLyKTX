-- =============================================================================
-- HỆ THỐNG QUẢN LÝ KÝ TÚC XÁ - CƠ SỞ DỮ LIỆU TIẾNG VIỆT (PostgreSQL / pgAdmin 4)
-- =============================================================================
-- HƯỚNG DẪN CHẠY TRONG pgAdmin 4:
--   Bước 1: Tạo database mới (ví dụ: quan_ly_ktx)
--           (Chuột phải Databases -> Create -> Database... -> nhập quan_ly_ktx -> Save)
--           Hoặc mở Query Tool trên database "postgres" và chạy riêng 1 dòng sau:
--           CREATE DATABASE quan_ly_ktx WITH ENCODING 'UTF8';
--   Bước 2: Chuột phải vào database "quan_ly_ktx" -> chọn "Query Tool"
--   Bước 3: Mở file này (hoặc copy/paste toàn bộ) -> nhấn F5 (Execute)
--
-- Lưu ý:
--   - Không chạy CREATE DATABASE chung với phần tạo bảng bên dưới trong cùng
--     một lần Execute vì pgAdmin 4 không cho phép CREATE DATABASE trong transaction.
--   - File này dùng tên bảng/cột/trạng thái bằng tiếng Việt (phù hợp báo cáo,
--     thiết kế ERD hoặc chạy độc lập trên pgAdmin 4).
--   - Nếu chạy trực tiếp với code backend C# hiện tại (EF Core AppDbContext),
--     hãy dùng file database_pgadmin4.sql (khớp tên bảng/cột của C#).
-- =============================================================================

BEGIN;

-- Xóa các bảng cũ (nếu có) để làm lại sạch từ đầu
DROP TABLE IF EXISTS
    nhat_ky_he_thong,
    nhat_ky_ra_vao,
    khach_tham,
    thong_bao,
    yeu_cau_chuyen_phong,
    yeu_cau_sua_chua,
    thanh_toan,
    hoa_don,
    chi_so_dien_nuoc,
    hop_dong,
    phan_bo_o,
    don_dang_ky,
    giuong,
    phong,
    tang,
    toa_nha,
    ho_so_sinh_vien,
    nguoi_dung,
    cau_hinh_he_thong
CASCADE;

-- =============================================================================
-- PHẦN 1: TẠO BẢNG (19 BẢNG)
-- =============================================================================

-- 1. Cấu hình hệ thống (đơn giá điện nước, kỳ hạn hợp đồng, ngân hàng)
CREATE TABLE IF NOT EXISTS cau_hinh_he_thong (
    id                      UUID            NOT NULL,
    don_gia_dien            NUMERIC(18,2)   NOT NULL DEFAULT 3500.00,
    don_gia_nuoc            NUMERIC(18,2)   NOT NULL DEFAULT 15000.00,
    phi_dich_vu_moi_sv      NUMERIC(18,2)   NOT NULL DEFAULT 50000.00,
    so_thang_dat_coc        NUMERIC(18,2)   NOT NULL DEFAULT 1.00,
    so_thang_hop_dong       INTEGER         NOT NULL DEFAULT 6,
    so_ngay_han_hoa_don     INTEGER         NOT NULL DEFAULT 7,
    ten_ngan_hang           VARCHAR(150),
    so_tai_khoan            VARCHAR(50),
    ten_chu_tai_khoan       VARCHAR(200),
    so_dien_thoai_ho_tro    VARCHAR(30),
    ngay_tao                TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat           TIMESTAMPTZ,
    CONSTRAINT pk_cau_hinh_he_thong PRIMARY KEY (id)
);

-- 2. Người dùng (Sinh viên, Nhân viên, Quản trị viên)
CREATE TABLE IF NOT EXISTS nguoi_dung (
    id              UUID            NOT NULL,
    email           VARCHAR(200)    NOT NULL,
    mat_khau_hash   TEXT            NOT NULL,
    ho_ten          VARCHAR(200)    NOT NULL,
    vai_tro         VARCHAR(20)     NOT NULL,
    dang_hoat_dong  BOOLEAN         NOT NULL DEFAULT TRUE,
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_nguoi_dung PRIMARY KEY (id),
    CONSTRAINT uq_nguoi_dung_email UNIQUE (email),
    CONSTRAINT chk_nguoi_dung_vai_tro CHECK (vai_tro IN ('Sinh viên', 'Nhân viên', 'Quản trị viên'))
);

-- 3. Hồ sơ sinh viên
CREATE TABLE IF NOT EXISTS ho_so_sinh_vien (
    id              UUID            NOT NULL,
    nguoi_dung_id   UUID            NOT NULL,
    ma_sinh_vien    VARCHAR(50)     NOT NULL,
    ngay_sinh       DATE,
    gioi_tinh       VARCHAR(10)     NOT NULL,
    so_dien_thoai   VARCHAR(20)     NOT NULL,
    khoa            VARCHAR(150)    NOT NULL,
    lop             VARCHAR(50)     NOT NULL,
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_ho_so_sinh_vien PRIMARY KEY (id),
    CONSTRAINT uq_ho_so_sinh_vien_nguoi_dung UNIQUE (nguoi_dung_id),
    CONSTRAINT uq_ho_so_sinh_vien_ma_sv UNIQUE (ma_sinh_vien),
    CONSTRAINT fk_ho_so_sv_nguoi_dung FOREIGN KEY (nguoi_dung_id) REFERENCES nguoi_dung (id) ON DELETE CASCADE
);

-- 4. Tòa nhà / Khu KTX
CREATE TABLE IF NOT EXISTS toa_nha (
    id              UUID            NOT NULL,
    ma_toa_nha      VARCHAR(20)     NOT NULL,
    ten_toa_nha     VARCHAR(200)    NOT NULL,
    dia_chi         TEXT,
    dang_hoat_dong  BOOLEAN         NOT NULL DEFAULT TRUE,
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_toa_nha PRIMARY KEY (id),
    CONSTRAINT uq_toa_nha_ma UNIQUE (ma_toa_nha)
);

-- 5. Tầng
CREATE TABLE IF NOT EXISTS tang (
    id              UUID            NOT NULL,
    toa_nha_id      UUID            NOT NULL,
    so_tang         INTEGER         NOT NULL,
    ten_tang        VARCHAR(100),
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_tang PRIMARY KEY (id),
    CONSTRAINT uq_tang_toa_nha_so_tang UNIQUE (toa_nha_id, so_tang),
    CONSTRAINT fk_tang_toa_nha FOREIGN KEY (toa_nha_id) REFERENCES toa_nha (id) ON DELETE CASCADE
);

-- 6. Phòng
CREATE TABLE IF NOT EXISTS phong (
    id              UUID            NOT NULL,
    tang_id         UUID            NOT NULL,
    ma_phong        VARCHAR(30)     NOT NULL,
    loai_phong      VARCHAR(20)     NOT NULL,
    suc_chua        INTEGER         NOT NULL,
    gia_thue_thang  NUMERIC(18,2)   NOT NULL,
    trang_thai      VARCHAR(20)     NOT NULL DEFAULT 'Còn trống',
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_phong PRIMARY KEY (id),
    CONSTRAINT uq_phong_tang_ma_phong UNIQUE (tang_id, ma_phong),
    CONSTRAINT chk_phong_loai CHECK (loai_phong IN ('4 giường', '6 giường', '8 giường')),
    CONSTRAINT chk_phong_suc_chua CHECK (suc_chua IN (4, 6, 8)),
    CONSTRAINT chk_phong_trang_thai CHECK (trang_thai IN ('Còn trống', 'Đã đầy', 'Bảo trì', 'Ngưng hoạt động')),
    CONSTRAINT fk_phong_tang FOREIGN KEY (tang_id) REFERENCES tang (id) ON DELETE CASCADE
);

-- 7. Giường
CREATE TABLE IF NOT EXISTS giuong (
    id              UUID            NOT NULL,
    phong_id        UUID            NOT NULL,
    ma_giuong       VARCHAR(20)     NOT NULL,
    trang_thai      VARCHAR(20)     NOT NULL DEFAULT 'Trống',
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_giuong PRIMARY KEY (id),
    CONSTRAINT uq_giuong_phong_ma_giuong UNIQUE (phong_id, ma_giuong),
    CONSTRAINT chk_giuong_trang_thai CHECK (trang_thai IN ('Trống', 'Đang ở', 'Đã đặt trước', 'Không khả dụng')),
    CONSTRAINT fk_giuong_phong FOREIGN KEY (phong_id) REFERENCES phong (id) ON DELETE CASCADE
);

-- 8. Đơn đăng ký nội trú
CREATE TABLE IF NOT EXISTS don_dang_ky (
    id                      UUID            NOT NULL,
    sinh_vien_id            UUID            NOT NULL,
    phong_mong_muon_id      UUID            NOT NULL,
    giuong_mong_muon_id     UUID,
    trang_thai              VARCHAR(20)     NOT NULL DEFAULT 'Chờ duyệt',
    ghi_chu                 TEXT,
    ly_do_tu_choi           TEXT,
    nguoi_duyet_id          UUID,
    thoi_gian_duyet         TIMESTAMPTZ,
    ngay_tao                TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat           TIMESTAMPTZ,
    CONSTRAINT pk_don_dang_ky PRIMARY KEY (id),
    CONSTRAINT chk_don_dang_ky_trang_thai CHECK (trang_thai IN ('Chờ duyệt', 'Đã duyệt', 'Từ chối', 'Đã hủy')),
    CONSTRAINT fk_don_dk_sinh_vien FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT,
    CONSTRAINT fk_don_dk_phong FOREIGN KEY (phong_mong_muon_id) REFERENCES phong (id) ON DELETE RESTRICT,
    CONSTRAINT fk_don_dk_giuong FOREIGN KEY (giuong_mong_muon_id) REFERENCES giuong (id) ON DELETE RESTRICT,
    CONSTRAINT fk_don_dk_nguoi_duyet FOREIGN KEY (nguoi_duyet_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT
);

-- 9. Phân bổ ở (Sinh viên đang ở giường nào)
CREATE TABLE IF NOT EXISTS phan_bo_o (
    id              UUID            NOT NULL,
    sinh_vien_id    UUID            NOT NULL,
    giuong_id       UUID            NOT NULL,
    ngay_bat_dau    DATE            NOT NULL,
    ngay_ket_thuc   DATE,
    trang_thai      VARCHAR(20)     NOT NULL DEFAULT 'Đang ở',
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_phan_bo_o PRIMARY KEY (id),
    CONSTRAINT chk_phan_bo_o_trang_thai CHECK (trang_thai IN ('Đang ở', 'Đã kết thúc')),
    CONSTRAINT fk_phan_bo_sinh_vien FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT,
    CONSTRAINT fk_phan_bo_giuong FOREIGN KEY (giuong_id) REFERENCES giuong (id) ON DELETE RESTRICT
);

-- 10. Hợp đồng nội trú
CREATE TABLE IF NOT EXISTS hop_dong (
    id                  UUID            NOT NULL,
    sinh_vien_id        UUID            NOT NULL,
    phan_bo_o_id        UUID            NOT NULL,
    so_hop_dong         VARCHAR(50)     NOT NULL,
    ngay_bat_dau        DATE            NOT NULL,
    ngay_ket_thuc       DATE            NOT NULL,
    tien_phong_thang    NUMERIC(18,2)   NOT NULL,
    tien_coc            NUMERIC(18,2)   NOT NULL,
    trang_thai          VARCHAR(20)     NOT NULL DEFAULT 'Hiệu lực',
    ngay_tao            TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat       TIMESTAMPTZ,
    CONSTRAINT pk_hop_dong PRIMARY KEY (id),
    CONSTRAINT uq_hop_dong_so UNIQUE (so_hop_dong),
    CONSTRAINT uq_hop_dong_phan_bo UNIQUE (phan_bo_o_id),
    CONSTRAINT chk_hop_dong_trang_thai CHECK (trang_thai IN ('Hiệu lực', 'Hết hạn', 'Đã chấm dứt')),
    CONSTRAINT fk_hop_dong_sinh_vien FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT,
    CONSTRAINT fk_hop_dong_phan_bo FOREIGN KEY (phan_bo_o_id) REFERENCES phan_bo_o (id) ON DELETE RESTRICT
);

-- 11. Chỉ số điện nước theo phòng & kỳ
CREATE TABLE IF NOT EXISTS chi_so_dien_nuoc (
    id                  UUID            NOT NULL,
    phong_id            UUID            NOT NULL,
    ky_tinh_tien        VARCHAR(7)      NOT NULL, -- Định dạng YYYY-MM
    chi_so_dien_cu      INTEGER         NOT NULL,
    chi_so_dien_moi     INTEGER         NOT NULL,
    so_dien_tieu_thu    INTEGER         NOT NULL,
    don_gia_dien        NUMERIC(18,2)   NOT NULL,
    chi_so_nuoc_cu      INTEGER         NOT NULL,
    chi_so_nuoc_moi     INTEGER         NOT NULL,
    so_nuoc_tieu_thu    INTEGER         NOT NULL,
    don_gia_nuoc        NUMERIC(18,2)   NOT NULL,
    nguoi_ghi_id        UUID            NOT NULL,
    ngay_tao            TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat       TIMESTAMPTZ,
    CONSTRAINT pk_chi_so_dien_nuoc PRIMARY KEY (id),
    CONSTRAINT uq_chi_so_phong_ky UNIQUE (phong_id, ky_tinh_tien),
    CONSTRAINT fk_chi_so_phong FOREIGN KEY (phong_id) REFERENCES phong (id) ON DELETE CASCADE,
    CONSTRAINT fk_chi_so_nguoi_ghi FOREIGN KEY (nguoi_ghi_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT
);

-- 12. Hóa đơn hàng tháng
CREATE TABLE IF NOT EXISTS hoa_don (
    id                      UUID            NOT NULL,
    sinh_vien_id            UUID            NOT NULL,
    hop_dong_id             UUID,
    chi_so_dien_nuoc_id     UUID,
    ky_hoa_don              VARCHAR(7)      NOT NULL, -- Định dạng YYYY-MM
    tien_phong              NUMERIC(18,2)   NOT NULL,
    tien_dien               NUMERIC(18,2)   NOT NULL,
    tien_nuoc               NUMERIC(18,2)   NOT NULL,
    phi_dich_vu             NUMERIC(18,2)   NOT NULL,
    tong_tien               NUMERIC(18,2)   NOT NULL,
    han_thanh_toan          DATE            NOT NULL,
    trang_thai              VARCHAR(25)     NOT NULL DEFAULT 'Chưa thanh toán',
    ngay_tao                TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat           TIMESTAMPTZ,
    CONSTRAINT pk_hoa_don PRIMARY KEY (id),
    CONSTRAINT chk_hoa_don_trang_thai CHECK (trang_thai IN ('Chưa thanh toán', 'Đã thanh toán', 'Quá hạn', 'Đã hủy')),
    CONSTRAINT fk_hoa_don_sinh_vien FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT,
    CONSTRAINT fk_hoa_don_hop_dong FOREIGN KEY (hop_dong_id) REFERENCES hop_dong (id) ON DELETE RESTRICT,
    CONSTRAINT fk_hoa_don_chi_so FOREIGN KEY (chi_so_dien_nuoc_id) REFERENCES chi_so_dien_nuoc (id) ON DELETE RESTRICT
);

-- 13. Thanh toán
CREATE TABLE IF NOT EXISTS thanh_toan (
    id                      UUID            NOT NULL,
    hoa_don_id              UUID            NOT NULL,
    so_tien                 NUMERIC(18,2)   NOT NULL,
    phuong_thuc             VARCHAR(25)     NOT NULL,
    trang_thai              VARCHAR(20)     NOT NULL DEFAULT 'Chờ xác nhận',
    ma_giao_dich            VARCHAR(100),
    ghi_chu                 TEXT,
    thoi_gian_thanh_toan    TIMESTAMPTZ,
    nguoi_xac_nhan_id       UUID,
    ngay_tao                TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat           TIMESTAMPTZ,
    CONSTRAINT pk_thanh_toan PRIMARY KEY (id),
    CONSTRAINT chk_thanh_toan_phuong_thuc CHECK (phuong_thuc IN ('Tiền mặt', 'Chuyển khoản', 'Trực tuyến')),
    CONSTRAINT chk_thanh_toan_trang_thai CHECK (trang_thai IN ('Chờ xác nhận', 'Đã xác nhận', 'Thất bại')),
    CONSTRAINT fk_thanh_toan_hoa_don FOREIGN KEY (hoa_don_id) REFERENCES hoa_don (id) ON DELETE CASCADE,
    CONSTRAINT fk_thanh_toan_nguoi_xn FOREIGN KEY (nguoi_xac_nhan_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT
);

-- 14. Yêu cầu sửa chữa / bảo trì
CREATE TABLE IF NOT EXISTS yeu_cau_sua_chua (
    id                      UUID            NOT NULL,
    sinh_vien_id            UUID            NOT NULL,
    phong_id                UUID            NOT NULL,
    tieu_de                 VARCHAR(200)    NOT NULL,
    mo_ta                   TEXT            NOT NULL,
    muc_do_uu_tien          VARCHAR(20)     NOT NULL DEFAULT 'Trung bình',
    trang_thai              VARCHAR(20)     NOT NULL DEFAULT 'Chờ xử lý',
    nguoi_phu_trach_id      UUID,
    ghi_chu_xu_ly           TEXT,
    chi_phi                 NUMERIC(18,2)   NOT NULL DEFAULT 0.00,
    thoi_gian_hoan_thanh    TIMESTAMPTZ,
    danh_sach_anh_json      TEXT,
    ngay_tao                TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat           TIMESTAMPTZ,
    CONSTRAINT pk_yeu_cau_sua_chua PRIMARY KEY (id),
    CONSTRAINT chk_sua_chua_uu_tien CHECK (muc_do_uu_tien IN ('Thấp', 'Trung bình', 'Cao')),
    CONSTRAINT chk_sua_chua_trang_thai CHECK (trang_thai IN ('Chờ xử lý', 'Đang xử lý', 'Hoàn thành', 'Đã hủy')),
    CONSTRAINT fk_sua_chua_sinh_vien FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT,
    CONSTRAINT fk_sua_chua_phong FOREIGN KEY (phong_id) REFERENCES phong (id) ON DELETE RESTRICT,
    CONSTRAINT fk_sua_chua_phu_trach FOREIGN KEY (nguoi_phu_trach_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT
);

-- 15. Yêu cầu chuyển phòng / trả phòng
CREATE TABLE IF NOT EXISTS yeu_cau_chuyen_phong (
    id                      UUID            NOT NULL,
    sinh_vien_id            UUID            NOT NULL,
    phan_bo_hien_tai_id     UUID            NOT NULL,
    loai_yeu_cau            VARCHAR(20)     NOT NULL,
    phong_mong_muon_id      UUID,
    giuong_mong_muon_id     UUID,
    ngay_mong_muon          DATE            NOT NULL,
    ly_do                   TEXT,
    trang_thai              VARCHAR(20)     NOT NULL DEFAULT 'Chờ duyệt',
    ghi_chu_duyet           TEXT,
    nguoi_duyet_id          UUID,
    thoi_gian_duyet         TIMESTAMPTZ,
    ngay_tao                TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat           TIMESTAMPTZ,
    CONSTRAINT pk_yeu_cau_chuyen_phong PRIMARY KEY (id),
    CONSTRAINT chk_chuyen_phong_loai CHECK (loai_yeu_cau IN ('Chuyển phòng', 'Trả phòng')),
    CONSTRAINT chk_chuyen_phong_trang_thai CHECK (trang_thai IN ('Chờ duyệt', 'Đã duyệt', 'Từ chối', 'Đã hủy')),
    CONSTRAINT fk_chuyen_phong_sv FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT,
    CONSTRAINT fk_chuyen_phong_pb_ht FOREIGN KEY (phan_bo_hien_tai_id) REFERENCES phan_bo_o (id) ON DELETE RESTRICT,
    CONSTRAINT fk_chuyen_phong_phong FOREIGN KEY (phong_mong_muon_id) REFERENCES phong (id) ON DELETE RESTRICT,
    CONSTRAINT fk_chuyen_phong_giuong FOREIGN KEY (giuong_mong_muon_id) REFERENCES giuong (id) ON DELETE RESTRICT,
    CONSTRAINT fk_chuyen_phong_nguoi_duyet FOREIGN KEY (nguoi_duyet_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT
);

-- 16. Thông báo
CREATE TABLE IF NOT EXISTS thong_bao (
    id              UUID            NOT NULL,
    nguoi_dung_id   UUID            NOT NULL,
    tieu_de         VARCHAR(200)    NOT NULL,
    noi_dung        VARCHAR(1000)   NOT NULL,
    loai            VARCHAR(20)     NOT NULL DEFAULT 'Thông tin',
    da_doc          BOOLEAN         NOT NULL DEFAULT FALSE,
    duong_dan       TEXT,
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_thong_bao PRIMARY KEY (id),
    CONSTRAINT chk_thong_bao_loai CHECK (loai IN ('Thông tin', 'Thành công', 'Cảnh báo', 'Lỗi')),
    CONSTRAINT fk_thong_bao_nguoi_dung FOREIGN KEY (nguoi_dung_id) REFERENCES nguoi_dung (id) ON DELETE CASCADE
);

-- 17. Khách thăm
CREATE TABLE IF NOT EXISTS khach_tham (
    id                      UUID            NOT NULL,
    sinh_vien_id            UUID            NOT NULL,
    ho_ten_khach            VARCHAR(200)    NOT NULL,
    so_dien_thoai_khach     VARCHAR(20),
    so_cccd                 VARCHAR(30),
    muc_dich                VARCHAR(300)    NOT NULL,
    thoi_gian_vao           TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    thoi_gian_ra            TIMESTAMPTZ,
    nguoi_ghi_nhan_id       UUID,
    ngay_tao                TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat           TIMESTAMPTZ,
    CONSTRAINT pk_khach_tham PRIMARY KEY (id),
    CONSTRAINT fk_khach_tham_sv FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT,
    CONSTRAINT fk_khach_tham_nguoi_ghi FOREIGN KEY (nguoi_ghi_nhan_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT
);

-- 18. Nhật ký ra vào cổng
CREATE TABLE IF NOT EXISTS nhat_ky_ra_vao (
    id              UUID            NOT NULL,
    sinh_vien_id    UUID            NOT NULL,
    thoi_gian       TIMESTAMPTZ     NOT NULL,
    loai            VARCHAR(10)     NOT NULL,
    cong            VARCHAR(100)    NOT NULL,
    ket_qua         VARCHAR(100)    NOT NULL,
    du_lieu_goc     TEXT,
    ngay_tao        TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat   TIMESTAMPTZ,
    CONSTRAINT pk_nhat_ky_ra_vao PRIMARY KEY (id),
    CONSTRAINT chk_ra_vao_loai CHECK (loai IN ('Vào', 'Ra')),
    CONSTRAINT fk_ra_vao_sinh_vien FOREIGN KEY (sinh_vien_id) REFERENCES nguoi_dung (id) ON DELETE RESTRICT
);

-- 19. Nhật ký hệ thống (Audit Log)
CREATE TABLE IF NOT EXISTS nhat_ky_he_thong (
    id                  UUID            NOT NULL,
    nguoi_thuc_hien_id  UUID,
    hanh_dong           VARCHAR(100)    NOT NULL,
    ten_bang            VARCHAR(100)    NOT NULL,
    ma_ban_ghi          VARCHAR(100)    NOT NULL,
    chi_tiet            TEXT,
    ngay_tao            TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    ngay_cap_nhat       TIMESTAMPTZ,
    CONSTRAINT pk_nhat_ky_he_thong PRIMARY KEY (id)
);

-- Mô tả bảng hiển thị trong pgAdmin 4
COMMENT ON TABLE cau_hinh_he_thong     IS 'Cấu hình đơn giá điện, nước, phí dịch vụ, kỳ hạn hợp đồng và thông tin thanh toán';
COMMENT ON TABLE nguoi_dung            IS 'Tài khoản người dùng hệ thống (Sinh viên, Nhân viên, Quản trị viên)';
COMMENT ON TABLE ho_so_sinh_vien       IS 'Thông tin hồ sơ chi tiết của sinh viên';
COMMENT ON TABLE toa_nha               IS 'Danh mục tòa nhà / khu ký túc xá';
COMMENT ON TABLE tang                  IS 'Danh mục tầng thuộc từng tòa nhà';
COMMENT ON TABLE phong                 IS 'Danh mục phòng ở và đơn giá thuê hàng tháng';
COMMENT ON TABLE giuong                IS 'Danh mục giường trong từng phòng';
COMMENT ON TABLE don_dang_ky           IS 'Đơn đăng ký chỗ ở ký túc xá của sinh viên';
COMMENT ON TABLE phan_bo_o             IS 'Lịch sử và trạng thái phân bổ giường cho sinh viên';
COMMENT ON TABLE hop_dong              IS 'Hợp đồng nội trú ký túc xá';
COMMENT ON TABLE chi_so_dien_nuoc      IS 'Chỉ số điện, nước tiêu thụ theo phòng và kỳ thanh toán';
COMMENT ON TABLE hoa_don               IS 'Hóa đơn tiền phòng, điện, nước, dịch vụ hàng tháng';
COMMENT ON TABLE thanh_toan            IS 'Giao dịch thanh toán hóa đơn của sinh viên';
COMMENT ON TABLE yeu_cau_sua_chua      IS 'Yêu cầu sửa chữa cơ sở vật chất phòng ở';
COMMENT ON TABLE yeu_cau_chuyen_phong  IS 'Yêu cầu chuyển phòng hoặc trả phòng trước hạn';
COMMENT ON TABLE thong_bao             IS 'Thông báo gửi tới người dùng';
COMMENT ON TABLE khach_tham            IS 'Nhật ký đăng ký khách đến thăm sinh viên';
COMMENT ON TABLE nhat_ky_ra_vao        IS 'Nhật ký ra vào cổng ký túc xá của sinh viên';
COMMENT ON TABLE nhat_ky_he_thong      IS 'Nhật ký kiểm toán các thao tác quan trọng trong hệ thống';

-- =============================================================================
-- PHẦN 2: TẠO CHỈ MỤC (INDEXES)
-- =============================================================================

CREATE INDEX IF NOT EXISTS idx_don_dang_ky_trang_thai_ngay_tao      ON don_dang_ky (trang_thai, ngay_tao);
CREATE INDEX IF NOT EXISTS idx_don_dang_ky_sinh_vien                ON don_dang_ky (sinh_vien_id);
CREATE INDEX IF NOT EXISTS idx_don_dang_ky_phong                    ON don_dang_ky (phong_mong_muon_id);
CREATE INDEX IF NOT EXISTS idx_don_dang_ky_giuong                   ON don_dang_ky (giuong_mong_muon_id);
CREATE INDEX IF NOT EXISTS idx_don_dang_ky_nguoi_duyet              ON don_dang_ky (nguoi_duyet_id);

CREATE INDEX IF NOT EXISTS idx_phan_bo_o_sinh_vien_trang_thai       ON phan_bo_o (sinh_vien_id, trang_thai);
CREATE INDEX IF NOT EXISTS idx_phan_bo_o_giuong_trang_thai          ON phan_bo_o (giuong_id, trang_thai);

CREATE INDEX IF NOT EXISTS idx_hop_dong_sinh_vien                   ON hop_dong (sinh_vien_id);

CREATE INDEX IF NOT EXISTS idx_hoa_don_sv_trang_thai_han            ON hoa_don (sinh_vien_id, trang_thai, han_thanh_toan);
CREATE INDEX IF NOT EXISTS idx_hoa_don_hop_dong                     ON hoa_don (hop_dong_id);
CREATE INDEX IF NOT EXISTS idx_hoa_don_chi_so                       ON hoa_don (chi_so_dien_nuoc_id);

CREATE INDEX IF NOT EXISTS idx_thanh_toan_hoa_don                   ON thanh_toan (hoa_don_id);
CREATE INDEX IF NOT EXISTS idx_thanh_toan_nguoi_xn                  ON thanh_toan (nguoi_xac_nhan_id);
CREATE UNIQUE INDEX IF NOT EXISTS idx_thanh_toan_ma_giao_dich       ON thanh_toan (ma_giao_dich) WHERE ma_giao_dich IS NOT NULL;

CREATE INDEX IF NOT EXISTS idx_sua_chua_trang_thai_ngay_tao         ON yeu_cau_sua_chua (trang_thai, ngay_tao);
CREATE INDEX IF NOT EXISTS idx_sua_chua_sinh_vien                   ON yeu_cau_sua_chua (sinh_vien_id);
CREATE INDEX IF NOT EXISTS idx_sua_chua_phong                       ON yeu_cau_sua_chua (phong_id);
CREATE INDEX IF NOT EXISTS idx_sua_chua_nguoi_phu_trach             ON yeu_cau_sua_chua (nguoi_phu_trach_id);

CREATE INDEX IF NOT EXISTS idx_chuyen_phong_trang_thai_ngay_tao     ON yeu_cau_chuyen_phong (trang_thai, ngay_tao);
CREATE INDEX IF NOT EXISTS idx_chuyen_phong_sinh_vien_trang_thai    ON yeu_cau_chuyen_phong (sinh_vien_id, trang_thai);
CREATE INDEX IF NOT EXISTS idx_chuyen_phong_phan_bo_ht              ON yeu_cau_chuyen_phong (phan_bo_hien_tai_id);

CREATE INDEX IF NOT EXISTS idx_thong_bao_nguoi_dung_da_doc          ON thong_bao (nguoi_dung_id, da_doc, ngay_tao);
CREATE INDEX IF NOT EXISTS idx_khach_tham_sinh_vien_vao             ON khach_tham (sinh_vien_id, thoi_gian_vao);
CREATE INDEX IF NOT EXISTS idx_ra_vao_sinh_vien_thoi_gian           ON nhat_ky_ra_vao (sinh_vien_id, thoi_gian);
CREATE INDEX IF NOT EXISTS idx_nhat_ky_bang_ban_ghi                 ON nhat_ky_he_thong (ten_bang, ma_ban_ghi, ngay_tao);

-- =============================================================================
-- PHẦN 3: DỮ LIỆU MẪU (SEED DATA)
-- Mật khẩu mặc định của tất cả tài khoản là: 123
-- =============================================================================

-- Cấu hình hệ thống
INSERT INTO cau_hinh_he_thong (
    id, don_gia_dien, don_gia_nuoc, phi_dich_vu_moi_sv,
    so_thang_dat_coc, so_thang_hop_dong, so_ngay_han_hoa_don,
    ten_ngan_hang, so_tai_khoan, ten_chu_tai_khoan, so_dien_thoai_ho_tro, ngay_tao
) VALUES (
    'e96f2f67-c46f-52b6-5bf5-714176634fab', 3500.00, 15000.00, 50000.00,
    1.00, 6, 7,
    'Vietcombank', '0123456789', 'TRUNG TAM QUAN LY KY TUC XA', '1900 1234', NOW()
) ON CONFLICT DO NOTHING;

-- Người dùng (Mật khẩu mặc định: 123)
INSERT INTO nguoi_dung (id, email, mat_khau_hash, ho_ten, vai_tro, dang_hoat_dong, ngay_tao) VALUES
    ('628a7a6f-fcb2-6869-109a-e97d6cda8795', 'admin@a.com', '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Quản trị viên', 'Quản trị viên', true, NOW()),
    ('289edc14-64ae-ff2a-78a7-a0451a99edaf', 'nv@a.com',    '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Nhân viên KTX', 'Nhân viên',     true, NOW()),
    ('06b578c6-19cc-cde9-dc0e-daad32710790', 'nv2@a.com',   '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Lê Thị Cúc',    'Nhân viên',     true, NOW()),
    ('e97494c9-59a6-4489-d9a5-84505a513633', 'sv@a.com',    '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Nguyễn Văn A',  'Sinh viên',     true, NOW()),
    ('cd815d12-1a1a-3232-88fe-8e72af8f7cca', 'sv002@a.com', '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Trần Thị B',    'Sinh viên',     true, NOW()),
    ('9204ecba-0ce1-b01c-4e7f-5816afb76339', 'sv003@a.com', '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Phạm Minh C',   'Sinh viên',     true, NOW()),
    ('f8b6e55d-4a95-2b28-4748-b9a9b197915a', 'sv004@a.com', '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Hoàng Thu D',   'Sinh viên',     true, NOW()),
    ('4237752c-b495-8c87-0a01-204ed99282e7', 'sv005@a.com', '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Đỗ Quang E',    'Sinh viên',     true, NOW()),
    ('42974121-e78c-b863-3723-b6a895f6d3f6', 'sv006@a.com', '$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6', 'Vũ Mai F',      'Sinh viên',     true, NOW())
ON CONFLICT DO NOTHING;

-- Hồ sơ sinh viên
INSERT INTO ho_so_sinh_vien (id, nguoi_dung_id, ma_sinh_vien, ngay_sinh, gioi_tinh, so_dien_thoai, khoa, lop, ngay_tao) VALUES
    ('f5143236-1a97-5e3b-61dd-6eda78dab49b', 'e97494c9-59a6-4489-d9a5-84505a513633', 'SV001', DATE '2003-05-12', 'Nam', '0900000001', 'Công nghệ thông tin', 'DH21IT', NOW()),
    ('0015e278-d131-5638-6ca4-72a896127897', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', 'SV002', DATE '2003-05-12', 'Nữ',  '0900000002', 'Kinh tế',             'DH21KT', NOW()),
    ('efdadbf2-284d-93c6-8c13-9921bbae5ee8', '9204ecba-0ce1-b01c-4e7f-5816afb76339', 'SV003', DATE '2003-05-12', 'Nam', '0900000003', 'Cơ khí',              'DH22CK', NOW()),
    ('21cf6ad6-080a-e218-db7a-2c9f4e3bd870', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', 'SV004', DATE '2003-05-12', 'Nữ',  '0900000004', 'Ngoại ngữ',           'DH22NN', NOW()),
    ('89598641-9151-ae6d-a83d-9586af42aaef', '4237752c-b495-8c87-0a01-204ed99282e7', 'SV005', DATE '2003-05-12', 'Nam', '0900000005', 'Điện tử',             'DH23DT', NOW()),
    ('30d44eeb-861b-f744-2f5e-9c9cf02c9d04', '42974121-e78c-b863-3723-b6a895f6d3f6', 'SV006', DATE '2003-05-12', 'Nữ',  '0900000006', 'Luật',                'DH23LU', NOW())
ON CONFLICT DO NOTHING;

-- Tòa nhà
INSERT INTO toa_nha (id, ma_toa_nha, ten_toa_nha, dia_chi, dang_hoat_dong, ngay_tao) VALUES
    ('673adb8a-8b62-2682-acd6-b6214b2dba3f', 'A', 'Khu A - Nam',     'Số 1, Khu đô thị Đại học', true, NOW()),
    ('83b03cd1-0d15-2987-74f6-ca84a9b05507', 'B', 'Khu B - Nữ',      'Số 1, Khu đô thị Đại học', true, NOW()),
    ('7944a1ae-5657-60ff-b5a1-05d306df0029', 'C', 'Khu C - Hỗn hợp', 'Số 1, Khu đô thị Đại học', true, NOW())
ON CONFLICT DO NOTHING;

-- Tầng
INSERT INTO tang (id, toa_nha_id, so_tang, ten_tang, ngay_tao) VALUES
    ('fec3eb5d-90ff-abaa-4ef0-aacb440d6153', '673adb8a-8b62-2682-acd6-b6214b2dba3f', 1, 'Tầng 1', NOW()),
    ('f3014c7c-c961-03dd-89bf-f08e4f999c38', '673adb8a-8b62-2682-acd6-b6214b2dba3f', 2, 'Tầng 2', NOW()),
    ('bb0e4537-bb19-ae33-5486-0f311e3c0e4b', '673adb8a-8b62-2682-acd6-b6214b2dba3f', 3, 'Tầng 3', NOW()),
    ('36b4c30d-ed59-fca3-a533-f2647d97bd58', '83b03cd1-0d15-2987-74f6-ca84a9b05507', 1, 'Tầng 1', NOW()),
    ('56d33a20-3e55-2f95-72d0-8d4eba6cd8ef', '83b03cd1-0d15-2987-74f6-ca84a9b05507', 2, 'Tầng 2', NOW()),
    ('0664a762-2d2a-7c71-a4b3-385d080b9acb', '83b03cd1-0d15-2987-74f6-ca84a9b05507', 3, 'Tầng 3', NOW()),
    ('13693a8c-0dfc-6443-1d07-2f56680d78fc', '7944a1ae-5657-60ff-b5a1-05d306df0029', 1, 'Tầng 1', NOW()),
    ('06eaf3e5-830b-c307-76e9-4faf1b5ee5d0', '7944a1ae-5657-60ff-b5a1-05d306df0029', 2, 'Tầng 2', NOW())
ON CONFLICT DO NOTHING;

-- Phòng
INSERT INTO phong (id, tang_id, ma_phong, loai_phong, suc_chua, gia_thue_thang, trang_thai, ngay_tao) VALUES
    ('e5becd24-8eb8-5215-cb57-6ecb3b128641', 'fec3eb5d-90ff-abaa-4ef0-aacb440d6153', 'A-101', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('5ad03641-09dc-4131-f069-e3a04bc60ad3', 'fec3eb5d-90ff-abaa-4ef0-aacb440d6153', 'A-102', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'fec3eb5d-90ff-abaa-4ef0-aacb440d6153', 'A-103', '8 giường', 8, 400000.00, 'Còn trống', NOW()),
    ('7a83fc8f-0df6-2c24-5197-c26433fc921c', 'fec3eb5d-90ff-abaa-4ef0-aacb440d6153', 'A-104', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('f7e80daf-c9b3-48f6-b826-025f1d43e5e5', 'f3014c7c-c961-03dd-89bf-f08e4f999c38', 'A-201', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('87833861-5ae2-d46e-ee0c-8a15a6595c96', 'f3014c7c-c961-03dd-89bf-f08e4f999c38', 'A-202', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'f3014c7c-c961-03dd-89bf-f08e4f999c38', 'A-203', '8 giường', 8, 400000.00, 'Còn trống', NOW()),
    ('5af0084a-b006-92d2-d4fb-7b2d80e3e69a', 'f3014c7c-c961-03dd-89bf-f08e4f999c38', 'A-204', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('7ac02376-81c2-c51f-7f89-e3c52db9d1fc', 'bb0e4537-bb19-ae33-5486-0f311e3c0e4b', 'A-301', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('5677e274-04d9-e499-9869-293ee61dc376', 'bb0e4537-bb19-ae33-5486-0f311e3c0e4b', 'A-302', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('3bef3461-593f-187e-ba87-66526369804f', 'bb0e4537-bb19-ae33-5486-0f311e3c0e4b', 'A-303', '8 giường', 8, 400000.00, 'Còn trống', NOW()),
    ('ed829f78-248a-8d2d-157b-949b874f7186', 'bb0e4537-bb19-ae33-5486-0f311e3c0e4b', 'A-304', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('fbe2c397-7bc2-9545-8aeb-119af66d6f27', '36b4c30d-ed59-fca3-a533-f2647d97bd58', 'B-101', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('b25e61d9-d9c8-c3e4-a765-7568b3398d68', '36b4c30d-ed59-fca3-a533-f2647d97bd58', 'B-102', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('1487175c-ed68-d8c5-9fd5-47030d93c1c9', '36b4c30d-ed59-fca3-a533-f2647d97bd58', 'B-103', '8 giường', 8, 400000.00, 'Còn trống', NOW()),
    ('b79e5c62-a036-e1fb-724f-5c29e887af36', '36b4c30d-ed59-fca3-a533-f2647d97bd58', 'B-104', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('3f71c005-3b63-d38f-b9c4-33123b6a57ff', '56d33a20-3e55-2f95-72d0-8d4eba6cd8ef', 'B-201', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('7fcf3d76-495a-d230-7926-7e7f5498dc5e', '56d33a20-3e55-2f95-72d0-8d4eba6cd8ef', 'B-202', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('55c2a004-0831-15cc-ebab-e7c6c0127da0', '56d33a20-3e55-2f95-72d0-8d4eba6cd8ef', 'B-203', '8 giường', 8, 400000.00, 'Còn trống', NOW()),
    ('94accb00-dad3-e154-9d06-b2e213fb7176', '56d33a20-3e55-2f95-72d0-8d4eba6cd8ef', 'B-204', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('d8c31704-0e61-9fbd-23a5-9955e3039c6c', '0664a762-2d2a-7c71-a4b3-385d080b9acb', 'B-301', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('4afc46b0-603e-2b9b-6ab2-573cad30d17e', '0664a762-2d2a-7c71-a4b3-385d080b9acb', 'B-302', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('9fb78dcd-0935-6258-9868-0100c5137925', '0664a762-2d2a-7c71-a4b3-385d080b9acb', 'B-303', '8 giường', 8, 400000.00, 'Còn trống', NOW()),
    ('786abf22-5247-3381-8506-8eb0438e99b2', '0664a762-2d2a-7c71-a4b3-385d080b9acb', 'B-304', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('32accd47-bfbd-807a-9f90-282806c8673f', '13693a8c-0dfc-6443-1d07-2f56680d78fc', 'C-101', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('82af5ae7-bd07-d673-2a80-02ad445f5775', '13693a8c-0dfc-6443-1d07-2f56680d78fc', 'C-102', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('c762b6f5-521d-6181-71a5-a48b9b4d854e', '13693a8c-0dfc-6443-1d07-2f56680d78fc', 'C-103', '8 giường', 8, 400000.00, 'Còn trống', NOW()),
    ('b6e936cd-661a-6f6d-3b26-588f6c584c27', '06eaf3e5-830b-c307-76e9-4faf1b5ee5d0', 'C-201', '4 giường', 4, 700000.00, 'Còn trống', NOW()),
    ('0bfd1300-82fc-75d3-87a4-fdb1a91a96e6', '06eaf3e5-830b-c307-76e9-4faf1b5ee5d0', 'C-202', '6 giường', 6, 500000.00, 'Còn trống', NOW()),
    ('5fb3a965-0533-b0de-5275-892be7e23a5f', '06eaf3e5-830b-c307-76e9-4faf1b5ee5d0', 'C-203', '8 giường', 8, 400000.00, 'Còn trống', NOW())
ON CONFLICT DO NOTHING;

-- Giường
INSERT INTO giuong (id, phong_id, ma_giuong, trang_thai, ngay_tao) VALUES
    ('f6148a4b-2292-d40f-982e-acc11960d599', 'e5becd24-8eb8-5215-cb57-6ecb3b128641', 'G01', 'Đang ở', NOW()),
    ('246b78d6-ebe3-6ddb-f52c-f02ba282dc6c', 'e5becd24-8eb8-5215-cb57-6ecb3b128641', 'G02', 'Trống', NOW()),
    ('bf9dc785-8312-79c0-0efe-57efb01d5173', 'e5becd24-8eb8-5215-cb57-6ecb3b128641', 'G03', 'Trống', NOW()),
    ('2b12947c-9357-6b5c-e582-fb4b3da04556', 'e5becd24-8eb8-5215-cb57-6ecb3b128641', 'G04', 'Trống', NOW()),
    ('db694fbc-553e-fdf4-4ddb-519aceaf0fcd', '5ad03641-09dc-4131-f069-e3a04bc60ad3', 'G01', 'Trống', NOW()),
    ('7d140f8c-c366-8ac9-7fb4-f9df054ba913', '5ad03641-09dc-4131-f069-e3a04bc60ad3', 'G02', 'Trống', NOW()),
    ('11bb2baf-8685-dffd-0729-42e3a4b0faf3', '5ad03641-09dc-4131-f069-e3a04bc60ad3', 'G03', 'Trống', NOW()),
    ('c691ee33-e3d4-1017-a7d5-b2dfd9daa5c8', '5ad03641-09dc-4131-f069-e3a04bc60ad3', 'G04', 'Trống', NOW()),
    ('b3c06fcb-a75e-e2e4-5538-8977c2594646', '5ad03641-09dc-4131-f069-e3a04bc60ad3', 'G05', 'Trống', NOW()),
    ('c5bedf17-b61a-613a-18f8-95f93bc8c815', '5ad03641-09dc-4131-f069-e3a04bc60ad3', 'G06', 'Trống', NOW()),
    ('e636092e-508b-f558-4014-c06499f62ff3', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G01', 'Trống', NOW()),
    ('20d7e6d2-b2fc-8ffe-6e17-9eae09b98e84', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G02', 'Trống', NOW()),
    ('73287ade-9b53-0734-6d09-e866853a4e4e', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G03', 'Trống', NOW()),
    ('9ee2a546-061b-4f8e-e9ea-0a5e9c215c27', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G04', 'Trống', NOW()),
    ('fa44dbe1-7a0b-a70e-e3e2-1f2ff275dc87', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G05', 'Trống', NOW()),
    ('db9d6220-6d66-b77f-c29a-9e24dcc6ff12', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G06', 'Trống', NOW()),
    ('b9842b32-ba07-35b4-2080-8e4f8dc837a2', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G07', 'Trống', NOW()),
    ('1005dc51-275f-3375-96c8-1807a4c56807', '76f34b3f-cbf9-e52e-d022-9ff37ff971b8', 'G08', 'Trống', NOW()),
    ('4504222d-3fa4-aba0-c825-eaedcfebb1b4', '7a83fc8f-0df6-2c24-5197-c26433fc921c', 'G01', 'Trống', NOW()),
    ('8257a73e-e556-9684-beb6-8e8982e38256', '7a83fc8f-0df6-2c24-5197-c26433fc921c', 'G02', 'Trống', NOW()),
    ('7e04e792-d843-9908-2a59-b66bc2f14d30', '7a83fc8f-0df6-2c24-5197-c26433fc921c', 'G03', 'Trống', NOW()),
    ('8a0eb0d8-7605-04d1-9abc-86e159f2c4de', '7a83fc8f-0df6-2c24-5197-c26433fc921c', 'G04', 'Trống', NOW()),
    ('0e48f5d6-0df9-78ea-24d0-c16c1f985ecf', '7a83fc8f-0df6-2c24-5197-c26433fc921c', 'G05', 'Trống', NOW()),
    ('58a2bc02-7e2f-552a-b7d2-270c9ece5025', '7a83fc8f-0df6-2c24-5197-c26433fc921c', 'G06', 'Trống', NOW()),
    ('b6a2347f-c278-e7b6-93ef-8b1b4ab41bee', 'f7e80daf-c9b3-48f6-b826-025f1d43e5e5', 'G01', 'Đang ở', NOW()),
    ('bc37b159-2983-9e03-897a-5f9a6ce5bfe0', 'f7e80daf-c9b3-48f6-b826-025f1d43e5e5', 'G02', 'Trống', NOW()),
    ('716cbf3e-24e0-41c5-756b-41d1270a2961', 'f7e80daf-c9b3-48f6-b826-025f1d43e5e5', 'G03', 'Trống', NOW()),
    ('e8be0e80-b412-5b87-5619-ca0967f63a54', 'f7e80daf-c9b3-48f6-b826-025f1d43e5e5', 'G04', 'Trống', NOW()),
    ('6a22f9e6-30bd-ef41-9954-f7005550c6bb', '87833861-5ae2-d46e-ee0c-8a15a6595c96', 'G01', 'Trống', NOW()),
    ('6da40847-fbd5-e8b1-5c1c-1359dd052531', '87833861-5ae2-d46e-ee0c-8a15a6595c96', 'G02', 'Trống', NOW()),
    ('d3ab54a1-3c0d-8ab7-b272-2f47efee80c7', '87833861-5ae2-d46e-ee0c-8a15a6595c96', 'G03', 'Trống', NOW()),
    ('f3c2b231-460d-b50b-82f6-f9913761f32e', '87833861-5ae2-d46e-ee0c-8a15a6595c96', 'G04', 'Trống', NOW()),
    ('fa669071-9baa-bc97-7748-4929729a08d8', '87833861-5ae2-d46e-ee0c-8a15a6595c96', 'G05', 'Trống', NOW()),
    ('82b0fc0e-8971-ff12-c8d5-b026387fa047', '87833861-5ae2-d46e-ee0c-8a15a6595c96', 'G06', 'Trống', NOW()),
    ('eddc573e-532e-309b-94ca-90efd996bc30', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G01', 'Trống', NOW()),
    ('03f83999-33b0-388a-64a2-1d8c8ee8548b', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G02', 'Trống', NOW()),
    ('53c63ef0-aac1-45bf-7f79-08ac21d95b26', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G03', 'Trống', NOW()),
    ('43cf30ae-d9f6-1663-fb26-d797f8f80a03', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G04', 'Trống', NOW()),
    ('c6136513-1be5-c193-bfd1-9adcd2a009c6', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G05', 'Trống', NOW()),
    ('000aac58-1a31-f746-964f-d51533522d94', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G06', 'Trống', NOW()),
    ('26950c34-5cd8-225f-3b56-1b008367dd4e', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G07', 'Trống', NOW()),
    ('5183b332-d860-d701-5e9c-0a77d4b19ea3', '4faaf7e1-7ee4-3b04-c690-1e3acce2a5a8', 'G08', 'Trống', NOW()),
    ('bc78f500-6e50-dd1e-3a29-1e77c28abd99', '5af0084a-b006-92d2-d4fb-7b2d80e3e69a', 'G01', 'Trống', NOW()),
    ('2a964843-c632-8274-d949-5e0fc39bbcb3', '5af0084a-b006-92d2-d4fb-7b2d80e3e69a', 'G02', 'Trống', NOW()),
    ('b65e8623-282d-6113-2164-18f1daec31e2', '5af0084a-b006-92d2-d4fb-7b2d80e3e69a', 'G03', 'Trống', NOW()),
    ('53cb9e9d-33e2-1afd-1028-568adee9da54', '5af0084a-b006-92d2-d4fb-7b2d80e3e69a', 'G04', 'Trống', NOW()),
    ('51c47112-ee57-d61d-5a3d-03c0e3b3ba1a', '5af0084a-b006-92d2-d4fb-7b2d80e3e69a', 'G05', 'Trống', NOW()),
    ('ae461856-b9fd-e091-417b-248035b8cb2d', '5af0084a-b006-92d2-d4fb-7b2d80e3e69a', 'G06', 'Trống', NOW()),
    ('2ef8e32d-ccaa-ef18-6132-b3828eb5110c', '7ac02376-81c2-c51f-7f89-e3c52db9d1fc', 'G01', 'Trống', NOW()),
    ('c67d6eb8-3ae3-5f2c-91c1-c76a103f9b9b', '7ac02376-81c2-c51f-7f89-e3c52db9d1fc', 'G02', 'Trống', NOW()),
    ('53cc045b-f378-025b-be7b-2d5280ee4ae1', '7ac02376-81c2-c51f-7f89-e3c52db9d1fc', 'G03', 'Trống', NOW()),
    ('f2ec0f18-22f6-f976-4399-2359a9b0fd39', '7ac02376-81c2-c51f-7f89-e3c52db9d1fc', 'G04', 'Trống', NOW()),
    ('1a9f6b8f-8f20-4398-7d5f-eb24c397a8c1', '5677e274-04d9-e499-9869-293ee61dc376', 'G01', 'Trống', NOW()),
    ('eccf1981-5a5a-7b89-3c8d-52b93565b08c', '5677e274-04d9-e499-9869-293ee61dc376', 'G02', 'Trống', NOW()),
    ('e816dcee-0343-fdbc-38c1-413c4bfae70a', '5677e274-04d9-e499-9869-293ee61dc376', 'G03', 'Trống', NOW()),
    ('56480005-dd3d-9537-dbde-fab8b59fae98', '5677e274-04d9-e499-9869-293ee61dc376', 'G04', 'Trống', NOW()),
    ('a4608a98-db76-7310-3e4d-220182c30920', '5677e274-04d9-e499-9869-293ee61dc376', 'G05', 'Trống', NOW()),
    ('e3a89a5a-69c4-ec3d-0573-160f16cc5b7a', '5677e274-04d9-e499-9869-293ee61dc376', 'G06', 'Trống', NOW()),
    ('ed75ba5c-c9e7-847d-5a10-e5ec26197fa3', '3bef3461-593f-187e-ba87-66526369804f', 'G01', 'Trống', NOW()),
    ('73b83a32-ed02-e102-e975-09640b6a8815', '3bef3461-593f-187e-ba87-66526369804f', 'G02', 'Trống', NOW()),
    ('2de47a06-ccfe-71a5-096c-a1028ebe1e20', '3bef3461-593f-187e-ba87-66526369804f', 'G03', 'Trống', NOW()),
    ('28d9012d-24cb-eeb2-b9a8-4cd3c9c70553', '3bef3461-593f-187e-ba87-66526369804f', 'G04', 'Trống', NOW()),
    ('8663cbdf-cf43-87d9-9a87-4409bd796fcc', '3bef3461-593f-187e-ba87-66526369804f', 'G05', 'Trống', NOW()),
    ('9286f171-434d-f58f-7bf3-d5dbf9688a45', '3bef3461-593f-187e-ba87-66526369804f', 'G06', 'Trống', NOW()),
    ('3c8d0c4b-5e93-2115-9c0a-aa0e52427ed4', '3bef3461-593f-187e-ba87-66526369804f', 'G07', 'Trống', NOW()),
    ('b9bc9a4d-049d-d8b1-1c61-c4b795ea398f', '3bef3461-593f-187e-ba87-66526369804f', 'G08', 'Trống', NOW()),
    ('57f506cc-7e65-fd63-dc17-9c6ecdbbb0de', 'ed829f78-248a-8d2d-157b-949b874f7186', 'G01', 'Trống', NOW()),
    ('58347889-85b5-b7d7-a37c-b281254153a2', 'ed829f78-248a-8d2d-157b-949b874f7186', 'G02', 'Trống', NOW()),
    ('109125ef-a697-6cd6-2cc4-30a995a8305c', 'ed829f78-248a-8d2d-157b-949b874f7186', 'G03', 'Trống', NOW()),
    ('ba4ea3bc-aa97-4e82-c4d7-77fc3df6e2c7', 'ed829f78-248a-8d2d-157b-949b874f7186', 'G04', 'Trống', NOW()),
    ('0e4f51ab-9f64-e483-5375-0c493c476d3d', 'ed829f78-248a-8d2d-157b-949b874f7186', 'G05', 'Trống', NOW()),
    ('88325a2f-c386-cbd9-11ed-a436f4eea63e', 'ed829f78-248a-8d2d-157b-949b874f7186', 'G06', 'Trống', NOW()),
    ('bafc7ebf-5a55-5991-1d56-960f8a6bb74f', 'fbe2c397-7bc2-9545-8aeb-119af66d6f27', 'G01', 'Trống', NOW()),
    ('156fcf7d-5227-6d17-23b6-f2ab4c82503f', 'fbe2c397-7bc2-9545-8aeb-119af66d6f27', 'G02', 'Trống', NOW()),
    ('9b9edde9-4e37-ed5e-414f-30d838ea38cf', 'fbe2c397-7bc2-9545-8aeb-119af66d6f27', 'G03', 'Trống', NOW()),
    ('9e9e4347-6700-04b4-671c-21a714d6bcae', 'fbe2c397-7bc2-9545-8aeb-119af66d6f27', 'G04', 'Trống', NOW()),
    ('9691e4fa-55e8-6b6c-b39b-2b139ef22492', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', 'G01', 'Đang ở', NOW()),
    ('680b20f7-8679-a1be-e36a-4dd7d94a2ddc', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', 'G02', 'Trống', NOW()),
    ('9145ec71-50e5-17cd-083e-77c08f5c705d', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', 'G03', 'Trống', NOW()),
    ('7f232c9b-d459-a024-b605-663c1765b950', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', 'G04', 'Trống', NOW()),
    ('9800fb08-3714-3cc6-ea78-c046cbc8aa5c', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', 'G05', 'Trống', NOW()),
    ('c9cbb4d7-8926-a67e-ae2f-29c3aab031b1', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', 'G06', 'Trống', NOW()),
    ('8f2430a1-4775-d4f8-1613-f5ce5ce14f43', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G01', 'Trống', NOW()),
    ('753de877-84e4-6680-7db8-2fe3066ac6f5', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G02', 'Trống', NOW()),
    ('78dc58d6-f3f5-e097-7367-92c83c7f9509', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G03', 'Trống', NOW()),
    ('bdd7e766-f449-8a20-04af-77abdb69855b', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G04', 'Trống', NOW()),
    ('42f37384-2d67-c9a2-784e-97855509ea07', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G05', 'Trống', NOW()),
    ('6d1f9b6e-9fb5-29dc-5f95-e93523f44510', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G06', 'Trống', NOW()),
    ('066fbc14-4d68-bd02-1f21-1fb90160a7b6', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G07', 'Trống', NOW()),
    ('66b237da-ceb5-28e6-f234-e5ef1947f7e9', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', 'G08', 'Trống', NOW()),
    ('b581f743-9365-3312-26a5-07f929eb44eb', 'b79e5c62-a036-e1fb-724f-5c29e887af36', 'G01', 'Trống', NOW()),
    ('6e00ab56-bf5e-d48a-d8c1-389183e30b66', 'b79e5c62-a036-e1fb-724f-5c29e887af36', 'G02', 'Trống', NOW()),
    ('17dac581-9d78-e38e-e4b7-a70ce88c6fb5', 'b79e5c62-a036-e1fb-724f-5c29e887af36', 'G03', 'Trống', NOW()),
    ('27dd08e1-c63c-5dfb-3e50-f3e09c368e0c', 'b79e5c62-a036-e1fb-724f-5c29e887af36', 'G04', 'Trống', NOW()),
    ('0fba1cca-4962-954f-3f5d-f48176b80eef', 'b79e5c62-a036-e1fb-724f-5c29e887af36', 'G05', 'Trống', NOW()),
    ('c36d1115-6807-63e6-42c7-4d6f1c3ff008', 'b79e5c62-a036-e1fb-724f-5c29e887af36', 'G06', 'Trống', NOW()),
    ('c1c56dd1-4a3b-1974-5baf-c11bdf36e63f', '3f71c005-3b63-d38f-b9c4-33123b6a57ff', 'G01', 'Đang ở', NOW()),
    ('55d93552-efa2-de0b-3423-bcc346983957', '3f71c005-3b63-d38f-b9c4-33123b6a57ff', 'G02', 'Trống', NOW()),
    ('4e8d1e08-fb6e-9768-b12b-df8803dc7004', '3f71c005-3b63-d38f-b9c4-33123b6a57ff', 'G03', 'Trống', NOW()),
    ('a7fea487-1b53-8563-7df9-0af3d21f9921', '3f71c005-3b63-d38f-b9c4-33123b6a57ff', 'G04', 'Trống', NOW()),
    ('fae376a4-6030-1052-67b8-4a990c4d805b', '7fcf3d76-495a-d230-7926-7e7f5498dc5e', 'G01', 'Trống', NOW()),
    ('0062dde7-b2d4-0fce-f7f6-eb760da5f714', '7fcf3d76-495a-d230-7926-7e7f5498dc5e', 'G02', 'Trống', NOW()),
    ('62ae0030-6042-1d1b-2070-91c03ed3d9e3', '7fcf3d76-495a-d230-7926-7e7f5498dc5e', 'G03', 'Trống', NOW()),
    ('a54a1544-63d5-752b-26a4-77599c8897fb', '7fcf3d76-495a-d230-7926-7e7f5498dc5e', 'G04', 'Trống', NOW()),
    ('32607e7c-7d63-8fe3-8fed-566784942ecf', '7fcf3d76-495a-d230-7926-7e7f5498dc5e', 'G05', 'Trống', NOW()),
    ('3ccc0b7d-a626-1ecd-ce54-ca1f12fd67ec', '7fcf3d76-495a-d230-7926-7e7f5498dc5e', 'G06', 'Trống', NOW()),
    ('d2b85239-85be-5cdc-3b31-f610c6d9a864', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G01', 'Trống', NOW()),
    ('eaeeb507-c293-cdbd-5f36-42b5b58a74d7', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G02', 'Trống', NOW()),
    ('cb471d0b-8cc0-ff2f-6b69-a0689da2c97d', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G03', 'Trống', NOW()),
    ('cec129b0-2847-7eb9-3531-3686a2a5e3ea', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G04', 'Trống', NOW()),
    ('84c39474-94d4-7bbd-da67-b1ed8b79a8dd', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G05', 'Trống', NOW()),
    ('627c7b74-3d89-618f-14bc-eff70c70b1e4', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G06', 'Trống', NOW()),
    ('3d85fe47-2160-ec83-dd30-7304e7f58cf9', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G07', 'Trống', NOW()),
    ('426a5ada-03ac-9ffc-933f-101075d25f63', '55c2a004-0831-15cc-ebab-e7c6c0127da0', 'G08', 'Trống', NOW()),
    ('ede4a5c5-1286-f45d-24f1-3aee95777cb7', '94accb00-dad3-e154-9d06-b2e213fb7176', 'G01', 'Trống', NOW()),
    ('889e678c-3f05-f4dd-e1cf-114665c96655', '94accb00-dad3-e154-9d06-b2e213fb7176', 'G02', 'Trống', NOW()),
    ('6eaf7cd8-bfc8-3e54-a692-10e254873401', '94accb00-dad3-e154-9d06-b2e213fb7176', 'G03', 'Trống', NOW()),
    ('35c7b83c-7003-9e76-9823-cac28d6291d4', '94accb00-dad3-e154-9d06-b2e213fb7176', 'G04', 'Trống', NOW()),
    ('1fe524cf-e837-2761-84e4-05c522fbd5f4', '94accb00-dad3-e154-9d06-b2e213fb7176', 'G05', 'Trống', NOW()),
    ('83d58a10-81da-7fd6-8cb5-04f2d012a40e', '94accb00-dad3-e154-9d06-b2e213fb7176', 'G06', 'Trống', NOW()),
    ('20113b40-7773-d997-50cf-a20223a36617', 'd8c31704-0e61-9fbd-23a5-9955e3039c6c', 'G01', 'Trống', NOW()),
    ('ae94b248-7e15-ccc0-3c6e-1985490dbf8e', 'd8c31704-0e61-9fbd-23a5-9955e3039c6c', 'G02', 'Trống', NOW()),
    ('2577f0b7-1580-a9ad-d86e-25ca7e6d1ea4', 'd8c31704-0e61-9fbd-23a5-9955e3039c6c', 'G03', 'Trống', NOW()),
    ('c6d9c439-d505-6781-fafe-5eb9ad5fff53', 'd8c31704-0e61-9fbd-23a5-9955e3039c6c', 'G04', 'Trống', NOW()),
    ('447618b2-d2a3-ffb0-0d35-2b70c366c9f6', '4afc46b0-603e-2b9b-6ab2-573cad30d17e', 'G01', 'Trống', NOW()),
    ('ba89445d-a924-0ae3-dc6f-ad389912184b', '4afc46b0-603e-2b9b-6ab2-573cad30d17e', 'G02', 'Trống', NOW()),
    ('068087e9-5ed8-873a-d026-fc6d3e1468ff', '4afc46b0-603e-2b9b-6ab2-573cad30d17e', 'G03', 'Trống', NOW()),
    ('8af5cbf0-3691-a318-50c7-31a2b40420ba', '4afc46b0-603e-2b9b-6ab2-573cad30d17e', 'G04', 'Trống', NOW()),
    ('3db58ea8-7515-6549-b86d-e96fc9b9c637', '4afc46b0-603e-2b9b-6ab2-573cad30d17e', 'G05', 'Trống', NOW()),
    ('e4b6ac84-3458-a1bd-629c-c995120d00f4', '4afc46b0-603e-2b9b-6ab2-573cad30d17e', 'G06', 'Trống', NOW()),
    ('b6fb4b78-5bc5-95c0-3313-193eaf19a533', '9fb78dcd-0935-6258-9868-0100c5137925', 'G01', 'Trống', NOW()),
    ('5dd69a1d-4b44-26be-8f95-28dd4a93fe8c', '9fb78dcd-0935-6258-9868-0100c5137925', 'G02', 'Trống', NOW()),
    ('a1e86630-3b1d-9166-b29a-00a7299d6e30', '9fb78dcd-0935-6258-9868-0100c5137925', 'G03', 'Trống', NOW()),
    ('27ad2a5a-9560-0c6a-efa8-54e0f57f0f98', '9fb78dcd-0935-6258-9868-0100c5137925', 'G04', 'Trống', NOW()),
    ('2905a442-8b67-3d45-9b7c-9943f59e3e45', '9fb78dcd-0935-6258-9868-0100c5137925', 'G05', 'Trống', NOW()),
    ('2095ba89-c45f-25ac-8e8f-bd7597c2e2e1', '9fb78dcd-0935-6258-9868-0100c5137925', 'G06', 'Trống', NOW()),
    ('37c59850-1085-2c88-e254-ea6e3e3d1b9a', '9fb78dcd-0935-6258-9868-0100c5137925', 'G07', 'Trống', NOW()),
    ('0a668873-18aa-4659-b900-a18b44632664', '9fb78dcd-0935-6258-9868-0100c5137925', 'G08', 'Trống', NOW()),
    ('678d9f24-9f80-68c4-579b-67730273b89d', '786abf22-5247-3381-8506-8eb0438e99b2', 'G01', 'Trống', NOW()),
    ('11a59020-5f34-20c9-544e-5f444469ae9a', '786abf22-5247-3381-8506-8eb0438e99b2', 'G02', 'Trống', NOW()),
    ('b0df4947-5f06-7fc8-bb33-ed7cad27b63e', '786abf22-5247-3381-8506-8eb0438e99b2', 'G03', 'Trống', NOW()),
    ('96f2f884-66a0-d935-072b-5fee2063f553', '786abf22-5247-3381-8506-8eb0438e99b2', 'G04', 'Trống', NOW()),
    ('5900c1a9-0079-6db5-9c8f-92eff824f002', '786abf22-5247-3381-8506-8eb0438e99b2', 'G05', 'Trống', NOW()),
    ('bbb2e523-9d36-b5b7-4834-0bc7d9bace07', '786abf22-5247-3381-8506-8eb0438e99b2', 'G06', 'Trống', NOW()),
    ('436eef26-9c3d-be8b-c838-ab2498a3671b', '32accd47-bfbd-807a-9f90-282806c8673f', 'G01', 'Trống', NOW()),
    ('8513f4f6-73d3-45ab-6339-f0db482be955', '32accd47-bfbd-807a-9f90-282806c8673f', 'G02', 'Trống', NOW()),
    ('509e7881-5f2d-ba4f-86f4-2eb6e416023f', '32accd47-bfbd-807a-9f90-282806c8673f', 'G03', 'Trống', NOW()),
    ('a3355b0d-9399-60da-d613-aa72d655c3e9', '32accd47-bfbd-807a-9f90-282806c8673f', 'G04', 'Trống', NOW()),
    ('a2e71f43-ab4a-aaca-23e0-e78f26a40786', '82af5ae7-bd07-d673-2a80-02ad445f5775', 'G01', 'Trống', NOW()),
    ('962543c3-7ebf-e4ac-eae0-23bdd1c120f7', '82af5ae7-bd07-d673-2a80-02ad445f5775', 'G02', 'Trống', NOW()),
    ('a340914b-7166-ce80-5981-f8eb69fdbd04', '82af5ae7-bd07-d673-2a80-02ad445f5775', 'G03', 'Trống', NOW()),
    ('5f3f5480-1723-f99d-4e8b-cecef723cbc3', '82af5ae7-bd07-d673-2a80-02ad445f5775', 'G04', 'Trống', NOW()),
    ('c02368a3-2841-4856-4972-aa417899b9a8', '82af5ae7-bd07-d673-2a80-02ad445f5775', 'G05', 'Trống', NOW()),
    ('765fff9d-6359-a7ab-e077-732fae9d386a', '82af5ae7-bd07-d673-2a80-02ad445f5775', 'G06', 'Trống', NOW()),
    ('91cb852e-bc54-030f-09c1-97a7460d8e40', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G01', 'Trống', NOW()),
    ('7f0f5d7c-2d56-3979-ce0c-6af9ca933174', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G02', 'Trống', NOW()),
    ('6aad1a0b-8ce7-8850-edd3-b5d8f10b8cd4', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G03', 'Trống', NOW()),
    ('3094c3bd-19b8-7c35-26c0-0fc991442a25', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G04', 'Trống', NOW()),
    ('bb63098d-4c82-26d3-68d8-fc7202ced4b8', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G05', 'Trống', NOW()),
    ('4bb0ec9a-0097-4404-f0bf-463b1fbaf025', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G06', 'Trống', NOW()),
    ('0bda1a3a-6805-06b0-8982-0e2f89356e43', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G07', 'Trống', NOW()),
    ('96535a65-87da-104b-cc9e-fd7e7e20df7e', 'c762b6f5-521d-6181-71a5-a48b9b4d854e', 'G08', 'Trống', NOW()),
    ('6180858e-3eda-fd3d-14e0-51fa6be84913', 'b6e936cd-661a-6f6d-3b26-588f6c584c27', 'G01', 'Trống', NOW()),
    ('fc3c1b70-54b6-aad2-2092-816fb880e42f', 'b6e936cd-661a-6f6d-3b26-588f6c584c27', 'G02', 'Trống', NOW()),
    ('c7c2a5c4-4639-a1ba-0fa6-e76b0f596d7b', 'b6e936cd-661a-6f6d-3b26-588f6c584c27', 'G03', 'Trống', NOW()),
    ('f22ef0c1-9878-24a5-5407-955e7bb7a37b', 'b6e936cd-661a-6f6d-3b26-588f6c584c27', 'G04', 'Trống', NOW()),
    ('12331317-471a-1ddf-c723-0e528a4086e3', '0bfd1300-82fc-75d3-87a4-fdb1a91a96e6', 'G01', 'Trống', NOW()),
    ('79db4e1c-4f1d-0fb2-51e5-55534b1dd4cd', '0bfd1300-82fc-75d3-87a4-fdb1a91a96e6', 'G02', 'Trống', NOW()),
    ('56bb0c5e-218e-459c-6291-e5aaf49e7d2a', '0bfd1300-82fc-75d3-87a4-fdb1a91a96e6', 'G03', 'Trống', NOW()),
    ('f9683a3f-6b76-637e-089c-b841609cd6ba', '0bfd1300-82fc-75d3-87a4-fdb1a91a96e6', 'G04', 'Trống', NOW()),
    ('219e6311-2315-9c6a-19ed-728731ad4ed1', '0bfd1300-82fc-75d3-87a4-fdb1a91a96e6', 'G05', 'Trống', NOW()),
    ('a81bba90-e93a-e124-7e37-10e521ee5dc6', '0bfd1300-82fc-75d3-87a4-fdb1a91a96e6', 'G06', 'Trống', NOW()),
    ('5de1efad-08f1-add3-3b2a-edb7a6a0438e', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G01', 'Trống', NOW()),
    ('28019e85-d310-a24e-8554-4cf3067184dd', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G02', 'Trống', NOW()),
    ('b31290ca-fc28-6736-7f02-c126dfecbcb2', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G03', 'Trống', NOW()),
    ('241ba7f6-df6f-afeb-0d7c-75d1dda645a4', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G04', 'Trống', NOW()),
    ('93483abf-d921-4360-6025-bf1bc8aea422', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G05', 'Trống', NOW()),
    ('e02fca51-2152-b7b5-b69b-a9cbf68046c2', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G06', 'Trống', NOW()),
    ('187ab9f4-b9ab-72aa-b160-b6330a209974', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G07', 'Trống', NOW()),
    ('66fb09ad-0dd4-87fa-2f50-c413f9924152', '5fb3a965-0533-b0de-5275-892be7e23a5f', 'G08', 'Trống', NOW())
ON CONFLICT DO NOTHING;

-- Phân bổ ở
INSERT INTO phan_bo_o (id, sinh_vien_id, giuong_id, ngay_bat_dau, ngay_ket_thuc, trang_thai, ngay_tao) VALUES
    ('dc2dae62-a069-48d9-f21b-4b2ed11ceaca', 'e97494c9-59a6-4489-d9a5-84505a513633', 'f6148a4b-2292-d40f-982e-acc11960d599', (CURRENT_DATE - INTERVAL '2 months')::date, NULL, 'Đang ở', NOW()),
    ('83303f30-8d10-e3ab-c09a-d42b99c27cf5', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', '9691e4fa-55e8-6b6c-b39b-2b139ef22492', (CURRENT_DATE - INTERVAL '1 month')::date,  NULL, 'Đang ở', NOW()),
    ('9cbb7d68-0cef-8634-5a9d-f0e56603f42e', '9204ecba-0ce1-b01c-4e7f-5816afb76339', 'b6a2347f-c278-e7b6-93ef-8b1b4ab41bee', (CURRENT_DATE - INTERVAL '4 months')::date, NULL, 'Đang ở', NOW()),
    ('ddd6ba65-c2a1-59d9-bb3e-31091a49b387', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', 'c1c56dd1-4a3b-1974-5baf-c11bdf36e63f', (CURRENT_DATE - INTERVAL '3 months')::date, NULL, 'Đang ở', NOW())
ON CONFLICT DO NOTHING;

-- Hợp đồng
INSERT INTO hop_dong (id, sinh_vien_id, phan_bo_o_id, so_hop_dong, ngay_bat_dau, ngay_ket_thuc, tien_phong_thang, tien_coc, trang_thai, ngay_tao) VALUES
    ('79b15006-be45-1295-e9a0-4ca626004a95', 'e97494c9-59a6-4489-d9a5-84505a513633', 'dc2dae62-a069-48d9-f21b-4b2ed11ceaca', 'HD-' || to_char(CURRENT_DATE - INTERVAL '2 months', 'YYYYMMDD') || '-SV001', (CURRENT_DATE - INTERVAL '2 months')::date, (CURRENT_DATE + INTERVAL '4 months')::date, 700000.00, 700000.00, 'Hiệu lực', NOW()),
    ('799c8d78-b57e-c192-681a-0daa83a00509', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', '83303f30-8d10-e3ab-c09a-d42b99c27cf5', 'HD-' || to_char(CURRENT_DATE - INTERVAL '1 month',  'YYYYMMDD') || '-SV002', (CURRENT_DATE - INTERVAL '1 month')::date,  (CURRENT_DATE + INTERVAL '5 months')::date, 500000.00, 500000.00, 'Hiệu lực', NOW()),
    ('4a568340-b33d-44b3-942e-921ec7bac8bd', '9204ecba-0ce1-b01c-4e7f-5816afb76339', '9cbb7d68-0cef-8634-5a9d-f0e56603f42e', 'HD-' || to_char(CURRENT_DATE - INTERVAL '4 months', 'YYYYMMDD') || '-SV003', (CURRENT_DATE - INTERVAL '4 months')::date, (CURRENT_DATE + INTERVAL '2 months')::date, 700000.00, 700000.00, 'Hiệu lực', NOW()),
    ('aa3e7cf5-41fc-20f0-761d-118d31b4c0a7', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', 'ddd6ba65-c2a1-59d9-bb3e-31091a49b387', 'HD-' || to_char(CURRENT_DATE - INTERVAL '3 months', 'YYYYMMDD') || '-SV004', (CURRENT_DATE - INTERVAL '3 months')::date, (CURRENT_DATE + INTERVAL '3 months')::date, 700000.00, 700000.00, 'Hiệu lực', NOW())
ON CONFLICT DO NOTHING;

-- Chỉ số điện nước (kỳ hiện tại)
INSERT INTO chi_so_dien_nuoc (
    id, phong_id, ky_tinh_tien,
    chi_so_dien_cu, chi_so_dien_moi, so_dien_tieu_thu, don_gia_dien,
    chi_so_nuoc_cu, chi_so_nuoc_moi, so_nuoc_tieu_thu, don_gia_nuoc,
    nguoi_ghi_id, ngay_tao
) VALUES
    ('91391115-6dd2-79e0-ca73-6ab22ab1ede3', 'e5becd24-8eb8-5215-cb57-6ecb3b128641', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 1200, 1265, 65, 3500.00, 80, 88, 8, 15000.00, '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('4de001d6-2033-397c-f039-5a9f3866f7fa', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 980,  1032, 52, 3500.00, 66, 72, 6, 15000.00, '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('f4cc1cf0-6140-7818-b246-6752b3275b93', 'f7e80daf-c9b3-48f6-b826-025f1d43e5e5', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 1540, 1598, 58, 3500.00, 90, 97, 7, 15000.00, '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('77ede26e-064f-477b-6c21-57dd4d05c309', '3f71c005-3b63-d38f-b9c4-33123b6a57ff', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 760,  815,  55, 3500.00, 55, 61, 6, 15000.00, '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('48c25f8a-8273-ff42-5acb-67ecc8229404', '5ad03641-09dc-4131-f069-e3a04bc60ad3', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 640,  690,  50, 3500.00, 40, 45, 5, 15000.00, '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('45786c9d-f604-e980-57e1-b77388782bc5', '32accd47-bfbd-807a-9f90-282806c8673f', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 320,  360,  40, 3500.00, 20, 24, 4, 15000.00, '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW())
ON CONFLICT DO NOTHING;

-- Hóa đơn
INSERT INTO hoa_don (
    id, sinh_vien_id, hop_dong_id, chi_so_dien_nuoc_id, ky_hoa_don,
    tien_phong, tien_dien, tien_nuoc, phi_dich_vu, tong_tien,
    han_thanh_toan, trang_thai, ngay_tao
) VALUES
    -- Kỳ hiện tại
    ('f13fdd65-d80c-1198-e292-bdd134fd1645', 'e97494c9-59a6-4489-d9a5-84505a513633', '79b15006-be45-1295-e9a0-4ca626004a95', '91391115-6dd2-79e0-ca73-6ab22ab1ede3', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 700000.00, 227500.00, 120000.00, 50000.00, 1097500.00, (CURRENT_DATE + 7), 'Chưa thanh toán', NOW()),
    ('00d63027-8a4e-a91b-8fd2-17e7d630854e', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', '799c8d78-b57e-c192-681a-0daa83a00509', '4de001d6-2033-397c-f039-5a9f3866f7fa', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 500000.00, 182000.00, 90000.00,  50000.00, 822000.00,  (CURRENT_DATE + 7), 'Đã thanh toán',   NOW()),
    ('91852630-14fb-b301-e43c-10b725c09c49', '9204ecba-0ce1-b01c-4e7f-5816afb76339', '4a568340-b33d-44b3-942e-921ec7bac8bd', 'f4cc1cf0-6140-7818-b246-6752b3275b93', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 700000.00, 203000.00, 105000.00, 50000.00, 1058000.00, (CURRENT_DATE - 3), 'Chưa thanh toán', NOW()),
    ('c5803d87-3ef7-c5c4-c7e9-fe8bb8dff30b', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', 'aa3e7cf5-41fc-20f0-761d-118d31b4c0a7', '77ede26e-064f-477b-6c21-57dd4d05c309', to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 700000.00, 192500.00, 90000.00,  50000.00, 1032500.00, (CURRENT_DATE + 7), 'Đã thanh toán',   NOW()),
    -- Kỳ trước (-1 tháng)
    ('e0850ad4-2efc-46de-91fb-0016c1f4fafe', 'e97494c9-59a6-4489-d9a5-84505a513633', '79b15006-be45-1295-e9a0-4ca626004a95', NULL, to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '1 month', 'YYYY-MM'), 700000.00, 210000.00, 105000.00, 50000.00, 1065000.00, ((CURRENT_DATE - INTERVAL '1 month')::date + 7), 'Đã thanh toán',   NOW()),
    ('d0e987f8-9216-e9cb-2c33-e35f8b81f792', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', '799c8d78-b57e-c192-681a-0daa83a00509', NULL, to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '1 month', 'YYYY-MM'), 500000.00, 175000.00, 90000.00,  50000.00, 815000.00,  ((CURRENT_DATE - INTERVAL '1 month')::date + 7), 'Đã thanh toán',   NOW()),
    ('3ea9763c-a4a8-edba-4384-bfd40ccca5fe', '9204ecba-0ce1-b01c-4e7f-5816afb76339', '4a568340-b33d-44b3-942e-921ec7bac8bd', NULL, to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '1 month', 'YYYY-MM'), 700000.00, 245000.00, 120000.00, 50000.00, 1115000.00, ((CURRENT_DATE - INTERVAL '1 month')::date + 7), 'Đã thanh toán',   NOW()),
    ('639423b1-6bc4-bf6f-6df6-d9d47d80c1b3', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', 'aa3e7cf5-41fc-20f0-761d-118d31b4c0a7', NULL, to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '1 month', 'YYYY-MM'), 700000.00, 140000.00, 75000.00,  50000.00, 965000.00,  ((CURRENT_DATE - INTERVAL '1 month')::date + 7), 'Chưa thanh toán', NOW()),
    -- 2 tháng trước (-2 tháng)
    ('3d67f035-66a6-da89-7fdc-37f774add2bb', 'e97494c9-59a6-4489-d9a5-84505a513633', '79b15006-be45-1295-e9a0-4ca626004a95', NULL, to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '2 months', 'YYYY-MM'), 700000.00, 190000.00, 95000.00,  50000.00, 1035000.00, ((CURRENT_DATE - INTERVAL '2 months')::date + 7), 'Đã thanh toán', NOW()),
    ('fac31631-af3e-94b7-5087-c7b863205b4d', '9204ecba-0ce1-b01c-4e7f-5816afb76339', '4a568340-b33d-44b3-942e-921ec7bac8bd', NULL, to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '2 months', 'YYYY-MM'), 700000.00, 220000.00, 110000.00, 50000.00, 1080000.00, ((CURRENT_DATE - INTERVAL '2 months')::date + 7), 'Đã thanh toán', NOW())
ON CONFLICT DO NOTHING;

-- Thanh toán
INSERT INTO thanh_toan (id, hoa_don_id, so_tien, phuong_thuc, trang_thai, ma_giao_dich, ghi_chu, thoi_gian_thanh_toan, nguoi_xac_nhan_id, ngay_tao) VALUES
    ('2bc66f38-9a4d-c64c-a65e-e6e1f523a80d', '00d63027-8a4e-a91b-8fd2-17e7d630854e', 822000.00,  'Trực tuyến',   'Đã xác nhận',  'ONL-' || to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM') || '-SV002', 'Đã đối soát', NOW() - INTERVAL '2 days', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('75719691-4fb9-802e-5ee8-ff8c5ffa2b20', 'c5803d87-3ef7-c5c4-c7e9-fe8bb8dff30b', 1032500.00, 'Trực tuyến',   'Đã xác nhận',  'ONL-' || to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM') || '-SV004', 'Đã đối soát', NOW() - INTERVAL '1 day',  '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('20172bcd-f244-dbdf-87f5-245f900f4c7b', 'e0850ad4-2efc-46de-91fb-0016c1f4fafe', 1065000.00, 'Trực tuyến',   'Đã xác nhận',  'ONL-' || to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '1 month', 'YYYY-MM') || '-SV001', 'Đã đối soát', date_trunc('day', NOW() - INTERVAL '1 month') + INTERVAL '4 days', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('bd36a0e2-26e7-3c91-c4b4-597d0b42a821', 'd0e987f8-9216-e9cb-2c33-e35f8b81f792', 815000.00,  'Trực tuyến',   'Đã xác nhận',  'ONL-' || to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '1 month', 'YYYY-MM') || '-SV002', 'Đã đối soát', date_trunc('day', NOW() - INTERVAL '1 month') + INTERVAL '3 days', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('f616597c-61ee-d352-d482-337203e576f6', '3ea9763c-a4a8-edba-4384-bfd40ccca5fe', 1115000.00, 'Trực tuyến',   'Đã xác nhận',  'ONL-' || to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '1 month', 'YYYY-MM') || '-SV003', 'Đã đối soát', date_trunc('day', NOW() - INTERVAL '1 month') + INTERVAL '6 days', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('cb34a8c6-6b28-aee8-2589-e9a8d18aef05', '3d67f035-66a6-da89-7fdc-37f774add2bb', 1035000.00, 'Trực tuyến',   'Đã xác nhận',  'ONL-' || to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '2 months', 'YYYY-MM') || '-SV001', 'Đã đối soát', date_trunc('day', NOW() - INTERVAL '2 months') + INTERVAL '5 days', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('80c636a4-65b3-158c-88d0-ad906a123e0c', 'fac31631-af3e-94b7-5087-c7b863205b4d', 1080000.00, 'Trực tuyến',   'Đã xác nhận',  'ONL-' || to_char((NOW() AT TIME ZONE 'UTC') - INTERVAL '2 months', 'YYYY-MM') || '-SV003', 'Đã đối soát', date_trunc('day', NOW() - INTERVAL '2 months') + INTERVAL '4 days', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('7080cf59-b06f-e5e6-b374-d17e76d2cabf', 'f13fdd65-d80c-1198-e292-bdd134fd1645', 1097500.00, 'Chuyển khoản', 'Chờ xác nhận', 'VCB-' || to_char(NOW() AT TIME ZONE 'UTC', 'YYYYMMDDHH24MISS') || '-SV001', 'Sinh viên báo đã chuyển khoản', NULL, NULL, NOW())
ON CONFLICT DO NOTHING;

-- Yêu cầu sửa chữa
INSERT INTO yeu_cau_sua_chua (id, sinh_vien_id, phong_id, tieu_de, mo_ta, muc_do_uu_tien, trang_thai, nguoi_phu_trach_id, ghi_chu_xu_ly, chi_phi, thoi_gian_hoan_thanh, ngay_tao) VALUES
    ('ada51fc0-3e36-3dcb-1659-e68eff237c8b', 'e97494c9-59a6-4489-d9a5-84505a513633', 'e5becd24-8eb8-5215-cb57-6ecb3b128641', 'Vòi nước bị rò rỉ',       'Vòi nước trong nhà vệ sinh bị rò rỉ nhẹ, cần kiểm tra và thay gioăng.', 'Trung bình', 'Chờ xử lý',  NULL, NULL, 0.00, NULL, NOW()),
    ('68b8cfab-ec56-26a4-eee8-3ff336ff0222', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', 'b25e61d9-d9c8-c3e4-a765-7568b3398d68', 'Điều hòa không mát',      'Điều hòa chạy nhưng không mát, có tiếng ồn lớn khi khởi động.',          'Cao',        'Đang xử lý', '06b578c6-19cc-cde9-dc0e-daad32710790', NULL, 0.00, NULL, NOW()),
    ('8d4edadb-3947-8a3e-bd22-4c837c4f8646', '9204ecba-0ce1-b01c-4e7f-5816afb76339', 'f7e80daf-c9b3-48f6-b826-025f1d43e5e5', 'Bóng đèn hành lang hỏng', 'Bóng đèn trước cửa phòng bị cháy từ tuần trước.',                         'Thấp',       'Hoàn thành', '289edc14-64ae-ff2a-78a7-a0451a99edaf', 'Đã thay bóng đèn LED mới.', 45000.00, NOW() - INTERVAL '3 days', NOW())
ON CONFLICT DO NOTHING;

-- Yêu cầu chuyển phòng
INSERT INTO yeu_cau_chuyen_phong (id, sinh_vien_id, phan_bo_hien_tai_id, loai_yeu_cau, phong_mong_muon_id, giuong_mong_muon_id, ngay_mong_muon, ly_do, trang_thai, ghi_chu_duyet, nguoi_duyet_id, thoi_gian_duyet, ngay_tao) VALUES
    ('537ed7f7-24c1-e4b4-f241-e03350d76ce4', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', '83303f30-8d10-e3ab-c09a-d42b99c27cf5', 'Chuyển phòng', '1487175c-ed68-d8c5-9fd5-47030d93c1c9', '8f2430a1-4775-d4f8-1613-f5ce5ce14f43', (CURRENT_DATE + 7), 'Muốn chuyển sang phòng 8 giường để ở cùng bạn.', 'Chờ duyệt', NULL, NULL, NULL, NOW()),
    ('53994882-c247-f6df-3d29-7b628e42b19b', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', 'ddd6ba65-c2a1-59d9-bb3e-31091a49b387', 'Chuyển phòng', '7fcf3d76-495a-d230-7926-7e7f5498dc5e', 'fae376a4-6030-1052-67b8-4a990c4d805b', (CURRENT_DATE - INTERVAL '1 month')::date, 'Chuyển sang phòng tầng 2 cho gần cầu thang.', 'Từ chối', 'Hết giường trống trong thời điểm yêu cầu.', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW() - INTERVAL '25 days', NOW())
ON CONFLICT DO NOTHING;

-- Nhật ký ra vào
INSERT INTO nhat_ky_ra_vao (id, sinh_vien_id, thoi_gian, loai, cong, ket_qua, ngay_tao) VALUES
    ('945ac8d4-f8bd-a69b-b4b3-a28c7880665b', 'e97494c9-59a6-4489-d9a5-84505a513633', NOW() - INTERVAL '2 hours',  'Vào', 'Cổng chính', 'Thành công', NOW()),
    ('604b6f35-04f6-8f66-4fd8-b71e5a9c726e', 'e97494c9-59a6-4489-d9a5-84505a513633', NOW() - INTERVAL '9 hours',  'Ra',  'Cổng chính', 'Thành công', NOW()),
    ('0f815368-f079-afd4-1dd6-480b17d2699d', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', NOW() - INTERVAL '1 hour',   'Vào', 'Cổng phụ',   'Thành công', NOW()),
    ('4f5246ca-8c09-5c7d-af88-557560240336', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', NOW() - INTERVAL '8 hours',  'Ra',  'Cổng phụ',   'Thành công', NOW()),
    ('12acce9b-e30f-f346-b341-4c4aba6da6da', '9204ecba-0ce1-b01c-4e7f-5816afb76339', NOW() - INTERVAL '3 hours',  'Vào', 'Cổng chính', 'Thành công', NOW()),
    ('1ba76815-a624-d12b-5a77-e6d13ea7e2d5', '9204ecba-0ce1-b01c-4e7f-5816afb76339', NOW() - INTERVAL '12 hours', 'Ra',  'Cổng chính', 'Thành công', NOW()),
    ('d00244c8-95e4-c2ee-5cf4-1ba598645722', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', NOW() - INTERVAL '5 hours',  'Vào', 'Cổng chính', 'Thành công', NOW()),
    ('115b0279-3dff-a0cc-9d0d-4098869cd79a', 'f8b6e55d-4a95-2b28-4748-b9a9b197915a', NOW() - INTERVAL '14 hours', 'Ra',  'Cổng chính', 'Thành công', NOW()),
    ('0646e405-1061-0284-0b6d-54cd8ebec956', '4237752c-b495-8c87-0a01-204ed99282e7', NOW() - INTERVAL '26 hours', 'Vào', 'Cổng chính', 'Thành công', NOW()),
    ('a257bf46-11b4-ad1f-1d6a-2db7082ee9fe', '4237752c-b495-8c87-0a01-204ed99282e7', NOW() - INTERVAL '30 hours', 'Ra',  'Cổng chính', 'Thành công', NOW())
ON CONFLICT DO NOTHING;

-- Khách thăm
INSERT INTO khach_tham (id, sinh_vien_id, ho_ten_khach, so_dien_thoai_khach, so_cccd, muc_dich, thoi_gian_vao, thoi_gian_ra, nguoi_ghi_nhan_id, ngay_tao) VALUES
    ('f1f792d4-d01a-3bf9-ee23-a30e75d0b249', 'e97494c9-59a6-4489-d9a5-84505a513633', 'Nguyễn Thị Hồng', '0911111111', '001200012345', 'Thăm người thân',      NOW() - INTERVAL '3 hours', NULL,                        '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW()),
    ('b789b8f9-219f-e503-2895-af11ee998652', '9204ecba-0ce1-b01c-4e7f-5816afb76339', 'Trần Văn Long',   '0922222222', '001200054321', 'Giao tài liệu học tập', NOW() - INTERVAL '1 day',   NOW() - INTERVAL '23 hours', '289edc14-64ae-ff2a-78a7-a0451a99edaf', NOW())
ON CONFLICT DO NOTHING;

-- Thông báo
INSERT INTO thong_bao (id, nguoi_dung_id, tieu_de, noi_dung, loai, da_doc, duong_dan, ngay_tao) VALUES
    ('b978972d-829e-cf87-61e7-8e4f9af51ae3', 'e97494c9-59a6-4489-d9a5-84505a513633', 'Hóa đơn kỳ ' || to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM'), 'Hóa đơn kỳ ' || to_char(NOW() AT TIME ZONE 'UTC', 'YYYY-MM') || ' đã được tạo. Vui lòng thanh toán trước ' || to_char(CURRENT_DATE + 7, 'DD/MM/YYYY') || '.', 'Cảnh báo',   false, '/student/invoices', NOW()),
    ('f8fb6fa4-2b51-b398-08e3-d53b25eaa07e', 'e97494c9-59a6-4489-d9a5-84505a513633', 'Yêu cầu sửa chữa đã được ghi nhận', 'Yêu cầu "Vòi nước bị rò rỉ" đang chờ nhân viên xử lý.', 'Thông tin', false, '/student/maintenance', NOW()),
    ('f027df4b-a6f1-32f8-d933-e012d52f69c3', 'cd815d12-1a1a-3232-88fe-8e72af8f7cca', 'Yêu cầu chuyển phòng đang chờ duyệt', 'Yêu cầu chuyển đến phòng B-103 đang được xem xét.', 'Thông tin', false, '/student/contract', NOW()),
    ('d56b2e8e-a34d-5cbb-ae62-dc724e4dc5bd', '289edc14-64ae-ff2a-78a7-a0451a99edaf', 'Có yêu cầu đăng ký mới', 'Có yêu cầu đăng ký chỗ ở mới cần duyệt.', 'Thông tin', false, '/staff/applications', NOW()),
    ('1e743a3b-1c5c-55fd-6ae3-cc25384dffb6', '628a7a6f-fcb2-6869-109a-e97d6cda8795', 'Chào mừng đến hệ thống', 'Hệ thống đã sẵn sàng với dữ liệu mẫu. Hãy xem báo cáo công suất và doanh thu.', 'Thành công', false, NULL, NOW())
ON CONFLICT DO NOTHING;

-- Nhật ký hệ thống
INSERT INTO nhat_ky_he_thong (id, nguoi_thuc_hien_id, hanh_dong, ten_bang, ma_ban_ghi, chi_tiet, ngay_tao) VALUES
    ('1c0ab984-7a40-ce2e-5c4a-71d96a2d3ddd', '628a7a6f-fcb2-6869-109a-e97d6cda8795', 'Khởi tạo',          'Hệ thống',         '-',                                    'Khởi tạo dữ liệu mẫu',              NOW()),
    ('e32cc419-24cd-6dff-0e1a-9b6adb69e04c', '289edc14-64ae-ff2a-78a7-a0451a99edaf', 'Duyệt đơn',         'don_dang_ky',      '9cbb7d68-0cef-8634-5a9d-f0e56603f42e', 'Duyệt phòng A-201',                 NOW()),
    ('e9e49d74-2e41-74a5-24bc-6b42e9d750ea', '289edc14-64ae-ff2a-78a7-a0451a99edaf', 'Cập nhật trạng thái', 'yeu_cau_sua_chua', '-',                                  'Hoàn thành sửa bóng đèn hành lang', NOW())
ON CONFLICT DO NOTHING;

-- Đơn đăng ký (chờ duyệt của SV005)
INSERT INTO don_dang_ky (id, sinh_vien_id, phong_mong_muon_id, giuong_mong_muon_id, trang_thai, ghi_chu, ngay_tao) VALUES
    ('d24eef69-61af-6e6b-bd32-b7c411c9543c', '4237752c-b495-8c87-0a01-204ed99282e7', '5ad03641-09dc-4131-f069-e3a04bc60ad3', 'db694fbc-553e-fdf4-4ddb-519aceaf0fcd', 'Chờ duyệt', 'Em muốn ở gần khu A để tiện học.', NOW())
ON CONFLICT DO NOTHING;

COMMIT;

-- =============================================================================
-- PHẦN 4: HIỂN THỊ TẤT CẢ CÁC BẢNG VÀ SỐ DÒNG SAU KHI TẠO
-- =============================================================================
SELECT 'cau_hinh_he_thong'     AS ten_bang, COUNT(*) AS so_dong FROM cau_hinh_he_thong     UNION ALL
SELECT 'nguoi_dung',            COUNT(*) FROM nguoi_dung            UNION ALL
SELECT 'ho_so_sinh_vien',       COUNT(*) FROM ho_so_sinh_vien       UNION ALL
SELECT 'toa_nha',               COUNT(*) FROM toa_nha               UNION ALL
SELECT 'tang',                  COUNT(*) FROM tang                  UNION ALL
SELECT 'phong',                 COUNT(*) FROM phong                 UNION ALL
SELECT 'giuong',                COUNT(*) FROM giuong                UNION ALL
SELECT 'don_dang_ky',           COUNT(*) FROM don_dang_ky           UNION ALL
SELECT 'phan_bo_o',             COUNT(*) FROM phan_bo_o             UNION ALL
SELECT 'hop_dong',              COUNT(*) FROM hop_dong              UNION ALL
SELECT 'chi_so_dien_nuoc',      COUNT(*) FROM chi_so_dien_nuoc      UNION ALL
SELECT 'hoa_don',               COUNT(*) FROM hoa_don               UNION ALL
SELECT 'thanh_toan',            COUNT(*) FROM thanh_toan            UNION ALL
SELECT 'yeu_cau_sua_chua',      COUNT(*) FROM yeu_cau_sua_chua      UNION ALL
SELECT 'yeu_cau_chuyen_phong',  COUNT(*) FROM yeu_cau_chuyen_phong  UNION ALL
SELECT 'thong_bao',             COUNT(*) FROM thong_bao             UNION ALL
SELECT 'khach_tham',            COUNT(*) FROM khach_tham            UNION ALL
SELECT 'nhat_ky_ra_vao',        COUNT(*) FROM nhat_ky_ra_vao        UNION ALL
SELECT 'nhat_ky_he_thong',      COUNT(*) FROM nhat_ky_he_thong;
