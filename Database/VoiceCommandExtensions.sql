-- =============================================
-- Voice Command Extensions for WebFashion
-- Tạo các bảng mở rộng cho voice agent
-- =============================================

USE [Fashion]
GO

-- =============================================
-- 1. Bảng VoiceCommandLog - Lưu lịch sử lệnh voice
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[VoiceCommandLog]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[VoiceCommandLog](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [IdKhachHang] [bigint] NULL,
        [Command] [nvarchar](500) NOT NULL,
        [Intent] [nvarchar](100) NULL,
        [Confidence] [float] NULL,
        [Success] [bit] NOT NULL DEFAULT(1),
        [ErrorMessage] [nvarchar](max) NULL,
        [CreatedDate] [datetime] NOT NULL DEFAULT(GETDATE()),
        [SessionId] [nvarchar](100) NULL,
        [UserAgent] [nvarchar](500) NULL,
        [IpAddress] [nvarchar](50) NULL,
        CONSTRAINT [PK_VoiceCommandLog] PRIMARY KEY CLUSTERED ([Id] ASC)
    )
    
    CREATE INDEX [IX_VoiceCommandLog_IdKhachHang] ON [dbo].[VoiceCommandLog] ([IdKhachHang])
    CREATE INDEX [IX_VoiceCommandLog_CreatedDate] ON [dbo].[VoiceCommandLog] ([CreatedDate] DESC)
    CREATE INDEX [IX_VoiceCommandLog_Intent] ON [dbo].[VoiceCommandLog] ([Intent])
    
    PRINT 'Created table VoiceCommandLog'
END
ELSE
    PRINT 'Table VoiceCommandLog already exists'
GO

-- =============================================
-- 2. Bảng ProductColor - Màu sắc sản phẩm
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ProductColor]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[ProductColor](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [IdHangHoa] [bigint] NOT NULL,
        [ColorName] [nvarchar](50) NOT NULL,
        [ColorCode] [nvarchar](20) NULL, -- Mã màu hex, ví dụ: #FFFFFF
        [ImageUrl] [nvarchar](500) NULL,
        [StockQuantity] [int] NOT NULL DEFAULT(0),
        [Active] [bit] NOT NULL DEFAULT(1),
        CONSTRAINT [PK_ProductColor] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_ProductColor_HangHoa] FOREIGN KEY([IdHangHoa]) 
            REFERENCES [dbo].[HangHoa] ([Id]) ON DELETE CASCADE
    )
    
    CREATE INDEX [IX_ProductColor_IdHangHoa] ON [dbo].[ProductColor] ([IdHangHoa])
    CREATE INDEX [IX_ProductColor_ColorName] ON [dbo].[ProductColor] ([ColorName])
    
    PRINT 'Created table ProductColor'
END
ELSE
    PRINT 'Table ProductColor already exists'
GO

-- =============================================
-- 3. Bảng ProductSize - Size sản phẩm
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ProductSize]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[ProductSize](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [IdHangHoa] [bigint] NOT NULL,
        [SizeName] [nvarchar](20) NOT NULL, -- S, M, L, XL, 38, 39, 40...
        [StockQuantity] [int] NOT NULL DEFAULT(0),
        [Active] [bit] NOT NULL DEFAULT(1),
        CONSTRAINT [PK_ProductSize] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_ProductSize_HangHoa] FOREIGN KEY([IdHangHoa]) 
            REFERENCES [dbo].[HangHoa] ([Id]) ON DELETE CASCADE
    )
    
    CREATE INDEX [IX_ProductSize_IdHangHoa] ON [dbo].[ProductSize] ([IdHangHoa])
    CREATE INDEX [IX_ProductSize_SizeName] ON [dbo].[ProductSize] ([SizeName])
    
    PRINT 'Created table ProductSize'
END
ELSE
    PRINT 'Table ProductSize already exists'
GO

-- =============================================
-- 4. Bảng ProductColorSize - Kết hợp màu và size
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ProductColorSize]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[ProductColorSize](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [IdHangHoa] [bigint] NOT NULL,
        [IdProductColor] [bigint] NOT NULL,
        [IdProductSize] [bigint] NOT NULL,
        [StockQuantity] [int] NOT NULL DEFAULT(0),
        [Active] [bit] NOT NULL DEFAULT(1),
        CONSTRAINT [PK_ProductColorSize] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_ProductColorSize_HangHoa] FOREIGN KEY([IdHangHoa]) 
            REFERENCES [dbo].[HangHoa] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProductColorSize_Color] FOREIGN KEY([IdProductColor]) 
            REFERENCES [dbo].[ProductColor] ([Id]),
        CONSTRAINT [FK_ProductColorSize_Size] FOREIGN KEY([IdProductSize]) 
            REFERENCES [dbo].[ProductSize] ([Id])
    )
    
    CREATE INDEX [IX_ProductColorSize_IdHangHoa] ON [dbo].[ProductColorSize] ([IdHangHoa])
    CREATE INDEX [IX_ProductColorSize_Color_Size] ON [dbo].[ProductColorSize] ([IdProductColor], [IdProductSize])
    
    PRINT 'Created table ProductColorSize'
