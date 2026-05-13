-- =============================================
-- Wishlist Extensions for WebFashion
-- Tạo bảng và stored procedures cho chức năng danh sách yêu thích
-- =============================================

-- 1. Tạo bảng DanhSachYeuThich
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='DanhSachYeuThich' AND xtype='U')
BEGIN
    CREATE TABLE DanhSachYeuThich (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        IdKhachHang NVARCHAR(450) NOT NULL,
        IdHangHoa BIGINT NOT NULL,
        NgayThem DATETIME2 DEFAULT GETDATE(),
        GhiChu NVARCHAR(500) NULL,
        Active BIT DEFAULT 1,
        
        -- Foreign Key Constraints
        CONSTRAINT FK_DanhSachYeuThich_KhachHang 
            FOREIGN KEY (IdKhachHang) REFERENCES KhachHang(Id),
        CONSTRAINT FK_DanhSachYeuThich_HangHoa 
            FOREIGN KEY (IdHangHoa) REFERENCES HangHoa(Id),
            
        -- Unique constraint để tránh trùng lặp
        CONSTRAINT UK_DanhSachYeuThich_KhachHang_HangHoa 
            UNIQUE (IdKhachHang, IdHangHoa)
    );
    
    PRINT 'Đã tạo bảng DanhSachYeuThich thành công';
END
ELSE
BEGIN
    PRINT 'Bảng DanhSachYeuThich đã tồn tại';
END

-- 2. Tạo indexes để tối ưu performance
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DanhSachYeuThich_IdKhachHang')
BEGIN
    CREATE NONCLUSTERED INDEX IX_DanhSachYeuThich_IdKhachHang
    ON DanhSachYeuThich (IdKhachHang)
    INCLUDE (IdHangHoa, NgayThem, Active);
    
    PRINT 'Đã tạo index IX_DanhSachYeuThich_IdKhachHang';
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DanhSachYeuThich_IdHangHoa')
BEGIN
    CREATE NONCLUSTERED INDEX IX_DanhSachYeuThich_IdHangHoa
    ON DanhSachYeuThich (IdHangHoa)
    INCLUDE (IdKhachHang, NgayThem, Active);
    
    PRINT 'Đã tạo index IX_DanhSachYeuThich_IdHangHoa';
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DanhSachYeuThich_NgayThem')
BEGIN
    CREATE NONCLUSTERED INDEX IX_DanhSachYeuThich_NgayThem
    ON DanhSachYeuThich (NgayThem DESC)
    WHERE Active = 1;
    
    PRINT 'Đã tạo index IX_DanhSachYeuThich_NgayThem';
END

-- 3. Stored Procedure: Thêm sản phẩm vào danh sách yêu thích
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'sp_ThemVaoDanhSachYeuThich')
    DROP PROCEDURE sp_ThemVaoDanhSachYeuThich;
GO

CREATE PROCEDURE sp_ThemVaoDanhSachYeuThich
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT,
    @GhiChu NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        -- Kiểm tra sản phẩm đã tồn tại trong wishlist chưa
        IF EXISTS (SELECT 1 FROM DanhSachYeuThich 
                   WHERE IdKhachHang = @IdKhachHang AND IdHangHoa = @IdHangHoa)
        BEGIN
            -- Nếu đã tồn tại nhưng bị inactive, kích hoạt lại
            UPDATE DanhSachYeuThich 
            SET Active = 1, NgayThem = GETDATE(), GhiChu = @GhiChu
            WHERE IdKhachHang = @IdKhachHang AND IdHangHoa = @IdHangHoa;
            
            SELECT 'UPDATED' as Result, 'Sản phẩm đã được thêm lại vào danh sách yêu thích' as Message;
        END
        ELSE
        BEGIN
            -- Thêm mới vào danh sách yêu thích
            INSERT INTO DanhSachYeuThich (IdKhachHang, IdHangHoa, GhiChu)
            VALUES (@IdKhachHang, @IdHangHoa, @GhiChu);
            
            SELECT 'INSERTED' as Result, 'Sản phẩm đã được thêm vào danh sách yêu thích' as Message;
        END
    END TRY
    BEGIN CATCH
        SELECT 'ERROR' as Result, ERROR_MESSAGE() as Message;
    END CATCH
END
GO

-- 4. Stored Procedure: Xóa sản phẩm khỏi danh sách yêu thích
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'sp_XoaKhoiDanhSachYeuThich')
    DROP PROCEDURE sp_XoaKhoiDanhSachYeuThich;
GO

CREATE PROCEDURE sp_XoaKhoiDanhSachYeuThich
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        -- Soft delete: đặt Active = 0 thay vì xóa hoàn toàn
        UPDATE DanhSachYeuThich 
        SET Active = 0
        WHERE IdKhachHang = @IdKhachHang AND IdHangHoa = @IdHangHoa;
        
        IF @@ROWCOUNT > 0
            SELECT 'SUCCESS' as Result, 'Sản phẩm đã được xóa khỏi danh sách yêu thích' as Message;
        ELSE
            SELECT 'NOT_FOUND' as Result, 'Không tìm thấy sản phẩm trong danh sách yêu thích' as Message;
    END TRY
    BEGIN CATCH
        SELECT 'ERROR' as Result, ERROR_MESSAGE() as Message;
    END CATCH
