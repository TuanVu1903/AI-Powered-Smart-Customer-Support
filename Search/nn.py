import numpy as np
import tensorflow as tf
from tensorflow.keras.applications.resnet50 import ResNet50, preprocess_input
from tensorflow.keras.preprocessing import image
from tensorflow.keras.layers import GlobalMaxPooling2D
from numpy.linalg import norm

# Tải mô hình ResNet50
model = ResNet50(weights="imagenet", include_top=False, input_shape=(224, 224, 3))
model.trainable = False

# Thêm GlobalMaxPooling2D
model = tf.keras.Sequential([model, GlobalMaxPooling2D()])

def extract_features(image_path):
    """Trích xuất đặc trưng từ ảnh."""
    img = image.load_img(image_path, target_size=(224, 224))
    img_array = image.img_to_array(img)
    img_expanded = np.expand_dims(img_array, axis=0)
    img_preprocessed = preprocess_input(img_expanded)
    features = model.predict(img_preprocessed).flatten()
    return features / norm(features)
# import numpy as np
# import tensorflow as tf
# from tensorflow.keras.applications.resnet50 import ResNet50, preprocess_input
# from tensorflow.keras.preprocessing import image
# from tensorflow.keras.layers import GlobalMaxPooling2D, Dense
# from numpy.linalg import norm
# import matplotlib.pyplot as plt
# import random
# import os
# from elasticsearch import Elasticsearch
# # Tải mô hình ResNet50 và thêm GlobalMaxPooling2D + Dense để giảm xuống 6 chiều
# base_model = ResNet50(weights="imagenet", include_top=False, input_shape=(224, 224, 3))
# base_model.trainable = False
# model = tf.keras.Sequential([
#     base_model,
#     GlobalMaxPooling2D(),
#     Dense(6, activation='linear')  # Giảm xuống 6 chiều
# ])

# def extract_features_with_reduction(image_path):
#     """Trích xuất đặc trưng từ ảnh và giảm xuống 6 chiều."""
#     img = image.load_img(image_path, target_size=(224, 224))
#     img_array = image.img_to_array(img)
#     img_expanded = np.expand_dims(img_array, axis=0)
#     img_preprocessed = preprocess_input(img_expanded)
    
#     # Lấy đặc trưng và giảm xuống 6 chiều
#     features = model.predict(img_preprocessed).flatten()
    
#     return features / norm(features)  # Chuẩn hóa vector
# es = Elasticsearch("http://localhost:9200")
# index_name = "cnn_fashion"

# def search_similar_images(vector, top_k=20, exclude_id=None):
#     """Tìm kiếm ảnh tương tự với vector đã giảm chiều."""
#     if len(vector) != 6:
#         raise ValueError("Vector phải có đúng 6 chiều để khớp với dữ liệu trong Elasticsearch.")
    
#     query = {
#         "knn": {
#             "field": "imageFeature",
#             "query_vector": vector,
#             "k": top_k,
#             "num_candidates": 100,
#         }
#     }
#     response = es.search(index=index_name, body={"query": query})
#     results = [hit["_source"] for hit in response["hits"]["hits"]]
    
#     # Loại bỏ sản phẩm nếu exclude_id được cung cấp
#     if exclude_id:
#         results = [res for res in results if res["id"] != exclude_id]
        
#     return results
