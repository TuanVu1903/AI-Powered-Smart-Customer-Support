-- =================================================================
-- WISHLIST EXTENSIONS - FIXED VERSION
-- Sửa lỗi data type và syntax errors
-- =================================================================

USE [WebFashion] -- Thay đổi tên database nếu cần
GO

-- =================================================================
-- 1. TẠO BẢNG DANHSACHYEUTHICH
-- =================================================================

-- Kiểm tra và xóa bảng nếu đã tồn tại (chỉ dùng khi testing)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DanhSachYeuThich]') AND type in (N'U'))
BEGIN
    DROP TABLE [dbo].[DanhSachYeuThich]
    PRINT 'Đã xóa bảng DanhSachYeuThich cũ'
END
GO

-- Tạo bảng DanhSachYeuThich
CREATE TABLE [dbo].[DanhSachYeuThich] (
    [Id] BIGINT IDENTITY(1,1) NOT NULL,
    [IdKhachHang] NVARCHAR(450) NOT NULL,  -- Khớp với KhachHang.Id (string)
    [IdHangHoa] BIGINT NOT NULL,           -- Khớp với HangHoa.Id (long)
    [NgayThem] DATETIME2(7) NOT NULL DEFAULT GETDATE(),
    [GhiChu] NVARCHAR(MAX) NULL,
    [Active] BIT NOT NULL DEFAULT 1,
    
    -- Primary Key
    CONSTRAINT [PK_DanhSachYeuThich] PRIMARY KEY CLUSTERED ([Id] ASC),
    
    -- Foreign Keys
    CONSTRAINT [FK_DanhSachYeuThich_KhachHang] FOREIGN KEY ([IdKhachHang]) 
        REFERENCES [dbo].[KhachHang] ([Id]) ON DELETE CASCADE,
    
    CONSTRAINT [FK_DanhSachYeuThich_HangHoa] FOREIGN KEY ([IdHangHoa]) 
        REFERENCES [dbo].[HangHoa] ([Id]) ON DELETE CASCADE,
    
    -- Unique Constraint - Một khách hàng chỉ có thể yêu thích một sản phẩm một lần
    CONSTRAINT [UQ_DanhSachYeuThich_KhachHang_HangHoa] UNIQUE ([IdKhachHang], [IdHangHoa])
)
GO

PRINT 'Đã tạo bảng DanhSachYeuThich thành công'
GO

-- =================================================================
-- 2. TẠO INDEXES ĐỂ TỐI ƯU PERFORMANCE
-- =================================================================

-- Index cho tìm kiếm theo khách hàng
CREATE NONCLUSTERED INDEX [IX_DanhSachYeuThich_IdKhachHang] 
ON [dbo].[DanhSachYeuThich] ([IdKhachHang]) 
INCLUDE ([IdHangHoa], [NgayThem], [Active])
GO

-- Index cho tìm kiếm theo sản phẩm
CREATE NONCLUSTERED INDEX [IX_DanhSachYeuThich_IdHangHoa] 
ON [dbo].[DanhSachYeuThich] ([IdHangHoa]) 
INCLUDE ([IdKhachHang], [NgayThem], [Active])
GO

-- Index cho trạng thái Active
CREATE NONCLUSTERED INDEX [IX_DanhSachYeuThich_Active] 
ON [dbo].[DanhSachYeuThich] ([Active]) 
INCLUDE ([IdKhachHang], [IdHangHoa], [NgayThem])
GO

PRINT 'Đã tạo indexes thành công'
GO

-- =================================================================
-- 3. STORED PROCEDURE: THÊM VÀO DANH SÁCH YÊU THÍCH
-- =================================================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_ThemVaoDanhSachYeuThich]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_ThemVaoDanhSachYeuThich]
GO