END
GO

-- 5. Stored Procedure: Lấy danh sách yêu thích của khách hàng với phân trang
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'P' AND name = 'sp_LayDanhSachYeuThich')
    DROP PROCEDURE sp_LayDanhSachYeuThich;
GO

CREATE PROCEDURE sp_LayDanhSachYeuThich
    @IdKhachHang NVARCHAR(450),
    @Page INT = 1,
    @PageSize INT = 12,
    @Search NVARCHAR(500) = ''
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Offset INT = (@Page - 1) * @PageSize;
    
    -- Lấy danh sách sản phẩm yêu thích với thông tin chi tiết
    SELECT 
        dsy.Id,
        dsy.IdKhachHang,
        dsy.IdHangHoa,
        dsy.NgayThem,
        dsy.GhiChu,
        h.MaHangHoa,
        h.TenHangHoa,
        h.TenHangHoa_vi,
        h.GiaBan,
        h.UrlhinhAnhChinh,
        h.MoTa,
        nh.TenNhomHang
    FROM DanhSachYeuThich dsy
    INNER JOIN HangHoa h ON dsy.IdHangHoa = h.Id
    LEFT JOIN NhomHang nh ON h.IdNhomHang = nh.Id
    WHERE dsy.IdKhachHang = @IdKhachHang 
        AND dsy.Active = 1
        AND h.Active = 1
        AND (
            @Search = '' OR
            h.TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
            h.TenHangHoa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
            h.MaHangHoa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
            h.MoTa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
        )
    ORDER BY dsy.NgayThem DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
    
    -- Lấy tổng số sản phẩm để tính pagination
    SELECT COUNT(*) as TotalCount
    FROM DanhSachYeuThich dsy
    INNER JOIN HangHoa h ON dsy.IdHangHoa = h.Id
    WHERE dsy.IdKhachHang = @IdKhachHang 
        AND dsy.Active = 1
        AND h.Active = 1
        AND (
            @Search = '' OR
            h.TenHangHoa_vi COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
            h.TenHangHoa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
            h.MaHangHoa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%' OR
            h.MoTa COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
        );
END
GO

-- 6. Function: Kiểm tra sản phẩm có trong danh sách yêu thích không
IF EXISTS (SELECT * FROM sys.objects WHERE type = 'FN' AND name = 'fn_KiemTraSanPhamYeuThich')
    DROP FUNCTION fn_KiemTraSanPhamYeuThich;
GO

CREATE FUNCTION fn_KiemTraSanPhamYeuThich
(
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
)
RETURNS BIT
AS
BEGIN
    DECLARE @Result BIT = 0;
    
    IF EXISTS (SELECT 1 FROM DanhSachYeuThich 
               WHERE IdKhachHang = @IdKhachHang 
                 AND IdHangHoa = @IdHangHoa 
                 AND Active = 1)
        SET @Result = 1;
    
    RETURN @Result;
END
GO

-- 7. View: Thống kê sản phẩm yêu thích
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_ThongKeSanPhamYeuThich')
    DROP VIEW vw_ThongKeSanPhamYeuThich;
GO

CREATE VIEW vw_ThongKeSanPhamYeuThich
AS
SELECT 
    h.Id as IdHangHoa,
    h.MaHangHoa,
    h.TenHangHoa,
    h.TenHangHoa_vi,
    h.GiaBan,
    h.UrlhinhAnhChinh,
    COUNT(dsy.Id) as SoLuotYeuThich,
    MAX(dsy.NgayThem) as NgayYeuThichGanNhat
FROM HangHoa h
LEFT JOIN DanhSachYeuThich dsy ON h.Id = dsy.IdHangHoa AND dsy.Active = 1
WHERE h.Active = 1
GROUP BY h.Id, h.MaHangHoa, h.TenHangHoa, h.TenHangHoa_vi, h.GiaBan, h.UrlhinhAnhChinh
GO

-- 8. Thêm sample data (nếu cần thiết cho testing)
-- Uncomment phần này nếu muốn thêm dữ liệu mẫu
/*
INSERT INTO DanhSachYeuThich (IdKhachHang, IdHangHoa, GhiChu)
SELECT TOP 5 
    (SELECT TOP 1 Id FROM KhachHang WHERE Active = 1),
    Id,
    N'Sản phẩm yêu thích mẫu'
FROM HangHoa 
WHERE Active = 1
ORDER BY NEWID();
*/

PRINT '=== HOÀN THÀNH TẠO CẤU TRÚC WISHLIST ===';
PRINT 'Đã tạo thành công:';
PRINT '- Bảng DanhSachYeuThich';
PRINT '- 3 Indexes tối ưu performance';
PRINT '- 3 Stored Procedures';
PRINT '- 1 Function kiểm tra';
PRINT '- 1 View thống kê';
PRINT '==========================================';
