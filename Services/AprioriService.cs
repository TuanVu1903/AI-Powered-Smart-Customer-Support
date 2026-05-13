using WebApp.Models.Repositories;
using WebApp.Models.Base;

namespace WebApp.Services
{
    public class ItemSet
    {
        public List<long> Items { get; set; } = new List<long>();
        public int Support { get; set; }
        
        public override string ToString()
        {
            return $"[{string.Join(", ", Items)}] (Support: {Support})";
        }
    }

    public interface IAprioriService
    {
        List<long> GetRelatedProducts(long productId, int maxRecommendations = 4);
        List<ItemSet> RunApriori(List<ResponseToPrediction> allData);
    }

    public class AprioriService : IAprioriService
    {
        private readonly int _minSupport;
        private readonly int _minTransactions;
        private readonly ILogger<AprioriService> _logger;
        private readonly IConfiguration _configuration;
        
        public AprioriService(ILogger<AprioriService> logger, IConfiguration configuration, int minSupport = 2, int minTransactions = 3)
        {
            _minSupport = minSupport;
            _minTransactions = minTransactions;
            _logger = logger;
            _configuration = configuration;
        }
        
        // Phương thức tạo dữ liệu mẫu để test
        public List<ResponseToPrediction> CreateSampleData()
        {
            return new List<ResponseToPrediction>
            {
                // Giao dịch 1: Sản phẩm 1, 2, 3
                new ResponseToPrediction { MaGioHang = "GH001", idHangHoa = 1 },
                new ResponseToPrediction { MaGioHang = "GH001", idHangHoa = 2 },
                new ResponseToPrediction { MaGioHang = "GH001", idHangHoa = 3 },
                
                // Giao dịch 2: Sản phẩm 1, 2
                new ResponseToPrediction { MaGioHang = "GH002", idHangHoa = 1 },
                new ResponseToPrediction { MaGioHang = "GH002", idHangHoa = 2 },
                
                // Giao dịch 3: Sản phẩm 1, 3, 4
                new ResponseToPrediction { MaGioHang = "GH003", idHangHoa = 1 },
                new ResponseToPrediction { MaGioHang = "GH003", idHangHoa = 3 },
                new ResponseToPrediction { MaGioHang = "GH003", idHangHoa = 4 },
                
                // Giao dịch 4: Sản phẩm 2, 4
                new ResponseToPrediction { MaGioHang = "GH004", idHangHoa = 2 },
                new ResponseToPrediction { MaGioHang = "GH004", idHangHoa = 4 },
                
                // Giao dịch 5: Sản phẩm 1, 2, 4
                new ResponseToPrediction { MaGioHang = "GH005", idHangHoa = 1 },
                new ResponseToPrediction { MaGioHang = "GH005", idHangHoa = 2 },
                new ResponseToPrediction { MaGioHang = "GH005", idHangHoa = 4 },
            };
        }
        
        public List<long> GetRelatedProducts(long productId, int maxRecommendations = 4)
        {
            try
            {
                // Lấy tất cả giao dịch từ database
                var provider = new SiteProvider(_configuration);
                var allTransactions = provider.GioHang.GetAllTransactionsForApriori();
                
                _logger.LogInformation($"Tổng số giao dịch từ database: {allTransactions.Count()}");
                
                // Nếu không có đủ dữ liệu thật, sử dụng dữ liệu mẫu để test
                if (allTransactions.Count() < _minTransactions)
                {
                    _logger.LogWarning($"Không đủ dữ liệu thật: {allTransactions.Count()} < {_minTransactions} giao dịch");
                    _logger.LogInformation("Sử dụng dữ liệu mẫu để test thuật toán...");
                    allTransactions = CreateSampleData();
                }
                
                // Chạy thuật toán Apriori
                var frequentItemSets = RunApriori(allTransactions);
                
                // Log chi tiết về frequent itemsets
                _logger.LogInformation($"Chi tiết frequent itemsets:");
                foreach (var itemSet in frequentItemSets)
                {
                    _logger.LogInformation($"  {itemSet}");
                }
                
                // Tìm sản phẩm liên quan
                var relatedProducts = FindRelatedProducts(productId, frequentItemSets, maxRecommendations);
                
                _logger.LogInformation($"Tìm thấy {relatedProducts.Count} sản phẩm liên quan cho sản phẩm {productId}");
                if (relatedProducts.Any())
                {
                    _logger.LogInformation($"Sản phẩm liên quan: [{string.Join(", ", relatedProducts)}]");
                }
                
                return relatedProducts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi tìm sản phẩm liên quan cho sản phẩm {productId}");
                return new List<long>();
            }
        }
        
        public List<ItemSet> RunApriori(List<ResponseToPrediction> allData)
        {
            // Nhóm dữ liệu theo giao dịch
            var transactions = GroupByTransaction(allData);
            
            if (transactions.Count < _minTransactions)
            {
                _logger.LogWarning($"Không đủ giao dịch: {transactions.Count} < {_minTransactions}");
                return new List<ItemSet>();
            }
            
            var frequentItemSets = new List<ItemSet>();
            
            // Level 1: Frequent 1-itemsets
            var candidates1 = GetFrequent1ItemSets(transactions);
            if (!candidates1.Any())
            {
                _logger.LogWarning("Không tìm thấy frequent 1-itemsets");
                return new List<ItemSet>();
            }
            
            frequentItemSets.AddRange(candidates1);
            var currentLevel = candidates1;
            int level = 2;
            
            // Level k: Generate k-itemsets từ (k-1)-itemsets
            while (currentLevel.Any() && level <= 3) // Giới hạn level để tránh quá phức tạp
            {
                var candidatesK = GenerateCandidates(currentLevel, level);
                if (!candidatesK.Any()) break;
                
                var frequentK = GetFrequentItemSets(candidatesK, transactions);
                
                if (frequentK.Any())
                {
                    frequentItemSets.AddRange(frequentK);
                    currentLevel = frequentK;
                }
                else
                {
                    break;
                }
                
                level++;
            }
            
            _logger.LogInformation($"Tìm thấy {frequentItemSets.Count} frequent itemsets");
            return frequentItemSets;
        }
        
