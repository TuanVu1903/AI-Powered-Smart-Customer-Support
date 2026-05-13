//using CsvHelper;
//using CsvHelper.Configuration;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Extensions.Configuration;
//using System.Globalization;
//using System.IO;
//using System.Linq;
//using System.Text;
//using WebApp.Models;
//using System.Data.SqlClient;
//using Dapper;
//using System.Data;

//namespace WebApp.Controllers
//{
//    public class DataImportController : ControllerBase
//    {
//        private readonly IConfiguration _configuration;
//        private readonly IDbConnection _connection;

//        public DataImportController(IConfiguration configuration)
//        {
//            _configuration = configuration;
//            _connection = new SqlConnection(_configuration.GetConnectionString("Fashion"));
//        }

//        [HttpPost("api/ImportData")]
//        public IActionResult ImportData()
//        {
//            var filePath = ".\\Data\\styles.csv";

//            // Đọc dữ liệu từ file CSV
//            var records = ReadCsv(filePath);

//            foreach (var record in records)
//            {
//                try
//                {
//                    // Kiểm tra nếu nhóm hàng chưa có trong cơ sở dữ liệu
//                    var nhomHang = _connection.QueryFirstOrDefault<NhomHang>(
//                        "SELECT * FROM NhomHang WHERE TenNhomHang = @TenNhomHang",
//                        new { TenNhomHang = record.MasterCategory }
//                    );

//                    // Nếu chưa có, insert vào bảng NhomHang
//                    if (nhomHang == null)
//                    {
//                        _connection.Execute(
//                            "INSERT INTO NhomHang (TenNhomHang, MoTa) VALUES (@TenNhomHang, @MoTa)",
//                            new { TenNhomHang = record.MasterCategory, MoTa = record.MasterCategory }
//                        );

//                        // Lấy lại id của nhóm hàng vừa insert
//                        nhomHang = _connection.QueryFirstOrDefault<NhomHang>(
//                            "SELECT * FROM NhomHang WHERE TenNhomHang = @TenNhomHang",
//                            new { TenNhomHang = record.MasterCategory }
//                        );
//                    }

//                    // Insert vào bảng HangHoa
//                    var maHangHoa = "HH_" + Guid.NewGuid().ToString("N").Substring(0, 8); // Tạo mã hàng hóa ngẫu nhiên
//                    var moTa = $"{record.ProductDisplayName} cho {record.Gender} bộ phận {record.SubCategory}";

//                    _connection.Execute(
//                        "INSERT INTO HangHoa (MaHangHoa, idNhomHang, TenHangHoa, DonViTinh, GiaBan, URLHinhAnhChinh, MoTa, Active) " +
//                        "VALUES (@MaHangHoa, @idNhomHang, @TenHangHoa, @DonViTinh, @GiaBan, @URLHinhAnhChinh, @MoTa, @Active)",
//                        new
//                        {
//                            MaHangHoa = maHangHoa,
//                            idNhomHang = nhomHang.Id,
//                            TenHangHoa = record.ProductDisplayName,
//                            DonViTinh = "Cai",
//                            GiaBan = 100000,
//                            URLHinhAnhChinh = record.Id + ".jpg",
//                            MoTa = moTa,
//                            Active = true
//                        }
//                    );
//                }
//                catch (Exception ex)
//                {
//                    // Xử lý lỗi nếu có và tiếp tục
//                    continue;
//                }
//            }

//            return Ok(new { message = "Import dữ liệu thành công!" });
//        }

//        private IEnumerable<CsvRecord> ReadCsv(string filePath)
//        {
//            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
//            {
//                HasHeaderRecord = true, // Đảm bảo file CSV có tiêu đề
//                BadDataFound = null // Bỏ qua dữ liệu không hợp lệ
//            };

//            using var reader = new StreamReader(filePath, Encoding.UTF8);
//            using var csv = new CsvReader(reader, config);

//            csv.Context.RegisterClassMap<CsvRecordMap>(); // Đăng ký ánh xạ lớp

//            return csv.GetRecords<CsvRecord>().ToList();
//        }


//    }

//    // Model cho mỗi dòng trong CSV
//    public class CsvRecord
//    {
//        public int Id { get; set; }
//        public string Gender { get; set; }
//        public string MasterCategory { get; set; }
//        public string SubCategory { get; set; }
//        public string ArticleType { get; set; }
//        public string BaseColour { get; set; }
//        public string Season { get; set; }
//        public int? Year { get; set; }  // Thay đổi thành int? để chấp nhận giá trị null
//        public string Usage { get; set; }
//        public string ProductDisplayName { get; set; }
//    }


//    // Định nghĩa ánh xạ các cột trong CSV vào các thuộc tính của CsvRecord
//    public class CsvRecordMap : ClassMap<CsvRecord>
//    {
//        public CsvRecordMap()
//        {
//            Map(m => m.Id).Index(0);
//            Map(m => m.Gender).Index(1);
//            Map(m => m.MasterCategory).Index(2);
//            Map(m => m.SubCategory).Index(3);
//            Map(m => m.ArticleType).Index(4);
//            Map(m => m.BaseColour).Index(5);
//            Map(m => m.Season).Index(6);
//            Map(m => m.Year).Index(7).TypeConverterOption.NullValues(""); // Chấp nhận giá trị trống
//            Map(m => m.Usage).Index(8);
//            Map(m => m.ProductDisplayName).Index(9);
//        }
//    }


//    // Model NhomHang
//    public class NhomHang
//    {
//        public long Id { get; set; }
//        public string TenNhomHang { get; set; }
//        public string MoTa { get; set; }
//    }

//    // Model HangHoa
//    public class HangHoa
//    {
//        public long Id { get; set; }
//        public string MaHangHoa { get; set; }
//        public long idNhomHang { get; set; }
//        public string TenHangHoa { get; set; }
//        public string DonViTinh { get; set; }
//        public float GiaBan { get; set; }
//        public string URLHinhAnhChinh { get; set; }
//        public string MoTa { get; set; }
//        public bool Active { get; set; }
//    }
//}
