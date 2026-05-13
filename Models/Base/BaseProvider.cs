using System.Data;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace WebApp.Models.Base
{
    public class BaseProvider
    {
        public IDbConnection Connection { get; }
        private IConfiguration Configuration { get; }

        public BaseProvider(IConfiguration configuration)
        {
            Configuration = configuration;
            var connectionString = Configuration.GetConnectionString("Fashion"); // Thay "Fashion" bằng tên chuỗi kết nối của bạn
            Connection = new SqlConnection(connectionString);
        }
    }
}