CREATE PROCEDURE [dbo].[sp_ThemVaoDanhSachYeuThich]
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT,
    @GhiChu NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Result NVARCHAR(50);
    DECLARE @NewId BIGINT;
    
    BEGIN TRY
        -- Kiểm tra xem đã tồn tại chưa
        IF EXISTS (
            SELECT 1 FROM [dbo].[DanhSachYeuThich] 
            WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa
        )
        BEGIN
            -- Nếu đã tồn tại, cập nhật Active = 1 và GhiChu
            UPDATE [dbo].[DanhSachYeuThich] 
            SET [Active] = 1, 
                [GhiChu] = @GhiChu,
                [NgayThem] = GETDATE()
            WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa;
            
            SELECT @NewId = [Id] FROM [dbo].[DanhSachYeuThich] 
            WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa;
            
            SET @Result = 'EXISTS';
        END
        ELSE
        BEGIN
            -- Thêm mới
            INSERT INTO [dbo].[DanhSachYeuThich] ([IdKhachHang], [IdHangHoa], [GhiChu])
            VALUES (@IdKhachHang, @IdHangHoa, @GhiChu);
            
            SET @NewId = SCOPE_IDENTITY();
            SET @Result = 'ADDED';
        END
        
        -- Trả về kết quả
        SELECT @Result AS [Result], @NewId AS [Id];
        
    END TRY
    BEGIN CATCH
        SELECT 'ERROR' AS [Result], ERROR_MESSAGE() AS [ErrorMessage];
    END CATCH
END
GO

PRINT 'Đã tạo stored procedure sp_ThemVaoDanhSachYeuThich'
GO

-- =================================================================
-- 4. STORED PROCEDURE: XÓA KHỎI DANH SÁCH YÊU THÍCH
-- =================================================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_XoaKhoiDanhSachYeuThich]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_XoaKhoiDanhSachYeuThich]
GO

CREATE PROCEDURE [dbo].[sp_XoaKhoiDanhSachYeuThich]
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @RowsAffected INT;
    
    BEGIN TRY
        -- Xóa hoặc đánh dấu không active
        DELETE FROM [dbo].[DanhSachYeuThich] 
        WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa;
        
        SET @RowsAffected = @@ROWCOUNT;
        
        -- Trả về kết quả
        SELECT 
            CASE 
                WHEN @RowsAffected > 0 THEN 'REMOVED' 
                ELSE 'NOT_FOUND' 
            END AS [Result],
            @RowsAffected AS [RowsAffected];
            
    END TRY
    BEGIN CATCH
        SELECT 'ERROR' AS [Result], ERROR_MESSAGE() AS [ErrorMessage];
    END CATCH
END
GO

PRINT 'Đã tạo stored procedure sp_XoaKhoiDanhSachYeuThich'
GO

-- =================================================================
-- 5. STORED PROCEDURE: LẤY DANH SÁCH YÊU THÍCH CỦA KHÁCH HÀNG
-- =================================================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_LayDanhSachYeuThichTheoKhachHang]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_LayDanhSachYeuThichTheoKhachHang]
GO

CREATE PROCEDURE [dbo].[sp_LayDanhSachYeuThichTheoKhachHang]
    @IdKhachHang NVARCHAR(450),
    @Page INT = 1,
    @PageSize INT = 12,
    @Search NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Offset INT = (@Page - 1) * @PageSize;
    
    BEGIN TRY
        -- Lấy danh sách sản phẩm yêu thích với thông tin chi tiết
        SELECT
            dsy.[Id],
            dsy.[IdKhachHang],
            dsy.[IdHangHoa],
            dsy.[NgayThem],
            dsy.[GhiChu],
            hh.[MaHangHoa],
            hh.[TenHangHoa],
            hh.[TenHangHoa_vi],
            hh.[GiaBan],
            hh.[UrlhinhAnhChinh],
            hh.[MoTa]
        FROM [dbo].[DanhSachYeuThich] dsy
        INNER JOIN [dbo].[HangHoa] hh ON dsy.[IdHangHoa] = hh.[Id]
        WHERE dsy.[IdKhachHang] = @IdKhachHang
            AND dsy.[Active] = 1
            AND hh.[Active] = 1
            AND (
                @Search IS NULL 
                OR hh.[TenHangHoa_vi] COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
                OR hh.[TenHangHoa] COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
                OR hh.[MaHangHoa] COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
            )
        ORDER BY dsy.[NgayThem] DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

        -- Lấy tổng số bản ghi
        SELECT COUNT(dsy.[Id]) AS [TotalCount]
        FROM [dbo].[DanhSachYeuThich] dsy
        INNER JOIN [dbo].[HangHoa] hh ON dsy.[IdHangHoa] = hh.[Id]
        WHERE dsy.[IdKhachHang] = @IdKhachHang
            AND dsy.[Active] = 1
            AND hh.[Active] = 1
            AND (
                @Search IS NULL 
                OR hh.[TenHangHoa_vi] COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
                OR hh.[TenHangHoa] COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
                OR hh.[MaHangHoa] COLLATE Vietnamese_CI_AI LIKE '%' + @Search + '%'
            );
            
    END TRY
    BEGIN CATCH
        SELECT 'ERROR' AS [Result], ERROR_MESSAGE() AS [ErrorMessage];
    END CATCH
