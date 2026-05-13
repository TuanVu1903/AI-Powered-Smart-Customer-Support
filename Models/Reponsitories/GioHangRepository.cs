using Dapper;
using Newtonsoft.Json;
using System.Data;
using System.Text.Json;
using WebApp.Models;

public class CustomerPrediction
{
    public long IdKhachHang { get; set; }
    public List<GioHang> gioHang { get; set; }
}
public class ResponseToPrediction{
    public string MaGioHang { get; set; }
    public long idKhachHang { get; set; }
    public long idHangHoa { get; set; }
}
namespace WebApp.Models
{
    public class GioHangRepository : BaseRepository
    {
        public GioHangRepository(IDbConnection connection) : base(connection) { }

        public IEnumerable<GioHang> GetAll()
        {
            return connection.Query<GioHang>("SELECT * FROM GioHang");
        }
public List<ResponseToPrediction> geGioHangByKHToPredict(long idKh)
{
    string sql = @"
        SELECT 
            [MaGioHang],
            [idKhachHang],
            [idHangHoa]
        FROM GioHang
        WHERE IdKhachHang = @Id AND DaThanhToan = 1";

    // Thực thi truy vấn và ánh xạ kết quả tới danh sách ResponseToPrediction
    List<ResponseToPrediction> result = connection.Query<ResponseToPrediction>(sql, new { Id = idKh }).ToList();
    return result;
}

// Phương thức mới: Lấy TẤT CẢ giao dịch để chạy Apriori
public List<ResponseToPrediction> GetAllTransactionsForApriori()
{
    string sql = @"
        SELECT 
            [MaGioHang],
            [idKhachHang],
            [idHangHoa]
        FROM GioHang
        WHERE DaThanhToan = 1
        ORDER BY MaGioHang";

    List<ResponseToPrediction> result = connection.Query<ResponseToPrediction>(sql).ToList();
    return result;
}

        public List<GioHang> GetListByIdKH(long id)
        {
            string sql = @"
        SELECT 
            *
        FROM GioHang
        WHERE IdKhachHang = @Id AND DaThanhToan = 0";

            return connection.Query<GioHang>(sql, new { Id = id }).ToList();
        }
        public List<CustomerPrediction> GetToPredict()
{
    string sql = @"
        SELECT 
            idKhachHang,
            (
                SELECT 
                    idHangHoa,
                    Size,
                    color,
                    SoLuong,
                    NgayThanhToan,
                    MaGioHang
                FROM [FashionTMDT].[dbo].[GioHang]
                WHERE idKhachHang = gh.idKhachHang AND DaThanhToan = 1
                FOR JSON AUTO, INCLUDE_NULL_VALUES
            ) AS GioHang
        FROM [FashionTMDT].[dbo].[GioHang] gh
        WHERE DaThanhToan = 1
        GROUP BY idKhachHang;
    ";

    var rawData = connection.Query<dynamic>(sql).ToList();
    var predictions = new List<CustomerPrediction>();

    foreach (var item in rawData)
    {
        // Deserialize JSON string in GioHang
        string gioHangJson = item.GioHang?.ToString();
        var gioHangList = JsonConvert.DeserializeObject<List<GioHang>>(gioHangJson);

        if (gioHangList != null)
        {
            predictions.Add(new CustomerPrediction
            {
                IdKhachHang = item.idKhachHang,
                gioHang = gioHangList
            });
        }
    }

    return predictions;
}
public List<dynamic> GetByIdKH(string? id)
{
    string sql;
    object param;
    
    // Guest: IdKhachHang IS NULL, identified by MaGioHang cookie
    if (string.IsNullOrEmpty(id) || !long.TryParse(id, out long customerId))
    {
        // For guest, we need to use session-based cart (MaGioHang)
        // Since we don't have MaGioHang here, return empty for now
        // This will be handled differently in the controller
        return new List<dynamic>();
    }
    
    // Real customer: IdKhachHang = customerId
    sql = @"
    SELECT 
        g.Id AS GioHangId, 
        g.IdKhachHang, 
        g.IdHangHoa, 
        g.Size, 
        g.Color, 
        g.SoLuong, 
        g.DaThanhToan, 
        g.MaGioHang, 
        g.NgayThanhToan, 
        h.TenHangHoa, 
        h.GiaBan, 
        h.UrlhinhAnhChinh
    FROM GioHang g
    JOIN HangHoa h ON g.IdHangHoa = h.Id
    WHERE g.IdKhachHang = @Id AND g.DaThanhToan = 0 AND (g.MaGioHang IS NULL OR g.MaGioHang NOT LIKE 'GUEST_%')";
    
    param = new { Id = customerId };

    var result = connection.Query<dynamic>(sql, param).ToList();

    // If the result is a JSON string, deserialize it into a List<dynamic>
    var listResult = result.Select(r => {
        if (r.GioHang != null) 
        {
            // Assuming GioHang is a JSON string, deserialize it
            r.GioHang = JsonConvert.DeserializeObject<List<dynamic>>(r.GioHang.ToString());
        }
        return r;
    }).ToList();

    return listResult;
}
        public List<GioHang> LumBaoCao(string NgayNao, string ToiNgayNao)
        {
            var TuNgay = DateTime.Parse(NgayNao);
            var ToiNgay = DateTime.Parse(ToiNgayNao);

            string sqlq = @"
        SELECT * 
        FROM GioHang 
        WHERE NgayThanhToan > @NgayNao AND NgayThanhToan < @ToiNgayNao
    ";

            // Sử dụng ánh xạ trực tiếp từ SQL sang List<GioHang>
            List<GioHang> LstData = connection.Query<GioHang>(sqlq, new { NgayNao = TuNgay, ToiNgayNao = ToiNgay }).ToList();
            return LstData;
        }




