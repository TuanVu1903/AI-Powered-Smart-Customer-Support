using WebApp.Models.Repositories;

namespace WebApp.Models.Base
{
    public class SiteProvider : BaseProvider
    {
        public SiteProvider(IConfiguration configuration) : base(configuration) { }

        private NhomHangRepository? _nhomHang;
        public NhomHangRepository NhomHang => _nhomHang ??= new NhomHangRepository(Connection);

        private TaiKhoanQuanLyRepository? _taiKhoanQuanLy;
        public TaiKhoanQuanLyRepository TaiKhoanQuanLy => _taiKhoanQuanLy ??= new TaiKhoanQuanLyRepository(Connection);

        private HangHoaRepository? _hangHoa;
        public HangHoaRepository HangHoa => _hangHoa ??= new HangHoaRepository(Connection);

        private KhachHangRepository? _khachHang;
        public KhachHangRepository KhachHang => _khachHang ??= new KhachHangRepository(Connection);

        private TaiKhoanKhachHangRepository? _taiKhoanKhachHang;
        public TaiKhoanKhachHangRepository TaiKhoanKhachHang => _taiKhoanKhachHang ??= new TaiKhoanKhachHangRepository(Connection);

        private NhanVienRepository? _nhanVien;
        public NhanVienRepository NhanVien => _nhanVien ??= new NhanVienRepository(Connection);

        private VaiTroRepository? _vaiTro;
        public VaiTroRepository VaiTro => _vaiTro ??= new VaiTroRepository(Connection);

        private ChucNangRepository? _chucNang;
        public ChucNangRepository ChucNang => _chucNang ??= new ChucNangRepository(Connection);

        private PhanQuyenRepository? _phanQuyen;
        public PhanQuyenRepository PhanQuyen => _phanQuyen ??= new PhanQuyenRepository(Connection);

        private HinhAnhHangHoaRepository? _hinhAnhHangHoa;
        public HinhAnhHangHoaRepository HinhAnhHangHoa => _hinhAnhHangHoa ??= new HinhAnhHangHoaRepository(Connection);

        private DanhGiaSanPhamRepository? _danhGiaSanPham;
        public DanhGiaSanPhamRepository DanhGiaSanPham => _danhGiaSanPham ??= new DanhGiaSanPhamRepository(Connection);

        private GioHangRepository? _gioHang;
        public GioHangRepository GioHang => _gioHang ??= new GioHangRepository(Connection);
        
        VnPayRepository? VnPay;
        public VnPayRepository VNPAY => VnPay ??= new VnPayRepository(Connection);

        // Voice Command Extensions
        private VoiceCommandLogRepository? _voiceCommandLog;
        public VoiceCommandLogRepository VoiceCommandLog => _voiceCommandLog ??= new VoiceCommandLogRepository(Connection);

        private ProductColorRepository? _productColor;
        public ProductColorRepository ProductColor => _productColor ??= new ProductColorRepository(Connection);

        private ProductSizeRepository? _productSize;
        public ProductSizeRepository ProductSize => _productSize ??= new ProductSizeRepository(Connection);

        private BrandRepository? _brand;
        public BrandRepository Brand => _brand ??= new BrandRepository(Connection);

        // Wishlist Extensions
        private DanhSachYeuThichRepository? _danhSachYeuThich;
        public DanhSachYeuThichRepository DanhSachYeuThich => _danhSachYeuThich ??= new DanhSachYeuThichRepository(Connection);

        // Voucher Extensions
        private VoucherRepository? _voucher;
        public VoucherRepository Voucher => _voucher ??= new VoucherRepository(Connection);

        private VoucherUsageRepository? _voucherUsage;
        public VoucherUsageRepository VoucherUsage => _voucherUsage ??= new VoucherUsageRepository(Connection);
    }
}