END
GO

PRINT 'Đã tạo stored procedure sp_LayDanhSachYeuThichTheoKhachHang'
GO

-- =================================================================
-- 6. FUNCTION: KIỂM TRA SẢN PHẨM CÓ TRONG DANH SÁCH YÊU THÍCH
-- =================================================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[fn_KiemTraSanPhamYeuThich]') AND type in (N'FN', N'IF', N'TF', N'FS', N'FT'))
    DROP FUNCTION [dbo].[fn_KiemTraSanPhamYeuThich]
GO

CREATE FUNCTION [dbo].[fn_KiemTraSanPhamYeuThich]
(
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
)
RETURNS BIT
AS
BEGIN
    DECLARE @Result BIT = 0;
    
    IF EXISTS (
        SELECT 1 FROM [dbo].[DanhSachYeuThich] 
        WHERE [IdKhachHang] = @IdKhachHang 
            AND [IdHangHoa] = @IdHangHoa 
            AND [Active] = 1
    )
        SET @Result = 1;
    
    RETURN @Result;
END
GO

PRINT 'Đã tạo function fn_KiemTraSanPhamYeuThich'
GO

-- =================================================================
-- 7. VIEW: THỐNG KÊ SẢN PHẨM YÊU THÍCH
-- =================================================================

IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_ThongKeSanPhamYeuThich]'))
    DROP VIEW [dbo].[vw_ThongKeSanPhamYeuThich]
GO

CREATE VIEW [dbo].[vw_ThongKeSanPhamYeuThich]
AS
SELECT
    hh.[Id] AS [IdHangHoa],
    hh.[MaHangHoa],
    hh.[TenHangHoa],
    hh.[TenHangHoa_vi],
    hh.[GiaBan],
    hh.[UrlhinhAnhChinh],
    COUNT(dsy.[IdHangHoa]) AS [SoLuongYeuThich],
    MAX(dsy.[NgayThem]) AS [NgayYeuThichGanNhat]
FROM [dbo].[DanhSachYeuThich] dsy
INNER JOIN [dbo].[HangHoa] hh ON dsy.[IdHangHoa] = hh.[Id]
WHERE dsy.[Active] = 1 AND hh.[Active] = 1
GROUP BY 
    hh.[Id], hh.[MaHangHoa], hh.[TenHangHoa], hh.[TenHangHoa_vi], 
    hh.[GiaBan], hh.[UrlhinhAnhChinh]
HAVING COUNT(dsy.[IdHangHoa]) > 0
GO

PRINT 'Đã tạo view vw_ThongKeSanPhamYeuThich'
GO

-- =================================================================
-- 8. STORED PROCEDURE: ĐẾM SỐ LƯỢNG SẢN PHẨM YÊU THÍCH
-- =================================================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_DemSoLuongYeuThich]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_DemSoLuongYeuThich]
GO

CREATE PROCEDURE [dbo].[sp_DemSoLuongYeuThich]
    @IdKhachHang NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        SELECT COUNT(dsy.[Id]) AS [SoLuongYeuThich]
        FROM [dbo].[DanhSachYeuThich] dsy
        INNER JOIN [dbo].[HangHoa] hh ON dsy.[IdHangHoa] = hh.[Id]
        WHERE dsy.[IdKhachHang] = @IdKhachHang
            AND dsy.[Active] = 1
            AND hh.[Active] = 1;
            
    END TRY
    BEGIN CATCH
        SELECT 0 AS [SoLuongYeuThich];
    END CATCH
