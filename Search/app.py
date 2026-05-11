from flask import Flask, request, render_template
# from nn import extract_features_with_reduction 
from nn import extract_features
from repository import get_random_products, search_similar_images, search_by_keywords
from elasticsearch import Elasticsearch
import os

# Khởi tạo ứng dụng Flask
app = Flask(__name__)
os.environ["PYTHONIOENCODING"] = "utf-8"

# Kết nối Elasticsearch
es = Elasticsearch("http://localhost:9200")
index_name = "fashion_products"

@app.route("/")
def index():
    """Trang chủ với form upload ảnh và render sản phẩm ngẫu nhiên."""
    # Lấy 20 sản phẩm ngẫu nhiên từ Elasticsearch để render trên trang chủ
    random_products = get_random_products(size=20)
    
    # Render trang index.html và truyền vào các sản phẩm ngẫu nhiên
    return random_products

@app.route("/search", methods=["POST"])
def search():
    """Tìm kiếm sản phẩm tương tự dựa trên ảnh tải lên."""
    # Lấy file ảnh từ người dùng
    file = request.files["file"]
    file_path = "uploaded_image.jpg"
    file.save(file_path)

    # Trích xuất vector đặc trưng từ ảnh
    # vector = extract_features_with_reduction(file_path)
    vector = extract_features(file_path)
    # Tìm kiếm sản phẩm tương tự
    results = search_similar_images(vector)

    return results
@app.route("/search_keywords")
def search_keywords():
    """Tìm kiếm sản phẩm bằng từ khóa."""
    keywords = request.args.get("keywords", "")
    if not keywords:
        return render_template("error.html", message="Please provide keywords to search.")

    # Gọi hàm tìm kiếm bằng từ khóa
    results = search_by_keywords(keywords)

    return results

@app.route("/search_by_id/<product_id>")
def search_by_id(product_id):
    """Tìm kiếm các ảnh tương tự dựa trên ID sản phẩm."""
    # Lấy thông tin sản phẩm từ Elasticsearch
    query = {
        "query": {
            "term": {
                "id": product_id
            }
        }
    }
    response = es.search(index=index_name, body=query)
    
    # Kiểm tra sản phẩm tồn tại
    if not response["hits"]["hits"]:
        return render_template("error.html", message="Product not found.")
    
    # Lấy vector đặc trưng của sản phẩm
    product = response["hits"]["hits"][0]["_source"]
    vector = product.get("imageFeature")
    if not vector:
        return render_template("error.html", message="Image feature not found for this product.")
    
    # Tìm kiếm các sản phẩm tương tự, loại trừ sản phẩm hiện tại
    results = search_similar_images(vector)
    product_id_int = int(product_id)  # Chuyển đổi product_id thành int
    results = [res for res in results if res["id"] != product_id_int]


    return results

if __name__ == "__main__":
    app.run(debug=True)
