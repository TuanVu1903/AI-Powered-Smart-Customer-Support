-- =================================================================
-- WISHLIST FIX - FINAL VERSION
-- Sửa lỗi data type và syntax errors một cách đơn giản
-- =================================================================

-- Bước 1: Xóa tất cả objects liên quan để tạo lại từ đầu
PRINT 'Bắt đầu xóa các objects cũ...'

-- Xóa View
IF OBJECT_ID('dbo.vw_ThongKeSanPhamYeuThich', 'V') IS NOT NULL
BEGIN
    DROP VIEW dbo.vw_ThongKeSanPhamYeuThich
    PRINT 'Đã xóa view vw_ThongKeSanPhamYeuThich'
END

-- Xóa Function
IF OBJECT_ID('dbo.fn_KiemTraSanPhamYeuThich', 'FN') IS NOT NULL
BEGIN
    DROP FUNCTION dbo.fn_KiemTraSanPhamYeuThich
    PRINT 'Đã xóa function fn_KiemTraSanPhamYeuThich'
END

-- Xóa Stored Procedures
IF OBJECT_ID('dbo.sp_DemSoLuongYeuThich', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_DemSoLuongYeuThich
    PRINT 'Đã xóa procedure sp_DemSoLuongYeuThich'
END

IF OBJECT_ID('dbo.sp_LayDanhSachYeuThichTheoKhachHang', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_LayDanhSachYeuThichTheoKhachHang
    PRINT 'Đã xóa procedure sp_LayDanhSachYeuThichTheoKhachHang'
END

IF OBJECT_ID('dbo.sp_XoaKhoiDanhSachYeuThich', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_XoaKhoiDanhSachYeuThich
    PRINT 'Đã xóa procedure sp_XoaKhoiDanhSachYeuThich'
END

IF OBJECT_ID('dbo.sp_ThemVaoDanhSachYeuThich', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_ThemVaoDanhSachYeuThich
    PRINT 'Đã xóa procedure sp_ThemVaoDanhSachYeuThich'
END

-- Xóa Table (nếu tồn tại)
IF OBJECT_ID('dbo.DanhSachYeuThich', 'U') IS NOT NULL
BEGIN
    DROP TABLE dbo.DanhSachYeuThich
    PRINT 'Đã xóa bảng DanhSachYeuThich'
END

PRINT 'Hoàn thành xóa các objects cũ'
GO

-- Bước 2: Kiểm tra data type của KhachHang.Id
PRINT 'Kiểm tra cấu trúc bảng KhachHang...'

DECLARE @KhachHangIdDataType NVARCHAR(50)
SELECT @KhachHangIdDataType = DATA_TYPE + 
    CASE 
        WHEN CHARACTER_MAXIMUM_LENGTH IS NOT NULL 
        THEN '(' + CAST(CHARACTER_MAXIMUM_LENGTH AS NVARCHAR(10)) + ')'
        ELSE ''
    END
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'KhachHang' AND COLUMN_NAME = 'Id'

PRINT 'KhachHang.Id data type: ' + ISNULL(@KhachHangIdDataType, 'NOT FOUND')
GO

-- Bước 3: Tạo bảng DanhSachYeuThich với data type phù hợp
PRINT 'Tạo bảng DanhSachYeuThich...'

-- Sử dụng NVARCHAR(450) để tương thích với ASP.NET Identity
CREATE TABLE dbo.DanhSachYeuThich (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    IdKhachHang NVARCHAR(450) NOT NULL,
    IdHangHoa BIGINT NOT NULL,
    NgayThem DATETIME DEFAULT GETDATE(),
    GhiChu NVARCHAR(MAX) NULL,
    Active BIT DEFAULT 1
)

PRINT 'Đã tạo bảng DanhSachYeuThich'

-- Thêm unique constraint
ALTER TABLE dbo.DanhSachYeuThich
ADD CONSTRAINT UQ_DanhSachYeuThich_KhachHang_HangHoa UNIQUE (IdKhachHang, IdHangHoa)

PRINT 'Đã thêm unique constraint'

-- Thêm foreign key constraints (nếu có thể)
BEGIN TRY
    ALTER TABLE dbo.DanhSachYeuThich
    ADD CONSTRAINT FK_DanhSachYeuThich_HangHoa 
    FOREIGN KEY (IdHangHoa) REFERENCES dbo.HangHoa(Id)
    
    PRINT 'Đã thêm foreign key constraint cho HangHoa'
END TRY
BEGIN CATCH
    PRINT 'Không thể thêm foreign key constraint cho HangHoa: ' + ERROR_MESSAGE()
END CATCH

BEGIN TRY
    ALTER TABLE dbo.DanhSachYeuThich
    ADD CONSTRAINT FK_DanhSachYeuThich_KhachHang 
    FOREIGN KEY (IdKhachHang) REFERENCES dbo.KhachHang(Id)
    
    PRINT 'Đã thêm foreign key constraint cho KhachHang'
END TRY
BEGIN CATCH
    PRINT 'Không thể thêm foreign key constraint cho KhachHang: ' + ERROR_MESSAGE()
END CATCH
GO

-- Bước 4: Tạo indexes
PRINT 'Tạo indexes...'

CREATE INDEX IX_DanhSachYeuThich_IdKhachHang ON dbo.DanhSachYeuThich (IdKhachHang)
CREATE INDEX IX_DanhSachYeuThich_IdHangHoa ON dbo.DanhSachYeuThich (IdHangHoa)
CREATE INDEX IX_DanhSachYeuThich_Active ON dbo.DanhSachYeuThich (Active)

PRINT 'Đã tạo indexes'
GO

-- Bước 5: Tạo stored procedures
PRINT 'Tạo stored procedures...'

-- Procedure thêm vào wishlist
CREATE PROCEDURE dbo.sp_ThemVaoDanhSachYeuThich
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT,
    @GhiChu NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON
    
    IF NOT EXISTS (SELECT 1 FROM dbo.DanhSachYeuThich WHERE IdKhachHang = @IdKhachHang AND IdHangHoa = @IdHangHoa)
    BEGIN
        INSERT INTO dbo.DanhSachYeuThich (IdKhachHang, IdHangHoa, GhiChu, NgayThem, Active)
        VALUES (@IdKhachHang, @IdHangHoa, @GhiChu, GETDATE(), 1)
        
        SELECT 'SUCCESS' AS Result, 'Đã thêm vào danh sách yêu thích' AS Message
    END
    ELSE
    BEGIN
        SELECT 'EXISTS' AS Result, 'Sản phẩm đã có trong danh sách yêu thích' AS Message
    END
END
GO

-- Procedure xóa khỏi wishlist
CREATE PROCEDURE dbo.sp_XoaKhoiDanhSachYeuThich
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
AS
BEGIN
    SET NOCOUNT ON
    
    DELETE FROM dbo.DanhSachYeuThich 
    WHERE IdKhachHang = @IdKhachHang AND IdHangHoa = @IdHangHoa
    
    IF @@ROWCOUNT > 0
        SELECT 'SUCCESS' AS Result, 'Đã xóa khỏi danh sách yêu thích' AS Message
    ELSE
        SELECT 'NOT_FOUND' AS Result, 'Không tìm thấy sản phẩm trong danh sách yêu thích' AS Message
END
GO

-- Procedure lấy danh sách yêu thích
CREATE PROCEDURE dbo.sp_LayDanhSachYeuThichTheoKhachHang
    @IdKhachHang NVARCHAR(450),
    @Page INT = 1,
    @PageSize INT = 12,
    @Search NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON
    
    DECLARE @Offset INT = (@Page - 1) * @PageSize
    
    -- Lấy danh sách sản phẩm
    SELECT 
        dsyt.Id,
        dsyt.IdKhachHang,
        dsyt.IdHangHoa,
        dsyt.NgayThem,
        dsyt.GhiChu,
        hh.MaHangHoa,
        hh.TenHangHoa,
        hh.TenHangHoa_vi,
        hh.GiaBan,
        hh.UrlhinhAnhChinh,
        hh.MoTa,
        nh.TenNhomHang
    FROM dbo.DanhSachYeuThich dsyt
    INNER JOIN dbo.HangHoa hh ON dsyt.IdHangHoa = hh.Id
    LEFT JOIN dbo.NhomHang nh ON hh.idNhomHang = nh.Id
    WHERE dsyt.IdKhachHang = @IdKhachHang 
        AND dsyt.Active = 1
        AND (@Search IS NULL OR 
             hh.TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
             hh.TenHangHoa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%')
    ORDER BY dsyt.NgayThem DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    
    -- Lấy tổng số lượng
    SELECT COUNT(*)
    FROM dbo.DanhSachYeuThich dsyt
    INNER JOIN dbo.HangHoa hh ON dsyt.IdHangHoa = hh.Id
    WHERE dsyt.IdKhachHang = @IdKhachHang 
        AND dsyt.Active = 1
        AND (@Search IS NULL OR 
             hh.TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
             hh.TenHangHoa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%')
END
GO

-- Procedure đếm số lượng yêu thích
CREATE PROCEDURE dbo.sp_DemSoLuongYeuThich
    @IdKhachHang NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON
    
    SELECT COUNT(*) AS SoLuong
    FROM dbo.DanhSachYeuThich
    WHERE IdKhachHang = @IdKhachHang AND Active = 1
END
GO

PRINT 'Đã tạo stored procedures'

-- Bước 6: Tạo function (đơn giản hóa)
PRINT 'Tạo function...'

CREATE FUNCTION dbo.fn_KiemTraSanPhamYeuThich(
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
)
RETURNS BIT
AS
BEGIN
    DECLARE @Result BIT = 0
    
    IF EXISTS (
        SELECT 1 
        FROM dbo.DanhSachYeuThich 
        WHERE IdKhachHang = @IdKhachHang 
            AND IdHangHoa = @IdHangHoa 
            AND Active = 1
    )
        SET @Result = 1
    
    RETURN @Result
END
GO

PRINT 'Đã tạo function'

-- Bước 7: Tạo view
PRINT 'Tạo view...'

CREATE VIEW dbo.vw_ThongKeSanPhamYeuThich AS
SELECT 
    hh.Id AS IdHangHoa,
    hh.TenHangHoa,
    hh.TenHangHoa_vi,
    hh.UrlhinhAnhChinh,
    COUNT(dsyt.Id) AS SoLuongYeuThich
FROM dbo.HangHoa hh
LEFT JOIN dbo.DanhSachYeuThich dsyt ON hh.Id = dsyt.IdHangHoa AND dsyt.Active = 1
GROUP BY hh.Id, hh.TenHangHoa, hh.TenHangHoa_vi, hh.UrlhinhAnhChinh
HAVING COUNT(dsyt.Id) > 0
GO

PRINT 'Đã tạo view'

-- Bước 8: Kiểm tra kết quả
PRINT 'Kiểm tra kết quả...'

-- Kiểm tra bảng
IF OBJECT_ID('dbo.DanhSachYeuThich', 'U') IS NOT NULL
    PRINT '✓ Bảng DanhSachYeuThich: OK'
ELSE
    PRINT '✗ Bảng DanhSachYeuThich: FAILED'

-- Kiểm tra stored procedures
IF OBJECT_ID('dbo.sp_ThemVaoDanhSachYeuThich', 'P') IS NOT NULL
    PRINT '✓ Procedure sp_ThemVaoDanhSachYeuThich: OK'
ELSE
    PRINT '✗ Procedure sp_ThemVaoDanhSachYeuThich: FAILED'

IF OBJECT_ID('dbo.sp_XoaKhoiDanhSachYeuThich', 'P') IS NOT NULL
    PRINT '✓ Procedure sp_XoaKhoiDanhSachYeuThich: OK'
ELSE
    PRINT '✗ Procedure sp_XoaKhoiDanhSachYeuThich: FAILED'

IF OBJECT_ID('dbo.sp_LayDanhSachYeuThichTheoKhachHang', 'P') IS NOT NULL
    PRINT '✓ Procedure sp_LayDanhSachYeuThichTheoKhachHang: OK'
ELSE
    PRINT '✗ Procedure sp_LayDanhSachYeuThichTheoKhachHang: FAILED'

IF OBJECT_ID('dbo.sp_DemSoLuongYeuThich', 'P') IS NOT NULL
    PRINT '✓ Procedure sp_DemSoLuongYeuThich: OK'
ELSE
    PRINT '✗ Procedure sp_DemSoLuongYeuThich: FAILED'

-- Kiểm tra function
IF OBJECT_ID('dbo.fn_KiemTraSanPhamYeuThich', 'FN') IS NOT NULL
    PRINT '✓ Function fn_KiemTraSanPhamYeuThich: OK'
ELSE
    PRINT '✗ Function fn_KiemTraSanPhamYeuThich: FAILED'

-- Kiểm tra view
IF OBJECT_ID('dbo.vw_ThongKeSanPhamYeuThich', 'V') IS NOT NULL
    PRINT '✓ View vw_ThongKeSanPhamYeuThich: OK'
ELSE
    PRINT '✗ View vw_ThongKeSanPhamYeuThich: FAILED'

PRINT ''
PRINT '=== HOÀN THÀNH TẠO CẤU TRÚC WISHLIST ==='
PRINT 'Đã tạo thành công:'
PRINT '- Bảng DanhSachYeuThich với data type phù hợp'
PRINT '- 3 Indexes tối ưu performance'
PRINT '- 4 Stored Procedures'
PRINT '- 1 Function kiểm tra'
PRINT '- 1 View thống kê'
PRINT '=========================================='