END
GO

PRINT 'Đã tạo stored procedure sp_DemSoLuongYeuThich'
GO

-- =================================================================
-- 9. SAMPLE DATA (TÙY CHỌN - CHỈ ĐỂ TEST)
-- =================================================================

-- Uncomment phần này nếu muốn thêm dữ liệu mẫu để test
/*
-- Thêm một vài dữ liệu mẫu (chỉ dùng để test)
IF EXISTS (SELECT 1 FROM [dbo].[KhachHang] WHERE [Id] = 'test-customer-1')
    AND EXISTS (SELECT 1 FROM [dbo].[HangHoa] WHERE [Id] = 1)
BEGIN
    EXEC [dbo].[sp_ThemVaoDanhSachYeuThich] 
        @IdKhachHang = 'test-customer-1',
        @IdHangHoa = 1,
        @GhiChu = N'Sản phẩm test yêu thích';
    
    PRINT 'Đã thêm dữ liệu mẫu'
END
*/

-- =================================================================
-- 10. KIỂM TRA KẾT QUẢ
-- =================================================================

PRINT '=== KIỂM TRA CẤU TRÚC ĐÃ TẠO ==='

-- Kiểm tra bảng
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DanhSachYeuThich]') AND type in (N'U'))
    PRINT '✓ Bảng DanhSachYeuThich: OK'
ELSE
    PRINT '✗ Bảng DanhSachYeuThich: FAILED'

-- Kiểm tra indexes
IF EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[DanhSachYeuThich]') AND name = 'IX_DanhSachYeuThich_IdKhachHang')
    PRINT '✓ Index IdKhachHang: OK'
ELSE
    PRINT '✗ Index IdKhachHang: FAILED'

-- Kiểm tra stored procedures
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_ThemVaoDanhSachYeuThich]') AND type in (N'P', N'PC'))
    PRINT '✓ Stored Procedure sp_ThemVaoDanhSachYeuThich: OK'
ELSE
    PRINT '✗ Stored Procedure sp_ThemVaoDanhSachYeuThich: FAILED'

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_XoaKhoiDanhSachYeuThich]') AND type in (N'P', N'PC'))
    PRINT '✓ Stored Procedure sp_XoaKhoiDanhSachYeuThich: OK'
ELSE
    PRINT '✗ Stored Procedure sp_XoaKhoiDanhSachYeuThich: FAILED'

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_LayDanhSachYeuThichTheoKhachHang]') AND type in (N'P', N'PC'))
    PRINT '✓ Stored Procedure sp_LayDanhSachYeuThichTheoKhachHang: OK'
ELSE
    PRINT '✗ Stored Procedure sp_LayDanhSachYeuThichTheoKhachHang: FAILED'

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_DemSoLuongYeuThich]') AND type in (N'P', N'PC'))
    PRINT '✓ Stored Procedure sp_DemSoLuongYeuThich: OK'
ELSE
    PRINT '✗ Stored Procedure sp_DemSoLuongYeuThich: FAILED'

-- Kiểm tra function
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[fn_KiemTraSanPhamYeuThich]') AND type in (N'FN', N'IF', N'TF', N'FS', N'FT'))
    PRINT '✓ Function fn_KiemTraSanPhamYeuThich: OK'
ELSE
    PRINT '✗ Function fn_KiemTraSanPhamYeuThich: FAILED'

-- Kiểm tra view
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_ThongKeSanPhamYeuThich]'))
    PRINT '✓ View vw_ThongKeSanPhamYeuThich: OK'
ELSE
    PRINT '✗ View vw_ThongKeSanPhamYeuThich: FAILED'

PRINT '=== HOÀN THÀNH TẠO CẤU TRÚC WISHLIST ==='
PRINT ''
PRINT 'Đã tạo thành công:'
PRINT '- Bảng DanhSachYeuThich với đúng data types'
PRINT '- 3 Indexes tối ưu performance'
PRINT '- 4 Stored Procedures'
PRINT '- 1 Function kiểm tra'
PRINT '- 1 View thống kê'
PRINT ''
PRINT '=========================================='
GO