        private Dictionary<string, List<long>> GroupByTransaction(List<ResponseToPrediction> data)
        {
            var transactions = data.GroupBy(x => x.MaGioHang)
                      .ToDictionary(g => g.Key, 
                                   g => g.Select(x => x.idHangHoa).Distinct().ToList());
            
            _logger.LogInformation($"Số giao dịch sau khi nhóm: {transactions.Count}");
            _logger.LogInformation($"Chi tiết giao dịch:");
            foreach (var transaction in transactions.Take(5)) // Log 5 giao dịch đầu tiên
            {
                _logger.LogInformation($"  Giao dịch {transaction.Key}: [{string.Join(", ", transaction.Value)}]");
            }
            
            return transactions;
        }
        
        private List<ItemSet> GetFrequent1ItemSets(Dictionary<string, List<long>> transactions)
        {
            var itemCounts = new Dictionary<long, int>();
            
            foreach (var transaction in transactions.Values)
            {
                foreach (var item in transaction)
                {
                    itemCounts[item] = itemCounts.GetValueOrDefault(item, 0) + 1;
                }
            }
            
            return itemCounts
                .Where(kv => kv.Value >= _minSupport)
                .Select(kv => new ItemSet 
                { 
                    Items = new List<long> { kv.Key }, 
                    Support = kv.Value 
                })
                .OrderByDescending(x => x.Support)
                .ToList();
        }
        
        private List<ItemSet> GenerateCandidates(List<ItemSet> frequentPrevLevel, int level)
        {
            var candidates = new List<ItemSet>();
            
            for (int i = 0; i < frequentPrevLevel.Count; i++)
            {
                for (int j = i + 1; j < frequentPrevLevel.Count; j++)
                {
                    var itemSet1 = frequentPrevLevel[i].Items.OrderBy(x => x).ToList();
                    var itemSet2 = frequentPrevLevel[j].Items.OrderBy(x => x).ToList();
                    
                    // Kiểm tra có thể join không (khác nhau chỉ 1 item cuối)
                    bool canJoin = true;
                    for (int k = 0; k < level - 2; k++)
                    {
                        if (itemSet1[k] != itemSet2[k])
                        {
                            canJoin = false;
                            break;
                        }
                    }
                    
                    if (canJoin && itemSet1[level - 2] < itemSet2[level - 2])
                    {
                        var newCandidate = new List<long>(itemSet1);
                        newCandidate.Add(itemSet2[level - 2]);
                        
                        candidates.Add(new ItemSet { Items = newCandidate, Support = 0 });
                    }
                }
            }
            
            return candidates;
        }
        
        private List<ItemSet> GetFrequentItemSets(List<ItemSet> candidates, 
                                                Dictionary<string, List<long>> transactions)
        {
            foreach (var candidate in candidates)
            {
                candidate.Support = transactions.Values
                    .Count(transaction => candidate.Items.All(item => transaction.Contains(item)));
            }
            
            return candidates
                .Where(c => c.Support >= _minSupport)
                .OrderByDescending(x => x.Support)
                .ToList();
        }
        
        private List<long> FindRelatedProducts(long productId, List<ItemSet> frequentItemSets, int maxRecommendations)
        {
            var relatedProducts = new Dictionary<long, int>(); // ProductId -> TotalSupport
            
            _logger.LogInformation($"Tìm sản phẩm liên quan cho productId: {productId}");
            
            // Tìm tất cả itemsets chứa productId
            var relevantItemSets = frequentItemSets
                .Where(itemSet => itemSet.Items.Contains(productId) && itemSet.Items.Count > 1)
                .OrderByDescending(x => x.Support)
                .ToList();
            
            _logger.LogInformation($"Số itemsets chứa sản phẩm {productId}: {relevantItemSets.Count}");
            foreach (var itemSet in relevantItemSets)
            {
                _logger.LogInformation($"  ItemSet chứa {productId}: {itemSet}");
            }
            
            // Tính điểm cho các sản phẩm liên quan
            foreach (var itemSet in relevantItemSets)
            {
                foreach (var item in itemSet.Items)
                {
                    if (item != productId) // Không tính sản phẩm hiện tại
                    {
                        relatedProducts[item] = relatedProducts.GetValueOrDefault(item, 0) + itemSet.Support;
                    }
                }
            }
            
            _logger.LogInformation($"Điểm sản phẩm liên quan:");
            foreach (var kv in relatedProducts.OrderByDescending(x => x.Value))
            {
                _logger.LogInformation($"  Sản phẩm {kv.Key}: {kv.Value} điểm");
            }
            
            // Trả về top sản phẩm có điểm cao nhất
            return relatedProducts
                .OrderByDescending(kv => kv.Value)
                .Take(maxRecommendations)
                .Select(kv => kv.Key)
                .ToList();
        }
    }
}