END
ELSE
    PRINT 'Table ProductColorSize already exists'
GO

-- =============================================
-- 5. Bảng Brand - Thương hiệu
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Brand]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Brand](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [BrandName] [nvarchar](100) NOT NULL,
        [BrandName_vi] [nvarchar](100) NULL,
        [Description] [nvarchar](max) NULL,
        [LogoUrl] [nvarchar](500) NULL,
        [Website] [nvarchar](200) NULL,
        [Active] [bit] NOT NULL DEFAULT(1),
        CONSTRAINT [PK_Brand] PRIMARY KEY CLUSTERED ([Id] ASC)
    )
    
    CREATE INDEX [IX_Brand_BrandName] ON [dbo].[Brand] ([BrandName])
    CREATE INDEX [IX_Brand_Active] ON [dbo].[Brand] ([Active])
    
    PRINT 'Created table Brand'
END
ELSE
    PRINT 'Table Brand already exists'
GO

-- =============================================
-- 6. Thêm cột IdBrand vào bảng HangHoa
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[HangHoa]') AND name = 'IdBrand')
BEGIN
    ALTER TABLE [dbo].[HangHoa] ADD [IdBrand] [bigint] NULL
    
    ALTER TABLE [dbo].[HangHoa] ADD CONSTRAINT [FK_HangHoa_Brand] 
        FOREIGN KEY([IdBrand]) REFERENCES [dbo].[Brand] ([Id])
    
    CREATE INDEX [IX_HangHoa_IdBrand] ON [dbo].[HangHoa] ([IdBrand])
    
    PRINT 'Added IdBrand column to HangHoa table'
END
ELSE
    PRINT 'IdBrand column already exists in HangHoa table'
GO

-- =============================================
-- 7. Insert dữ liệu mẫu cho Brand
-- =============================================
IF NOT EXISTS (SELECT * FROM [dbo].[Brand])
BEGIN
    INSERT INTO [dbo].[Brand] ([BrandName], [BrandName_vi], [Description], [Active])
    VALUES 
        ('Nike', 'Nike', 'Thương hiệu thể thao hàng đầu thế giới', 1),
        ('Adidas', 'Adidas', 'Thương hiệu thể thao nổi tiếng', 1),
        ('Zara', 'Zara', 'Thời trang cao cấp Tây Ban Nha', 1),
        ('H&M', 'H&M', 'Thời trang Thụy Điển', 1),
        ('Uniqlo', 'Uniqlo', 'Thời trang Nhật Bản', 1),
        ('Gucci', 'Gucci', 'Thương hiệu xa xỉ Ý', 1),
        ('Prada', 'Prada', 'Thương hiệu xa xỉ Ý', 1),
        ('Chanel', 'Chanel', 'Thương hiệu xa xỉ Pháp', 1),
        ('Louis Vuitton', 'Louis Vuitton', 'Thương hiệu xa xỉ Pháp', 1),
        ('Puma', 'Puma', 'Thương hiệu thể thao Đức', 1),
        ('Local Brand', 'Thương hiệu nội địa', 'Các thương hiệu Việt Nam', 1),
        ('No Brand', 'Không thương hiệu', 'Sản phẩm không có thương hiệu', 1)
    
    PRINT 'Inserted sample data into Brand table'
END
ELSE
    PRINT 'Brand table already has data'
GO

-- =============================================
-- 8. Insert dữ liệu mẫu màu sắc cho một số sản phẩm
-- =============================================
-- Lấy 10 sản phẩm đầu tiên và thêm màu sắc
DECLARE @ProductId BIGINT
DECLARE @Counter INT = 0

DECLARE product_cursor CURSOR FOR 
    SELECT TOP 10 Id FROM [dbo].[HangHoa] WHERE Active = 1
    
OPEN product_cursor
FETCH NEXT FROM product_cursor INTO @ProductId

WHILE @@FETCH_STATUS = 0 AND @Counter < 10
BEGIN
    -- Thêm màu sắc cho sản phẩm
    IF NOT EXISTS (SELECT * FROM [dbo].[ProductColor] WHERE IdHangHoa = @ProductId)
    BEGIN
        INSERT INTO [dbo].[ProductColor] ([IdHangHoa], [ColorName], [ColorCode], [StockQuantity], [Active])
        VALUES 
            (@ProductId, N'Trắng', '#FFFFFF', 10, 1),
            (@ProductId, N'Đen', '#000000', 15, 1),
            (@ProductId, N'Xanh', '#0000FF', 8, 1),
            (@ProductId, N'Đỏ', '#FF0000', 12, 1)
    END
    
    -- Thêm size cho sản phẩm
    IF NOT EXISTS (SELECT * FROM [dbo].[ProductSize] WHERE IdHangHoa = @ProductId)
    BEGIN
        INSERT INTO [dbo].[ProductSize] ([IdHangHoa], [SizeName], [StockQuantity], [Active])
        VALUES 
            (@ProductId, 'S', 10, 1),
            (@ProductId, 'M', 15, 1),
            (@ProductId, 'L', 12, 1),
            (@ProductId, 'XL', 8, 1)
    END
    
    SET @Counter = @Counter + 1
    FETCH NEXT FROM product_cursor INTO @ProductId
