using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    /// <summary>
    /// Repository for ProductSize table
    /// Handles product size operations
    /// </summary>
    public class ProductSizeRepository : BaseRepository
    {
        public ProductSizeRepository(IDbConnection connection) : base(connection) { }

        /// <summary>
        /// Get all sizes for a product
        /// </summary>
        public IEnumerable<ProductSize> GetByProductId(long productId)
        {
            var sql = @"
                SELECT * 
                FROM ProductSize
                WHERE IdHangHoa = @ProductId AND Active = 1
                ORDER BY 
                    CASE 
                        WHEN SizeName IN ('XS', 'S', 'M', 'L', 'XL', 'XXL', 'XXXL') 
                        THEN CHARINDEX(SizeName, 'XS,S,M,L,XL,XXL,XXXL')
                        ELSE 999
                    END,
                    TRY_CAST(SizeName AS INT),
                    SizeName";
            return connection.Query<ProductSize>(sql, new { ProductId = productId });
        }

        /// <summary>
        /// Get size by ID
        /// </summary>
        public ProductSize GetById(long id)
        {
            var sql = "SELECT * FROM ProductSize WHERE Id = @Id";
            return connection.QuerySingleOrDefault<ProductSize>(sql, new { Id = id });
        }

        /// <summary>
        /// Add new size
        /// </summary>
        public int Add(ProductSize size)
        {
            var sql = @"
                INSERT INTO ProductSize 
                (IdHangHoa, SizeName, StockQuantity, Active)
                VALUES 
                (@IdHangHoa, @SizeName, @StockQuantity, @Active)";
            return connection.Execute(sql, size);
        }

        /// <summary>
        /// Update size
        /// </summary>
        public int Update(ProductSize size)
        {
            var sql = @"
                UPDATE ProductSize 
                SET 
                    SizeName = @SizeName,
                    StockQuantity = @StockQuantity,
                    Active = @Active
                WHERE Id = @Id";
            return connection.Execute(sql, size);
        }

        /// <summary>
        /// Delete size
        /// </summary>
        public int Delete(long id)
        {
            var sql = "DELETE FROM ProductSize WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }

        /// <summary>
        /// Search products by size name
        /// </summary>
        public IEnumerable<long> SearchProductIdsBySize(string sizeName)
        {
            var sql = @"
                SELECT DISTINCT IdHangHoa 
                FROM ProductSize
                WHERE SizeName COLLATE Vietnamese_CI_AI LIKE @SizeName
                    AND Active = 1
                    AND StockQuantity > 0";
            return connection.Query<long>(sql, new { SizeName = $"%{sizeName}%" });
        }

        /// <summary>
        /// Check if size exists for product
        /// </summary>
        public bool SizeExists(long productId, string sizeName)
        {
            var sql = @"
                SELECT COUNT(*) 
                FROM ProductSize
                WHERE IdHangHoa = @ProductId 
                    AND SizeName COLLATE Vietnamese_CI_AI = @SizeName";
            return connection.ExecuteScalar<int>(sql, new { ProductId = productId, SizeName = sizeName }) > 0;
        }
    }
}

