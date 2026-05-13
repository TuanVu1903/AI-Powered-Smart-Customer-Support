using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    /// <summary>
    /// Repository for ProductColor table
    /// Handles product color operations
    /// </summary>
    public class ProductColorRepository : BaseRepository
    {
        public ProductColorRepository(IDbConnection connection) : base(connection) { }

        /// <summary>
        /// Get all colors for a product
        /// </summary>
        public IEnumerable<ProductColor> GetByProductId(long productId)
        {
            var sql = @"
                SELECT * 
                FROM ProductColor
                WHERE IdHangHoa = @ProductId AND Active = 1
                ORDER BY ColorName";
            return connection.Query<ProductColor>(sql, new { ProductId = productId });
        }

        /// <summary>
        /// Get color by ID
        /// </summary>
        public ProductColor GetById(long id)
        {
            var sql = "SELECT * FROM ProductColor WHERE Id = @Id";
            return connection.QuerySingleOrDefault<ProductColor>(sql, new { Id = id });
        }

        /// <summary>
        /// Add new color
        /// </summary>
        public int Add(ProductColor color)
        {
            var sql = @"
                INSERT INTO ProductColor 
                (IdHangHoa, ColorName, ColorCode, ImageUrl, StockQuantity, Active)
                VALUES 
                (@IdHangHoa, @ColorName, @ColorCode, @ImageUrl, @StockQuantity, @Active)";
            return connection.Execute(sql, color);
        }

        /// <summary>
        /// Update color
        /// </summary>
        public int Update(ProductColor color)
        {
            var sql = @"
                UPDATE ProductColor 
                SET 
                    ColorName = @ColorName,
                    ColorCode = @ColorCode,
                    ImageUrl = @ImageUrl,
                    StockQuantity = @StockQuantity,
                    Active = @Active
                WHERE Id = @Id";
            return connection.Execute(sql, color);
        }

        /// <summary>
        /// Delete color
        /// </summary>
        public int Delete(long id)
        {
            var sql = "DELETE FROM ProductColor WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }

        /// <summary>
        /// Search products by color name
        /// </summary>
        public IEnumerable<long> SearchProductIdsByColor(string colorName)
        {
            var sql = @"
                SELECT DISTINCT IdHangHoa 
                FROM ProductColor
                WHERE ColorName COLLATE Vietnamese_CI_AI LIKE @ColorName
                    AND Active = 1
                    AND StockQuantity > 0";
            return connection.Query<long>(sql, new { ColorName = $"%{colorName}%" });
        }

        /// <summary>
        /// Check if color exists for product
        /// </summary>
        public bool ColorExists(long productId, string colorName)
        {
            var sql = @"
                SELECT COUNT(*) 
                FROM ProductColor
                WHERE IdHangHoa = @ProductId 
                    AND ColorName COLLATE Vietnamese_CI_AI = @ColorName";
            return connection.ExecuteScalar<int>(sql, new { ProductId = productId, ColorName = colorName }) > 0;
        }
    }
}

