-- =================================================================
-- WISHLIST FIX - NO FOREIGN KEY VERSION
-- Giải pháp cuối cùng: KHÔNG dùng foreign key để tránh data type conflict
-- =================================================================

PRINT '=========================================='
PRINT 'BẮT ĐẦU TẠO CẤU TRÚC WISHLIST'
PRINT '=========================================='
PRINT ''

-- Bước 1: Xóa tất cả objects cũ
PRINT 'Bước 1: Xóa các objects cũ...'

IF OBJECT_ID('dbo.vw_ThongKeSanPhamYeuThich', 'V') IS NOT NULL
BEGIN
    DROP VIEW dbo.vw_ThongKeSanPhamYeuThich
    PRINT '  ✓ Đã xóa view vw_ThongKeSanPhamYeuThich'
END

IF OBJECT_ID('dbo.fn_KiemTraSanPhamYeuThich', 'FN') IS NOT NULL
BEGIN
    DROP FUNCTION dbo.fn_KiemTraSanPhamYeuThich
    PRINT '  ✓ Đã xóa function fn_KiemTraSanPhamYeuThich'
END

IF OBJECT_ID('dbo.sp_DemSoLuongYeuThich', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_DemSoLuongYeuThich
    PRINT '  ✓ Đã xóa procedure sp_DemSoLuongYeuThich'
END

IF OBJECT_ID('dbo.sp_LayDanhSachYeuThichTheoKhachHang', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_LayDanhSachYeuThichTheoKhachHang
    PRINT '  ✓ Đã xóa procedure sp_LayDanhSachYeuThichTheoKhachHang'
END

IF OBJECT_ID('dbo.sp_XoaKhoiDanhSachYeuThich', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_XoaKhoiDanhSachYeuThich
    PRINT '  ✓ Đã xóa procedure sp_XoaKhoiDanhSachYeuThich'
END

IF OBJECT_ID('dbo.sp_ThemVaoDanhSachYeuThich', 'P') IS NOT NULL
BEGIN
    DROP PROCEDURE dbo.sp_ThemVaoDanhSachYeuThich
    PRINT '  ✓ Đã xóa procedure sp_ThemVaoDanhSachYeuThich'
END

IF OBJECT_ID('dbo.DanhSachYeuThich', 'U') IS NOT NULL
BEGIN
    DROP TABLE dbo.DanhSachYeuThich
    PRINT '  ✓ Đã xóa bảng DanhSachYeuThich'
END

PRINT '  ✓ Hoàn thành xóa các objects cũ'
PRINT ''
GO

-- Bước 2: Tạo bảng DanhSachYeuThich (KHÔNG có foreign key)
PRINT 'Bước 2: Tạo bảng DanhSachYeuThich...'

CREATE TABLE dbo.DanhSachYeuThich (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    IdKhachHang NVARCHAR(450) NOT NULL,  -- Khớp với C# model string
    IdHangHoa BIGINT NOT NULL,
    NgayThem DATETIME DEFAULT GETDATE(),
    GhiChu NVARCHAR(MAX) NULL,
    Active BIT DEFAULT 1,
    
    -- Unique constraint - một khách hàng chỉ thêm một sản phẩm vào wishlist một lần
    CONSTRAINT UQ_DanhSachYeuThich_KhachHang_HangHoa UNIQUE (IdKhachHang, IdHangHoa)
)

PRINT '  ✓ Đã tạo bảng DanhSachYeuThich'
PRINT '  ℹ Lưu ý: KHÔNG sử dụng foreign key để tránh conflict với data type'
PRINT ''
GO

-- Bước 3: Tạo indexes
PRINT 'Bước 3: Tạo indexes...'

CREATE INDEX IX_DanhSachYeuThich_IdKhachHang ON dbo.DanhSachYeuThich (IdKhachHang)
PRINT '  ✓ Đã tạo index IX_DanhSachYeuThich_IdKhachHang'

CREATE INDEX IX_DanhSachYeuThich_IdHangHoa ON dbo.DanhSachYeuThich (IdHangHoa)
PRINT '  ✓ Đã tạo index IX_DanhSachYeuThich_IdHangHoa'

CREATE INDEX IX_DanhSachYeuThich_Active ON dbo.DanhSachYeuThich (Active)
PRINT '  ✓ Đã tạo index IX_DanhSachYeuThich_Active'

CREATE INDEX IX_DanhSachYeuThich_NgayThem ON dbo.DanhSachYeuThich (NgayThem DESC)
PRINT '  ✓ Đã tạo index IX_DanhSachYeuThich_NgayThem'

PRINT ''
GO

-- Bước 4: Tạo stored procedures
PRINT 'Bước 4: Tạo stored procedures...'
GO

-- 4.1: Procedure thêm vào wishlist
CREATE PROCEDURE dbo.sp_ThemVaoDanhSachYeuThich
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT,
    @GhiChu NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON
    
    -- Kiểm tra xem sản phẩm đã có trong wishlist chưa
    IF NOT EXISTS (
        SELECT 1 FROM dbo.DanhSachYeuThich 
        WHERE IdKhachHang = @IdKhachHang AND IdHangHoa = @IdHangHoa
    )
    BEGIN
        INSERT INTO dbo.DanhSachYeuThich (IdKhachHang, IdHangHoa, GhiChu, NgayThem, Active)
        VALUES (@IdKhachHang, @IdHangHoa, @GhiChu, GETDATE(), 1)
        
        SELECT 'SUCCESS' AS Result, N'Đã thêm vào danh sách yêu thích' AS Message
    END
    ELSE
    BEGIN
        SELECT 'EXISTS' AS Result, N'Sản phẩm đã có trong danh sách yêu thích' AS Message
    END
END
GO

PRINT '  ✓ Đã tạo procedure sp_ThemVaoDanhSachYeuThich'

-- 4.2: Procedure xóa khỏi wishlist
CREATE PROCEDURE dbo.sp_XoaKhoiDanhSachYeuThich
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
AS
BEGIN
    SET NOCOUNT ON
    
    DELETE FROM dbo.DanhSachYeuThich 
    WHERE IdKhachHang = @IdKhachHang AND IdHangHoa = @IdHangHoa
    
    IF @@ROWCOUNT > 0
        SELECT 'SUCCESS' AS Result, N'Đã xóa khỏi danh sách yêu thích' AS Message
    ELSE
        SELECT 'NOT_FOUND' AS Result, N'Không tìm thấy sản phẩm trong danh sách yêu thích' AS Message
END
GO

PRINT '  ✓ Đã tạo procedure sp_XoaKhoiDanhSachYeuThich'

-- 4.3: Procedure lấy danh sách yêu thích với phân trang
CREATE PROCEDURE dbo.sp_LayDanhSachYeuThichTheoKhachHang
    @IdKhachHang NVARCHAR(450),
    @Page INT = 1,
    @PageSize INT = 12,
    @Search NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON
    
    DECLARE @Offset INT = (@Page - 1) * @PageSize
    
    -- Lấy danh sách sản phẩm với pagination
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
        AND (
            @Search IS NULL OR 
            hh.TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE N'%' + @Search + N'%' OR
            hh.TenHangHoa COLLATE Vietnamese_CI_AI LIKE N'%' + @Search + N'%'
        )
    ORDER BY dsyt.NgayThem DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    
    -- Lấy tổng số lượng
    SELECT COUNT(*) AS TotalCount
    FROM dbo.DanhSachYeuThich dsyt
    INNER JOIN dbo.HangHoa hh ON dsyt.IdHangHoa = hh.Id
    WHERE dsyt.IdKhachHang = @IdKhachHang 
        AND dsyt.Active = 1
        AND (
            @Search IS NULL OR 
            hh.TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE N'%' + @Search + N'%' OR
            hh.TenHangHoa COLLATE Vietnamese_CI_AI LIKE N'%' + @Search + N'%'
        )
END
GO

PRINT '  ✓ Đã tạo procedure sp_LayDanhSachYeuThichTheoKhachHang'

-- 4.4: Procedure đếm số lượng yêu thích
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

PRINT '  ✓ Đã tạo procedure sp_DemSoLuongYeuThich'
PRINT ''
GO

-- Bước 5: Tạo function
PRINT 'Bước 5: Tạo function...'
GO

CREATE FUNCTION dbo.fn_KiemTraSanPhamYeuThich
(
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
)
RETURNS BIT
AS
BEGIN
    RETURN (
        SELECT CASE 
            WHEN EXISTS (
                SELECT 1 
                FROM dbo.DanhSachYeuThich 
                WHERE IdKhachHang = @IdKhachHang 
                    AND IdHangHoa = @IdHangHoa 
                    AND Active = 1
            ) THEN 1 
            ELSE 0 
        END
    )
END
GO

PRINT '  ✓ Đã tạo function fn_KiemTraSanPhamYeuThich'
PRINT ''
GO

-- Bước 6: Tạo view
PRINT 'Bước 6: Tạo view...'
GO

CREATE VIEW dbo.vw_ThongKeSanPhamYeuThich AS
SELECT 
    hh.Id AS IdHangHoa,
    hh.TenHangHoa,
    hh.TenHangHoa_vi,
    hh.UrlhinhAnhChinh,
    hh.GiaBan,
    COUNT(dsyt.Id) AS SoLuongYeuThich
FROM dbo.HangHoa hh
LEFT JOIN dbo.DanhSachYeuThich dsyt ON hh.Id = dsyt.IdHangHoa AND dsyt.Active = 1
GROUP BY hh.Id, hh.TenHangHoa, hh.TenHangHoa_vi, hh.UrlhinhAnhChinh, hh.GiaBan
HAVING COUNT(dsyt.Id) > 0
GO

PRINT '  ✓ Đã tạo view vw_ThongKeSanPhamYeuThich'
PRINT ''
GO

-- Bước 7: Kiểm tra kết quả
PRINT '=========================================='
PRINT 'KIỂM TRA KẾT QUẢ'
PRINT '=========================================='
PRINT ''

DECLARE @AllSuccess BIT = 1

-- Kiểm tra bảng
IF OBJECT_ID('dbo.DanhSachYeuThich', 'U') IS NOT NULL
    PRINT '  ✓ Bảng DanhSachYeuThich: OK'
ELSE
BEGIN
    PRINT '  ✗ Bảng DanhSachYeuThich: FAILED'
    SET @AllSuccess = 0
END

-- Kiểm tra indexes
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DanhSachYeuThich_IdKhachHang')
    PRINT '  ✓ Index IX_DanhSachYeuThich_IdKhachHang: OK'
ELSE
BEGIN
    PRINT '  ✗ Index IX_DanhSachYeuThich_IdKhachHang: FAILED'
    SET @AllSuccess = 0
END

-- Kiểm tra stored procedures
IF OBJECT_ID('dbo.sp_ThemVaoDanhSachYeuThich', 'P') IS NOT NULL
    PRINT '  ✓ Procedure sp_ThemVaoDanhSachYeuThich: OK'
ELSE
BEGIN
    PRINT '  ✗ Procedure sp_ThemVaoDanhSachYeuThich: FAILED'
    SET @AllSuccess = 0
END

IF OBJECT_ID('dbo.sp_XoaKhoiDanhSachYeuThich', 'P') IS NOT NULL
    PRINT '  ✓ Procedure sp_XoaKhoiDanhSachYeuThich: OK'
ELSE
BEGIN
    PRINT '  ✗ Procedure sp_XoaKhoiDanhSachYeuThich: FAILED'
    SET @AllSuccess = 0
END

IF OBJECT_ID('dbo.sp_LayDanhSachYeuThichTheoKhachHang', 'P') IS NOT NULL
    PRINT '  ✓ Procedure sp_LayDanhSachYeuThichTheoKhachHang: OK'
ELSE
BEGIN
    PRINT '  ✗ Procedure sp_LayDanhSachYeuThichTheoKhachHang: FAILED'
    SET @AllSuccess = 0
END

IF OBJECT_ID('dbo.sp_DemSoLuongYeuThich', 'P') IS NOT NULL
    PRINT '  ✓ Procedure sp_DemSoLuongYeuThich: OK'
ELSE
BEGIN
    PRINT '  ✗ Procedure sp_DemSoLuongYeuThich: FAILED'
    SET @AllSuccess = 0
END

-- Kiểm tra function
IF OBJECT_ID('dbo.fn_KiemTraSanPhamYeuThich', 'FN') IS NOT NULL
    PRINT '  ✓ Function fn_KiemTraSanPhamYeuThich: OK'
ELSE
BEGIN
    PRINT '  ✗ Function fn_KiemTraSanPhamYeuThich: FAILED'
    SET @AllSuccess = 0
END

-- Kiểm tra view
IF OBJECT_ID('dbo.vw_ThongKeSanPhamYeuThich', 'V') IS NOT NULL
    PRINT '  ✓ View vw_ThongKeSanPhamYeuThich: OK'
ELSE
BEGIN
    PRINT '  ✗ View vw_ThongKeSanPhamYeuThich: FAILED'
    SET @AllSuccess = 0
END

PRINT ''
PRINT '=========================================='
IF @AllSuccess = 1
BEGIN
    PRINT 'HOÀN THÀNH THÀNH CÔNG!'
    PRINT '=========================================='
    PRINT ''
    PRINT 'Đã tạo đầy đủ:'
    PRINT '  • 1 Bảng: DanhSachYeuThich'
    PRINT '  • 4 Indexes tối ưu'
    PRINT '  • 4 Stored Procedures'
    PRINT '  • 1 Function kiểm tra'
    PRINT '  • 1 View thống kê'
    PRINT ''
    PRINT 'LƯU Ý QUAN TRỌNG:'
    PRINT '  ⚠ Bảng DanhSachYeuThich KHÔNG có foreign key constraints'
    PRINT '  ⚠ Do conflict data type giữa DB (BIGINT) và C# model (string)'
    PRINT '  ⚠ Application layer sẽ đảm bảo data integrity'
    PRINT ''
END
ELSE
BEGIN
    PRINT 'CÓ LỖI XẢY RA!'
    PRINT '=========================================='
    PRINT 'Vui lòng kiểm tra lại các lỗi ở trên'
END
PRINT '=========================================='
GO
