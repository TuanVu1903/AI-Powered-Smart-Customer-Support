using Dapper;
using System.Data;
using System.Collections.Generic;
using WebApp.Models;

namespace WebApp.Models.Repositories
{
    /// <summary>
    /// Repository for VoiceCommandLog table
    /// Handles logging and retrieving voice command history
    /// </summary>
    public class VoiceCommandLogRepository : BaseRepository
    {
        public VoiceCommandLogRepository(IDbConnection connection) : base(connection) { }

        /// <summary>
        /// Add new voice command log
        /// </summary>
        public int Add(VoiceCommandLog log)
        {
            var sql = @"
                INSERT INTO VoiceCommandLog 
                (IdKhachHang, Command, Intent, Confidence, Success, ErrorMessage, CreatedDate, SessionId, UserAgent, IpAddress)
                VALUES 
                (@IdKhachHang, @Command, @Intent, @Confidence, @Success, @ErrorMessage, @CreatedDate, @SessionId, @UserAgent, @IpAddress)";
            return connection.Execute(sql, log);
        }

        /// <summary>
        /// Get logs by customer ID with pagination
        /// </summary>
        public IEnumerable<VoiceCommandLog> GetByCustomerId(long customerId, int page = 1, int pageSize = 50)
        {
            var offset = (page - 1) * pageSize;
            var sql = @"
                SELECT * 
                FROM VoiceCommandLog
                WHERE IdKhachHang = @CustomerId
                ORDER BY CreatedDate DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return connection.Query<VoiceCommandLog>(sql, new { CustomerId = customerId, Offset = offset, PageSize = pageSize });
        }

        /// <summary>
        /// Get logs by session ID
        /// </summary>
        public IEnumerable<VoiceCommandLog> GetBySessionId(string sessionId)
        {
            var sql = @"
                SELECT * 
                FROM VoiceCommandLog
                WHERE SessionId = @SessionId
                ORDER BY CreatedDate DESC";
            return connection.Query<VoiceCommandLog>(sql, new { SessionId = sessionId });
        }

        /// <summary>
        /// Get recent logs with pagination
        /// </summary>
        public IEnumerable<VoiceCommandLog> GetRecent(int page = 1, int pageSize = 100)
        {
            var offset = (page - 1) * pageSize;
            var sql = @"
                SELECT * 
                FROM VoiceCommandLog
                ORDER BY CreatedDate DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return connection.Query<VoiceCommandLog>(sql, new { Offset = offset, PageSize = pageSize });
        }

        /// <summary>
        /// Get statistics by intent
        /// </summary>
        public IEnumerable<dynamic> GetStatsByIntent(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var sql = @"
                SELECT 
                    Intent,
                    COUNT(*) AS TotalCommands,
                    SUM(CASE WHEN Success = 1 THEN 1 ELSE 0 END) AS SuccessCount,
                    SUM(CASE WHEN Success = 0 THEN 1 ELSE 0 END) AS FailureCount,
                    AVG(Confidence) AS AvgConfidence
                FROM VoiceCommandLog
                WHERE (@FromDate IS NULL OR CreatedDate >= @FromDate)
                    AND (@ToDate IS NULL OR CreatedDate <= @ToDate)
                GROUP BY Intent
                ORDER BY TotalCommands DESC";
            return connection.Query(sql, new { FromDate = fromDate, ToDate = toDate });
        }

        /// <summary>
        /// Get total count
        /// </summary>
        public int GetTotalCount(long? customerId = null)
        {
            var sql = @"
                SELECT COUNT(*) 
                FROM VoiceCommandLog
                WHERE (@CustomerId IS NULL OR IdKhachHang = @CustomerId)";
            return connection.ExecuteScalar<int>(sql, new { CustomerId = customerId });
        }

        /// <summary>
        /// Delete old logs (cleanup)
        /// </summary>
        public int DeleteOldLogs(int daysToKeep = 90)
        {
            var sql = @"
                DELETE FROM VoiceCommandLog
                WHERE CreatedDate < DATEADD(DAY, -@DaysToKeep, GETDATE())";
            return connection.Execute(sql, new { DaysToKeep = daysToKeep });
        }
    }
}