        public void Add(GioHang cart)
        {
            connection.Execute(
                @"INSERT INTO GioHang (idKhachHang, idHangHoa, Size, color, SoLuong, DaThanhToan, NgayThanhToan, MaGioHang) 
                  VALUES (@idKhachHang, @idHangHoa, @Size, @color, @SoLuong, @DaThanhToan, @NgayThanhToan, @MaGioHang)",
                cart);
        }

        public void Update(GioHang cart)
        {
            connection.Execute(
                @"UPDATE GioHang 
                  SET idKhachHang = @idKhachHang, idHangHoa = @idHangHoa, Size = @Size, color = @color, 
                      SoLuong = @SoLuong, DaThanhToan = @DaThanhToan, NgayThanhToan = @NgayThanhToan, MaGioHang = @MaGioHang
                  WHERE MaGioHang = @MaGioHang",
                cart);
        }

        public void Delete(long id)
        {
            connection.Execute("DELETE FROM GioHang WHERE id = @Id", new { Id = id });
        }

        /// <summary>
        /// Lấy danh sách giỏ hàng theo mã giỏ hàng (MaGioHang)
        /// </summary>
        public List<GioHang> GetByMaGioHang(string maGioHang)
        {
            string sql = @"
                SELECT * 
                FROM GioHang 
                WHERE MaGioHang = @MaGioHang";
            
            return connection.Query<GioHang>(sql, new { MaGioHang = maGioHang }).ToList();
        }

        /// <summary>
        /// Lấy giỏ hàng của guest theo MaGioHang (với thông tin sản phẩm)
        /// </summary>
        public List<dynamic> GetGuestCartByMaGioHang(string maGioHang)
        {
            string sql = @"
            SELECT 
                g.Id AS GioHangId, 
                g.IdKhachHang, 
                g.IdHangHoa, 
                g.Size, 
                g.Color, 
                g.SoLuong, 
                g.DaThanhToan, 
                g.MaGioHang, 
                g.NgayThanhToan, 
                h.TenHangHoa, 
                h.GiaBan, 
                h.UrlhinhAnhChinh
            FROM GioHang g
            JOIN HangHoa h ON g.IdHangHoa = h.Id
            WHERE g.MaGioHang = @MaGioHang AND g.DaThanhToan = 0";
            
            return connection.Query<dynamic>(sql, new { MaGioHang = maGioHang }).ToList();
        }
    }
}