END

CLOSE product_cursor
DEALLOCATE product_cursor

PRINT 'Added sample colors and sizes for first 10 products'
GO

-- =============================================
-- 9. Stored Procedure: Tìm kiếm sản phẩm theo màu
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_SearchProductsByColor]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_SearchProductsByColor]
GO

CREATE PROCEDURE [dbo].[sp_SearchProductsByColor]
    @ColorName NVARCHAR(50),
    @PageNumber INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize
    
    SELECT DISTINCT h.*
    FROM [dbo].[HangHoa] h
    INNER JOIN [dbo].[ProductColor] pc ON h.Id = pc.IdHangHoa
    WHERE pc.ColorName COLLATE Vietnamese_CI_AI LIKE '%' + @ColorName + '%'
        AND h.Active = 1
        AND pc.Active = 1
        AND pc.StockQuantity > 0
    ORDER BY h.Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
END
GO

PRINT 'Created stored procedure sp_SearchProductsByColor'
GO

-- =============================================
-- 10. Stored Procedure: Tìm kiếm sản phẩm theo size
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_SearchProductsBySize]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_SearchProductsBySize]
GO

CREATE PROCEDURE [dbo].[sp_SearchProductsBySize]
    @SizeName NVARCHAR(20),
    @PageNumber INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize
    
    SELECT DISTINCT h.*
    FROM [dbo].[HangHoa] h
    INNER JOIN [dbo].[ProductSize] ps ON h.Id = ps.IdHangHoa
    WHERE ps.SizeName COLLATE Vietnamese_CI_AI LIKE '%' + @SizeName + '%'
        AND h.Active = 1
        AND ps.Active = 1
        AND ps.StockQuantity > 0
    ORDER BY h.Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
END
GO

PRINT 'Created stored procedure sp_SearchProductsBySize'
GO

-- =============================================
-- 11. Stored Procedure: Tìm kiếm sản phẩm theo thương hiệu
-- =============================================
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_SearchProductsByBrand]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_SearchProductsByBrand]
GO

CREATE PROCEDURE [dbo].[sp_SearchProductsByBrand]
    @BrandName NVARCHAR(100),
    @PageNumber INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize
    
    SELECT h.*
    FROM [dbo].[HangHoa] h
    INNER JOIN [dbo].[Brand] b ON h.IdBrand = b.Id
    WHERE (b.BrandName COLLATE Vietnamese_CI_AI LIKE '%' + @BrandName + '%'
        OR b.BrandName_vi COLLATE Vietnamese_CI_AI LIKE '%' + @BrandName + '%')
        AND h.Active = 1
        AND b.Active = 1
    ORDER BY h.Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
END
GO

PRINT 'Created stored procedure sp_SearchProductsByBrand'
GO

-- =============================================
-- 12. View: Sản phẩm với thông tin đầy đủ
-- =============================================
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_ProductFullInfo]'))
    DROP VIEW [dbo].[vw_ProductFullInfo]
GO

CREATE VIEW [dbo].[vw_ProductFullInfo]
AS
SELECT 
    h.*,
    b.BrandName,
    b.BrandName_vi,
    nh.TenNhomHang,
    (SELECT COUNT(*) FROM ProductColor WHERE IdHangHoa = h.Id AND Active = 1) AS ColorCount,
    (SELECT COUNT(*) FROM ProductSize WHERE IdHangHoa = h.Id AND Active = 1) AS SizeCount,
    (SELECT STRING_AGG(ColorName, ', ') FROM ProductColor WHERE IdHangHoa = h.Id AND Active = 1) AS AvailableColors,
    (SELECT STRING_AGG(SizeName, ', ') FROM ProductSize WHERE IdHangHoa = h.Id AND Active = 1) AS AvailableSizes
FROM [dbo].[HangHoa] h
LEFT JOIN [dbo].[Brand] b ON h.IdBrand = b.Id
LEFT JOIN [dbo].[NhomHang] nh ON h.IdNhomHang = nh.Id
WHERE h.Active = 1
GO

PRINT 'Created view vw_ProductFullInfo'
GO

PRINT '=========================================='
PRINT 'Voice Command Extensions completed successfully!'
PRINT 'Created tables: VoiceCommandLog, ProductColor, ProductSize, ProductColorSize, Brand'
PRINT 'Created stored procedures: sp_SearchProductsByColor, sp_SearchProductsBySize, sp_SearchProductsByBrand'
PRINT 'Created view: vw_ProductFullInfo'
PRINT '=========================================='
GO

