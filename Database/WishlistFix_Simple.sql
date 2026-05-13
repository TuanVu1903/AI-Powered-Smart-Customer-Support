-- =================================================================
-- WISHLIST FIX - SCRIPT ĐƠN GIẢN SỬA LỖI
-- Chỉ sửa những lỗi cần thiết
-- =================================================================

-- Sử dụng database của bạn
USE [WebFashion] -- Thay đổi tên database nếu cần
GO

-- =================================================================
-- 1. XÓA CÁC OBJECT CŨ NẾU CÓ LỖI
-- =================================================================

-- Xóa bảng cũ nếu có lỗi
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DanhSachYeuThthich]') AND type in (N'U'))
BEGIN
    DROP TABLE [dbo].[DanhSachYeuThthich]
    PRINT 'Đã xóa bảng DanhSachYeuThthich cũ (có lỗi tên)'
END

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DanhSachYeuThich]') AND type in (N'U'))
BEGIN
    DROP TABLE [dbo].[DanhSachYeuThich]
    PRINT 'Đã xóa bảng DanhSachYeuThich cũ'
END

-- =================================================================
-- 2. TẠO BẢNG ĐÚNG
-- =================================================================

CREATE TABLE [dbo].[DanhSachYeuThich] (
    [Id] BIGINT IDENTITY(1,1) NOT NULL,
    [IdKhachHang] NVARCHAR(450) NOT NULL,  -- Khớp với KhachHang.Id
    [IdHangHoa] BIGINT NOT NULL,           -- Khớp với HangHoa.Id  
    [NgayThem] DATETIME2(7) NOT NULL DEFAULT GETDATE(),
    [GhiChu] NVARCHAR(MAX) NULL,
    [Active] BIT NOT NULL DEFAULT 1,
    
    CONSTRAINT [PK_DanhSachYeuThich] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_DanhSachYeuThich] UNIQUE ([IdKhachHang], [IdHangHoa])
)
GO

PRINT 'Đã tạo bảng DanhSachYeuThich với data types đúng'

-- =================================================================
-- 3. TẠO FOREIGN KEYS (NẾU CẦN)
-- =================================================================

-- Chỉ tạo foreign key nếu bảng tham chiếu tồn tại
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[KhachHang]') AND type in (N'U'))
BEGIN
    ALTER TABLE [dbo].[DanhSachYeuThich]
    ADD CONSTRAINT [FK_DanhSachYeuThich_KhachHang] 
    FOREIGN KEY ([IdKhachHang]) REFERENCES [dbo].[KhachHang] ([Id])
    PRINT 'Đã tạo foreign key tới KhachHang'
END
ELSE
BEGIN
    PRINT 'Bảng KhachHang không tồn tại - bỏ qua foreign key'
END

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[HangHoa]') AND type in (N'U'))
BEGIN
    ALTER TABLE [dbo].[DanhSachYeuThich]
    ADD CONSTRAINT [FK_DanhSachYeuThich_HangHoa] 
    FOREIGN KEY ([IdHangHoa]) REFERENCES [dbo].[HangHoa] ([Id])
    PRINT 'Đã tạo foreign key tới HangHoa'
END
ELSE
BEGIN
    PRINT 'Bảng HangHoa không tồn tại - bỏ qua foreign key'
END

-- =================================================================
-- 4. TẠO INDEXES
-- =================================================================

CREATE NONCLUSTERED INDEX [IX_DanhSachYeuThich_IdKhachHang] 
ON [dbo].[DanhSachYeuThich] ([IdKhachHang])
GO

CREATE NONCLUSTERED INDEX [IX_DanhSachYeuThich_IdHangHoa] 
ON [dbo].[DanhSachYeuThich] ([IdHangHoa])
GO

PRINT 'Đã tạo indexes'

-- =================================================================
-- 5. TẠO STORED PROCEDURES ĐƠN GIẢN
-- =================================================================

-- Procedure thêm vào wishlist
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_ThemVaoDanhSachYeuThich]') AND type in (N'P'))
    DROP PROCEDURE [dbo].[sp_ThemVaoDanhSachYeuThich]
GO

