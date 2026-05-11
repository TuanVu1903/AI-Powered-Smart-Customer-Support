from elasticsearch import Elasticsearch

# Kết nối với Elasticsearch
es = Elasticsearch("http://localhost:9200", request_timeout=30)

# Tên chỉ mục cũ và mới
old_index_name = "fashion_products"
new_index_name = "fashion_products_with_synonyms"

# Kiểm tra xem chỉ mục đã tồn tại chưa, nếu có thì xóa nó
if es.indices.exists(index=new_index_name):
    print(f"Index {new_index_name} already exists. Deleting it...")
    es.indices.delete(index=new_index_name)

# Định nghĩa danh sách từ đồng nghĩa trực tiếp trong mã
synonyms = [
    "woman, female, lady, girl",
    "man, male, gentleman, guy",
    "shoes, sneakers, footwear, trainers, boots",
    "jeans, denim, trousers, pants",
    "shirt, blouse, top, tee",
    "jacket, coat, outerwear",
    "dress, gown, frock",
    "bag, handbag, purse, satchel, tote",
    "backpack, rucksack, knapsack, school bag",
    "wallet, purse, clutch",
    "scarf, shawl, wrap",
    "hat, cap, beanie, fedora",
    "sunglasses, shades",
    "watch, wristwatch, timepiece",
    "perfume, fragrance, cologne, eau de toilette",
    "makeup, cosmetics, beauty products, beauty",
    "nail polish, nail varnish",
    "socks, stockings, hosiery",
    "gloves, mittens",
    "belt, waist belt, buckle belt",
    "boots, ankle boots, high boots",
    "sandals, flip flops, slippers",
    "suit, blazer, business suit, formal wear",
    "swimsuit, bikini, swimwear",
    "t-shirt, tee shirt, top",
    "shorts, bermuda shorts, casual shorts",
    "leggings, tights, yoga pants",
    "sweater, jumper, pullover, hoodie",
    "coat, overcoat, parka, trench coat",
    "luggage, suitcase, baggage, travel bag",
    "umbrella, rain umbrella",
    "water bottle, bottle, flask, thermos, hydration bottle",
    "mug, cup, tumbler, drinking cup",
    "lotion, moisturizer, cream, body cream, hand cream",
    "shampoo, hair cleanser",
    "conditioner, hair conditioner",
    "toothbrush, dental brush, toothbrush",
    "toothpaste, dental paste",
    "razor, shaving razor",
    "deodorant, antiperspirant, body spray"
]

# Cấu hình cho chỉ mục mới với từ đồng nghĩa
body = {
    "settings": {
        "analysis": {
            "tokenizer": {
                "synonym_tokenizer": {
                    "type": "edge_ngram",
                    "min_gram": 2,
                    "max_gram": 25
                }
            },
            "filter": {
                "synonym_filter": {
                    "type": "synonym",
                    "synonyms": synonyms  # Dùng danh sách từ đồng nghĩa trực tiếp
                }
            },
            "analyzer": {
                "synonym_analyzer": {
                    "type": "custom",
                    "tokenizer": "synonym_tokenizer",
                    "filter": ["synonym_filter"]
                }
            }
        }
    },
    "mappings": {
        "properties": {
            "productDisplayName": {
                "type": "text",
                "analyzer": "synonym_analyzer"
            },
            "keywords": {
                "type": "text",
                "analyzer": "synonym_analyzer"
            },
            "articleType": {
                "type": "text"
            },
            "baseColour": {
                "type": "text"
            },
            "usage": {
                "type": "text"
            },
            "season": {
                "type": "text"
            }
        }
    }
}

# Tạo chỉ mục mới với cấu hình từ đồng nghĩa
response = es.indices.create(index=new_index_name, body=body, ignore=400)  # ignore=400 để bỏ qua lỗi nếu chỉ mục đã tồn tại
print("Create Index Response:", response)

# Sao chép dữ liệu từ chỉ mục cũ sang chỉ mục mới
response = es.reindex(
    body={
        "source": {"index": old_index_name},  # Chỉ mục cũ
        "dest": {"index": new_index_name}    # Chỉ mục mới
    }
)
print("Reindex Response:", response)

# Kiểm tra tìm kiếm trên chỉ mục mới với từ đồng nghĩa
query = {
    "query": {
        "match": {
            "productDisplayName": "bag"  # Từ khóa tìm kiếm có chứa từ đồng nghĩa
        }
    }
}

response = es.search(index=new_index_name, body=query)
print("Search Results:", response)
