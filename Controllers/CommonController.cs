using Cotur.DataMining.Association;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WebApp.Controllers
{


    public class CommonController : BaseController
    {

    // Kết quả cuối cùng
    public class CombinationResult
{
    public List<long> Numbers { get; set; } = new List<long>(); // Danh sách tổ hợp
    public long DefaultValue { get; set; } = 0;                // Giá trị mặc định
}


    // Hàm đệ quy để sinh tất cả các tổ hợp
    public List<CombinationResult> GenerateCombinationResults(List<long> inputList)
{
    // Kết quả chứa tất cả các tổ hợp
    List<CombinationResult> results = new List<CombinationResult>();

    // Hàm đệ quy để sinh tổ hợp
    void GenerateRecursive(List<long> current, int start)
    {
        if (current.Count > 0) // Nếu tổ hợp không rỗng
        {
            results.Add(new CombinationResult
            {
                Numbers = new List<long>(current), // Tạo bản sao của tổ hợp
                DefaultValue = 0                  // Mặc định giá trị là 0
            });
        }

        for (int i = start; i < inputList.Count; i++)
        {
            current.Add(inputList[i]); // Thêm phần tử vào tổ hợp hiện tại
            GenerateRecursive(current, i + 1); // Gọi đệ quy cho phần tử tiếp theo
            current.RemoveAt(current.Count - 1); // Loại bỏ phần tử đã thêm để quay lại bước trước
        }
    }

    // Bắt đầu đệ quy với danh sách rỗng
    GenerateRecursive(new List<long>(), 0);

    return results;
}


        [HttpGet("/api/CSDL")]
public dynamic UpdateAllPredict2(long IDkh)
{
    // Lấy dữ liệu đầu vào
    var HH = Provider.GioHang.geGioHangByKHToPredict(IDkh);

    // Nhóm các hàng hóa theo mã giỏ hàng
    var LDT = HH.GroupBy(x => x.MaGioHang)
                .ToDictionary(g => g.Key, g => g.Select(h => h.idHangHoa).Distinct().ToList());

    // Lấy danh sách tất cả các hàng hóa
    var LHH = HH.Select(x => x.idHangHoa).Distinct().ToList();

    // Sinh tất cả các tổ hợp từ danh sách hàng hóa
    var AprioriRS = GenerateCombinationResults(LHH);
    long minsup = 2;

    // Duyệt qua từng giỏ hàng
    foreach (var gioHang in LDT)
    {
        var hangHoaGioHang = gioHang.Value; // Danh sách hàng hóa trong giỏ hàng

        // Duyệt qua tất cả các tổ hợp trong AprioriRS
        foreach (var combination in AprioriRS)
        {
            // Kiểm tra nếu tất cả phần tử của tổ hợp có trong giỏ hàng
            if (combination.Numbers.All(hangHoaGioHang.Contains))
            {
                // Tăng giá trị DefaultValue
                combination.DefaultValue++;
            }
        }
    }

    // Lọc danh sách loại bỏ tổ hợp có DefaultValue < minsup
    AprioriRS = AprioriRS.Where(combination => combination.DefaultValue >= minsup).ToList();

    return AprioriRS;
}


//         [HttpGet("/api/testPr")]
//         public IActionResult UpdateAllPredict()
//         {
//             // Dữ liệu đầu vào (lấy từ Provider)
//             var HH = Provider.GioHang.GetToPredict();

//             // Chuẩn bị dữ liệu giao dịch (transactions), lấy các sản phẩm (idHangHoa) từ mỗi giỏ hàng
//             var transactions = HH.SelectMany(hh => hh.gioHang
//                 .Where(g => g.SoLuong > 0)  // Lọc sản phẩm có số lượng lớn hơn 0
//                 .Select(g => g.IdHangHoa)   // Lấy idHangHoa
//                 ).ToList();

//             // Nhóm theo mã giỏ hàng (MaGioHang)
//             var groupedTransactions = HH.Select(hh => hh.gioHang
//                 .Where(g => g.SoLuong > 0)  // Lọc sản phẩm có số lượng lớn hơn 0
//                 .Select(g => g.IdHangHoa)   // Lấy idHangHoa
//                 .Distinct()
//                 .ToList()).ToList();

//             // Gọi Apriori để tìm frequent itemsets
//             long minsup = 1; // Giảm minsup xuống 1 để nhận được nhiều itemsets hơn
//             var frequentItemsets = Apriori(groupedTransactions, minsup);

//             // Dự đoán cho từng khách hàng
//             var predictions = new List<dynamic>();
//             foreach (var hh in HH)
//             {
//                 var customerTransactions = hh.gioHang
//                     .Where(g => g.SoLuong > 0)
//                     .Select(g => g.IdHangHoa)
//                     .Distinct()
//                     .ToList();
//                 var recommendedItems = Predict(frequentItemsets, customerTransactions);
//                 predictions.Add(new
//                 {
//                     hh.IdKhachHang,
//                     RecommendedItems = recommendedItems
//                 });
//             }

//             return Ok(predictions);
//         }

//         // Thuật toán Apriori
//         private List<HashSet<long>> Apriori(List<List<long>> transactions, long minsup)
// {
//     var frequentItemsets = new List<HashSet<long>>();
//     var currentItemsets = transactions.SelectMany(t => t).Distinct().Select(i => new HashSet<long> { i }).ToList();
//     var previousItemsetsCount = 0;

//     while (currentItemsets.Any() && currentItemsets.Count != previousItemsetsCount)
//     {
//         previousItemsetsCount = currentItemsets.Count;

//         // Tính support
//         var itemsetSupport = currentItemsets.ToDictionary(
//             itemset => itemset,
//             itemset => transactions.Count(t => itemset.IsSubsetOf(t))
//         );

//         // Lọc các itemsets có support >= minsup
//         var filteredItemsets = itemsetSupport.Where(kvp => kvp.Value >= minsup).Select(kvp => kvp.Key).ToList();
//         frequentItemsets.AddRange(filteredItemsets);

//         // Sinh các itemsets mới
//         currentItemsets = GenerateNextItemsets(filteredItemsets);
//     }

//     return frequentItemsets;
// }

//         // Sinh các tập hợp itemset mới từ tập hiện tại
//         private List<HashSet<long>> GenerateNextItemsets(List<HashSet<long>> currentItemsets)
// {
//     var nextItemsets = new List<HashSet<long>>();

//     for (int i = 0; i < currentItemsets.Count; i++)
//     {
//         for (int j = i + 1; j < currentItemsets.Count; j++)
//         {
//             var unionSet = new HashSet<long>(currentItemsets[i]);
//             unionSet.UnionWith(currentItemsets[j]);

//             if (unionSet.Count == currentItemsets[i].Count + 1)
//                 nextItemsets.Add(unionSet);
//         }
//     }

//     return nextItemsets.Distinct().ToList();
// }

//         // Dự đoán sản phẩm cho khách hàng dựa vào frequent itemsets
//         private List<long> Predict(List<HashSet<long>> frequentItemsets, List<long> customerTransactions)
//         {
//             var recommendations = new HashSet<long>();

//             foreach (var itemset in frequentItemsets)
//             {
//                 // Nếu itemset là tập con của các sản phẩm khách hàng đã mua, bỏ qua
//                 if (itemset.IsSubsetOf(customerTransactions)) continue;

//                 // Nếu khách hàng đã mua ít nhất một sản phẩm trong itemset, gợi ý toàn bộ itemset
//                 if (customerTransactions.Any(t => itemset.Contains(t)))
//                 {
//                     recommendations.UnionWith(itemset);
//                 }
//             }

//             // Loại bỏ các sản phẩm mà khách hàng đã mua
//             recommendations.ExceptWith(customerTransactions);

//             return recommendations.ToList();
//         }
//     }
}}