CREATE PROCEDURE [dbo].[sp_ThemVaoDanhSachYeuThich]
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT,
    @GhiChu NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    IF EXISTS (SELECT 1 FROM [DanhSachYeuThich] WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa)
    BEGIN
        UPDATE [DanhSachYeuThich] 
        SET [Active] = 1, [GhiChu] = @GhiChu, [NgayThem] = GETDATE()
        WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa;
        
        SELECT 'EXISTS' AS [Result], [Id] FROM [DanhSachYeuThich] 
        WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa;
    END
    ELSE
    BEGIN
        INSERT INTO [DanhSachYeuThich] ([IdKhachHang], [IdHangHoa], [GhiChu])
        VALUES (@IdKhachHang, @IdHangHoa, @GhiChu);
        
        SELECT 'ADDED' AS [Result], SCOPE_IDENTITY() AS [Id];
    END
END
GO

-- Procedure xóa khỏi wishlist
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_XoaKhoiDanhSachYeuThich]') AND type in (N'P'))
    DROP PROCEDURE [dbo].[sp_XoaKhoiDanhSachYeuThich]
GO

CREATE PROCEDURE [dbo].[sp_XoaKhoiDanhSachYeuThich]
    @IdKhachHang NVARCHAR(450),
    @IdHangHoa BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    
    DELETE FROM [DanhSachYeuThich] 
    WHERE [IdKhachHang] = @IdKhachHang AND [IdHangHoa] = @IdHangHoa;
    
    SELECT 'REMOVED' AS [Result], @@ROWCOUNT AS [RowsAffected];
END
GO

-- Procedure lấy danh sách
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_LayDanhSachYeuThichTheoKhachHang]') AND type in (N'P'))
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
    
    -- Lấy danh sách
    SELECT
        dsy.[Id], dsy.[IdKhachHang], dsy.[IdHangHoa], dsy.[NgayThem], dsy.[GhiChu],
        hh.[MaHangHoa], hh.[TenHangHoa], hh.[TenHangHoa_vi], hh.[GiaBan], hh.[UrlhinhAnhChinh]
    FROM [DanhSachYeuThich] dsy
    INNER JOIN [HangHoa] hh ON dsy.[IdHangHoa] = hh.[Id]
    WHERE dsy.[IdKhachHang] = @IdKhachHang
        AND dsy.[Active] = 1
        AND (@Search IS NULL OR hh.[TenHangHoa_vi] LIKE '%' + @Search + '%')
    ORDER BY dsy.[NgayThem] DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

    -- Lấy tổng số
    SELECT COUNT(*) AS [TotalCount]
    FROM [DanhSachYeuThich] dsy
    INNER JOIN [HangHoa] hh ON dsy.[IdHangHoa] = hh.[Id]
    WHERE dsy.[IdKhachHang] = @IdKhachHang
        AND dsy.[Active] = 1
        AND (@Search IS NULL OR hh.[TenHangHoa_vi] LIKE '%' + @Search + '%');
END
GO

-- =================================================================
-- 6. TẠO FUNCTION ĐƠN GIẢN
-- =================================================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[fn_KiemTraSanPhamYeuThich]') AND type in (N'FN'))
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
        SELECT 1 FROM [DanhSachYeuThich] 
        WHERE [IdKhachHang] = @IdKhachHang 
            AND [IdHangHoa] = @IdHangHoa 
            AND [Active] = 1
    )
        SET @Result = 1;
    
    RETURN @Result;
END
GO

PRINT 'Đã tạo stored procedures và function'

-- =================================================================
-- 7. KIỂM TRA KẾT QUẢ
-- =================================================================

PRINT '=== KIỂM TRA KẾT QUẢ ==='

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DanhSachYeuThich]') AND type in (N'U'))
    PRINT '✓ Bảng DanhSachYeuThich: OK'

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_ThemVaoDanhSachYeuThich]') AND type in (N'P'))
    PRINT '✓ SP sp_ThemVaoDanhSachYeuThich: OK'

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_XoaKhoiDanhSachYeuThich]') AND type in (N'P'))
    PRINT '✓ SP sp_XoaKhoiDanhSachYeuThich: OK'

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_LayDanhSachYeuThichTheoKhachHang]') AND type in (N'P'))
    PRINT '✓ SP sp_LayDanhSachYeuThichTheoKhachHang: OK'

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[fn_KiemTraSanPhamYeuThich]') AND type in (N'FN'))
    PRINT '✓ Function fn_KiemTraSanPhamYeuThich: OK'

PRINT '=== HOÀN THÀNH ==='
PRINT 'Database schema cho Wishlist đã được tạo thành công!'
GO
