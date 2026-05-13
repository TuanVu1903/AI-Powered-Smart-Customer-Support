using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    /// <summary>
    /// Repository for Brand table
    /// Handles brand operations
    /// </summary>
    public class BrandRepository : BaseRepository
    {
        public BrandRepository(IDbConnection connection) : base(connection) { }

        /// <summary>
        /// Get all brands
        /// </summary>
        public IEnumerable<Brand> GetAll()
        {
            var sql = @"
                SELECT * 
                FROM Brand
                WHERE Active = 1
                ORDER BY BrandName";
            return connection.Query<Brand>(sql);
        }

        /// <summary>
        /// Get brand by ID
        /// </summary>
        public Brand GetById(long id)
        {
            var sql = "SELECT * FROM Brand WHERE Id = @Id";
            return connection.QuerySingleOrDefault<Brand>(sql, new { Id = id });
        }

        /// <summary>
        /// Get brand by name
        /// </summary>
        public Brand GetByName(string brandName)
        {
            var sql = @"
                SELECT * 
                FROM Brand
                WHERE BrandName COLLATE Vietnamese_CI_AI = @BrandName
                    OR BrandName_vi COLLATE Vietnamese_CI_AI = @BrandName";
            return connection.QuerySingleOrDefault<Brand>(sql, new { BrandName = brandName });
        }

        /// <summary>
        /// Search brands
        /// </summary>
        public IEnumerable<Brand> Search(string keyword)
        {
            var sql = @"
                SELECT * 
                FROM Brand
                WHERE (BrandName COLLATE Vietnamese_CI_AI LIKE @Keyword
                    OR BrandName_vi COLLATE Vietnamese_CI_AI LIKE @Keyword
                    OR Description COLLATE Vietnamese_CI_AI LIKE @Keyword)
                    AND Active = 1
                ORDER BY BrandName";
            return connection.Query<Brand>(sql, new { Keyword = $"%{keyword}%" });
        }

        /// <summary>
        /// Add new brand
        /// </summary>
        public int Add(Brand brand)
        {
            var sql = @"
                INSERT INTO Brand 
                (BrandName, BrandName_vi, Description, LogoUrl, Website, Active)
                VALUES 
                (@BrandName, @BrandName_vi, @Description, @LogoUrl, @Website, @Active)";
            return connection.Execute(sql, brand);
        }

        /// <summary>
        /// Update brand
        /// </summary>
        public int Update(Brand brand)
        {
            var sql = @"
                UPDATE Brand 
                SET 
                    BrandName = @BrandName,
                    BrandName_vi = @BrandName_vi,
                    Description = @Description,
                    LogoUrl = @LogoUrl,
                    Website = @Website,
                    Active = @Active
                WHERE Id = @Id";
            return connection.Execute(sql, brand);
        }

        /// <summary>
        /// Delete brand
        /// </summary>
        public int Delete(long id)
        {
            var sql = "DELETE FROM Brand WHERE Id = @Id";
            return connection.Execute(sql, new { Id = id });
        }

        /// <summary>
        /// Get products by brand
        /// </summary>
        public IEnumerable<HangHoa> GetProductsByBrand(long brandId)
        {
            var sql = @"
                SELECT * 
                FROM HangHoa
                WHERE IdBrand = @BrandId AND Active = 1
                ORDER BY Id DESC";
            return connection.Query<HangHoa>(sql, new { BrandId = brandId });
        }

        /// <summary>
        /// Search products by brand name
        /// </summary>
        public IEnumerable<long> SearchProductIdsByBrand(string brandName)
        {
            var sql = @"
                SELECT h.Id 
                FROM HangHoa h
                INNER JOIN Brand b ON h.IdBrand = b.Id
                WHERE (b.BrandName COLLATE Vietnamese_CI_AI LIKE @BrandName
                    OR b.BrandName_vi COLLATE Vietnamese_CI_AI LIKE @BrandName)
                    AND h.Active = 1
                    AND b.Active = 1";
            return connection.Query<long>(sql, new { BrandName = $"%{brandName}%" });
        }
    }
}

