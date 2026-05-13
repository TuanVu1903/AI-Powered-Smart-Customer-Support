from fastapi import FastAPI, HTTPException, Depends, UploadFile, File, Form, Body, Query, Path
from fastapi.middleware.cors import CORSMiddleware
from fastapi.staticfiles import StaticFiles
from fastapi.responses import HTMLResponse, JSONResponse
from fastapi.templating import Jinja2Templates
import uvicorn
import os
import sys
import traceback
from dotenv import load_dotenv
from pathlib import Path as FilePath
import pymssql
import pymongo
import ssl
from models import RAGDocument, Product, ChatRequest, ChatResponse, AdminAuth, BodyMeasurements
from rag_system import RAGSystem
import json
import logging
from typing import Optional, List, Dict
import requests
from fastapi import UploadFile, File
import google.generativeai as genai
from google.genai import types
import mimetypes
import base64
import time
import uuid
import random
from fastapi.security import APIKeyHeader
from pydantic import BaseModel
from PIL import Image
import io
from voice_agent import VoiceAgent, VoiceAgentServer, VoiceCommand, AgentContext
import asyncio
import threading

# Configure logging
logging.basicConfig(level=logging.INFO, 
                   format='%(asctime)s - %(name)s - %(levelname)s - %(message)s')
logger = logging.getLogger(__name__)

# Load environment variables
env_path = FilePath("config.env")
load_dotenv(dotenv_path=env_path)

app = FastAPI(
    title="HangHoa RAG Chatbot API",
    description="API cho hệ thống chatbot RAG truy vấn hàng hóa từ FASHIONTMDT",
    version="1.0.0"
)

# Configure CORS
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Thay vì khởi tạo RAG system ở mức global, chúng ta sẽ tạo một dependency
def get_rag_system():
    # Lấy hoặc tạo instance RAG một cách lazy
    if not hasattr(get_rag_system, "instance") or get_rag_system.instance is None:
        try:
            logger.info("Lazy initialization of RAG system")
            get_rag_system.instance = RAGSystem(skip_init_check=True)
            logger.info("RAG system initialized successfully")
        except Exception as e:
            logger.error(f"Failed to initialize RAG system: {str(e)}")
            logger.error(traceback.format_exc())
            get_rag_system.instance = None
    
    return get_rag_system.instance

# Mount static files
app.mount("/static", StaticFiles(directory="static"), name="static")
templates = Jinja2Templates(directory="templates")

# Database connections
def get_sql_connection():
    try:
        conn = pymssql.connect(
            server=os.getenv("SQL_SERVER"),
            user=os.getenv("SQL_USERNAME"),
            password=os.getenv("SQL_PASSWORD"),
            database=os.getenv("SQL_DATABASE")
        )
        logger.info(f"SQL connection established to {os.getenv('SQL_SERVER')} - {os.getenv('SQL_DATABASE')}")
        try:
            yield conn
        finally:
            conn.close()
    except Exception as e:
        logger.error(f"SQL connection error: {str(e)}")
        raise HTTPException(status_code=500, detail=f"Database connection error: {str(e)}")

def get_mongo_connection():
    """Get MongoDB connection with improved SSL/TLS handling for mobile hotspots"""
    try:
        mongodb_uri = os.getenv("MONGODB_URI")
        mongodb_db_name = os.getenv("MONGODB_DATABASE")
        
        # Cấu hình kết nối với SSL/TLS options phù hợp cho mobile hotspot
        connection_options = {
            "serverSelectionTimeoutMS": 30000,
            "connectTimeoutMS": 30000,
            "socketTimeoutMS": 30000,
            "retryWrites": True,
            "w": "majority",
            "tls": True,
            "tlsAllowInvalidCertificates": False,
            "tlsAllowInvalidHostnames": False,
            "retryReads": True,
            "maxPoolSize": 10,
            "minPoolSize": 1,
        }
        
        # Thử kết nối với cấu hình mặc định trước
        try:
            client = pymongo.MongoClient(mongodb_uri, **connection_options)
            client.admin.command('ping')
            logger.info(f"MongoDB connection established to {mongodb_uri} - {mongodb_db_name}")
        except Exception as ssl_error:
            # Nếu lỗi SSL và có vẻ là do mobile hotspot, thử với cấu hình linh hoạt hơn
            if "SSL" in str(ssl_error) or "TLS" in str(ssl_error) or "handshake" in str(ssl_error).lower():
                logger.warning(f"SSL handshake failed, trying with relaxed SSL settings (mobile hotspot mode): {str(ssl_error)}")
                
                relaxed_options = {
                    "serverSelectionTimeoutMS": 60000,  # Tăng lên 60 giây
                    "connectTimeoutMS": 60000,
                    "socketTimeoutMS": 60000,
                    "retryWrites": True,
                    "w": "majority",
                    "tls": True,
                    "tlsAllowInvalidCertificates": True,  # Cho phép certificate không hợp lệ (chỉ cho mobile hotspot)
                    "tlsAllowInvalidHostnames": True,
                    "retryReads": True,
                    "maxPoolSize": 10,
                    "minPoolSize": 1,
                    "heartbeatFrequencyMS": 10000,  # Giảm heartbeat frequency
                }
                
                try:
                    logger.info("Attempting connection with relaxed SSL settings...")
                    client = pymongo.MongoClient(mongodb_uri, **relaxed_options)
                    client.admin.command('ping', maxTimeMS=30000)
                    logger.warning("MongoDB connection established with relaxed SSL settings (mobile hotspot mode)")
                except Exception as relaxed_error:
                    # Thử lần cuối với URI đơn giản hơn (bỏ một số params)
                    logger.warning(f"First relaxed attempt failed: {str(relaxed_error)}")
                    logger.info("Trying with minimal connection options as last resort...")
                    
                    minimal_options = {
                        "serverSelectionTimeoutMS": 60000,
                        "connectTimeoutMS": 60000,
                        "socketTimeoutMS": 60000,
                        "tls": True,
                        "tlsAllowInvalidCertificates": True,
                        "tlsAllowInvalidHostnames": True,
                    }
                    
                    try:
                        client = pymongo.MongoClient(mongodb_uri, **minimal_options)
                        client.admin.command('ping', maxTimeMS=30000)
                        logger.warning("MongoDB connection established with minimal SSL settings (mobile hotspot mode)")
                    except Exception as minimal_error:
                        logger.error(f"All connection attempts failed. Last error: {str(minimal_error)}")
                        logger.error("This might be a network issue with your mobile hotspot.")
                        raise HTTPException(
                            status_code=500, 
                            detail=f"MongoDB connection error: {str(minimal_error)}. This might be a network issue with your mobile hotspot. Try using a different network or VPN."
                        )
            else:
                raise
        
        db = client[mongodb_db_name]
        try:
            yield db
        finally:
            client.close()
    except Exception as e:
        logger.error(f"MongoDB connection error: {str(e)}")
        raise HTTPException(status_code=500, detail=f"MongoDB connection error: {str(e)}")

# Admin authentication middleware
async def verify_admin_token(auth_data: AdminAuth = Body(...)):
    # In a real application, use proper authentication
    if auth_data.username != "admin" or auth_data.password != "admin123":
        raise HTTPException(status_code=403, detail="Unauthorized")
    return True

# Chat endpoint
@app.post("/api/chat", response_model=ChatResponse, tags=["Chat"])
async def chat(request: ChatRequest, db=Depends(get_sql_connection)):
    """
    Gửi câu hỏi cho chatbot và nhận câu trả lời.
    
    - **query**: Câu hỏi của người dùng về hàng hóa
    """
    try:
        logger.info(f"Processing chat request: {request.query}")
        
        # Check if the query is empty
        if not request.query or request.query.strip() == "":
            return ChatResponse(answer="Xin vui lòng nhập câu hỏi.")
        
        # Try to get or initialize RAG system
        rag_system = get_rag_system()
        
        # Check if RAG system was initialized successfully
        if rag_system is None:
            logger.error("RAG system was not initialized properly")
            
            # Simple fallback responses if RAG System failed
            simple_responses = {
                "hello": "Xin chào! Tôi có thể giúp bạn tìm kiếm thông tin về sản phẩm. Bạn muốn biết về sản phẩm nào?",
                "hi": "Chào bạn! Tôi là trợ lý tìm kiếm sản phẩm. Bạn cần tôi giúp gì?",
                "help": "Tôi có thể giúp bạn tìm kiếm thông tin về các sản phẩm. Hãy hỏi tôi về tên sản phẩm, giá cả, hoặc mô tả sản phẩm.",
                "thanks": "Không có gì! Rất vui được giúp đỡ bạn.",
                "thank you": "Không có gì! Rất vui được giúp đỡ bạn.",
                "bye": "Tạm biệt! Hẹn gặp lại bạn sau.",
                "goodbye": "Tạm biệt! Hẹn gặp lại bạn sau."
            }
            
            # Kiểm tra simple response
            query_lower = request.query.lower().strip()
            for key, response in simple_responses.items():
                if key in query_lower:
                    return ChatResponse(answer=response)
            
            # Default response when RAG is not available
            return ChatResponse(answer="Xin lỗi, hệ thống đang được bảo trì. Vui lòng thử lại sau.")
        
        # Process query
        response = rag_system.process_query(request.query, db)
        logger.info(f"Chat response generated successfully")
        
        return ChatResponse(answer=response)
    except Exception as e:
        error_detail = f"Error processing query: {str(e)}"
        logger.error(error_detail)
        logger.error(traceback.format_exc())
        
        # Return a friendly error message to the user
        return ChatResponse(answer="Xin lỗi, tôi gặp sự cố khi xử lý câu hỏi của bạn. Vui lòng thử lại sau.")

# Admin login endpoint
@app.post("/api/admin/login", tags=["Admin"])
async def admin_login(auth_data: AdminAuth):
    """
    Đăng nhập vào hệ thống quản trị.
    
    - **username**: Tên đăng nhập
    - **password**: Mật khẩu
    """
    try:
        logger.info(f"Admin login attempt for user: {auth_data.username}")
        if auth_data.username == "admin" and auth_data.password == "admin123":
            logger.info(f"Admin login successful")
            return {"status": "success", "message": "Login successful"}
        else:
            logger.warning(f"Admin login failed: incorrect credentials")
            raise HTTPException(status_code=403, detail="Incorrect username or password")
    except Exception as e:
        if isinstance(e, HTTPException):
            raise e
        error_detail = f"Error during login: {str(e)}"
        logger.error(error_detail)
        logger.error(traceback.format_exc())
        raise HTTPException(status_code=500, detail=error_detail)

# Admin endpoints
@app.post("/api/admin/update-embedding", tags=["Admin"])
async def update_embedding(
    auth_data: AdminAuth,
    sql_db=Depends(get_sql_connection),
    mongo_db=Depends(get_mongo_connection)
):
    """
    Cập nhật embeddings cho hàng hóa từ SQL Server vào MongoDB.
    
    - **username**: Tên đăng nhập admin
    - **password**: Mật khẩu admin
    """
    # Xác thực admin
    if auth_data.username != "admin" or auth_data.password != "admin123":
        raise HTTPException(status_code=403, detail="Unauthorized")
    
    try:
        logger.info("Starting embedding update process")
        
        # Get RAG system
        rag_system = get_rag_system()
        if rag_system is None:
            raise HTTPException(status_code=500, detail="RAG system not initialized")
            
        products = rag_system.fetch_products_from_sql(sql_db)
        
        if not products:
            logger.warning("No products found in database")
            return JSONResponse(
                status_code=200,
                content={
                    "status": "warning", 
                    "message": "Không tìm thấy hàng hóa nào trong cơ sở dữ liệu"
                }
            )
            
        logger.info(f"Fetched {len(products)} products from SQL Server")
        
        rag_system.update_embeddings(products, mongo_db)
        logger.info("Embeddings updated successfully")
        
        return {
            "status": "success", 
            "message": f"Embeddings đã được cập nhật thành công cho {len(products)} hàng hóa",
            "product_count": len(products)
        }
    except Exception as e:
        error_detail = f"Error updating embeddings: {str(e)}"
        logger.error(error_detail)
        logger.error(traceback.format_exc())
        raise HTTPException(status_code=500, detail=error_detail)

# API endpoint to test database connection
@app.get("/api/system/test-connection", tags=["System"])
async def test_connection(
    sql_db=Depends(get_sql_connection),
    mongo_db=Depends(get_mongo_connection)
):
    """
    Kiểm tra kết nối đến SQL Server và MongoDB.
    """
    result = {
        "sql_server": {
            "status": "connected",
            "server": os.getenv("SQL_SERVER"),
            "database": os.getenv("SQL_DATABASE")
        },
        "mongodb": {
            "status": "connected",
            "uri": os.getenv("MONGODB_URI"),
            "database": os.getenv("MONGODB_DATABASE")
        }
    }
    
    # Test MongoDB collections
    try:
        collections = mongo_db.list_collection_names()
        result["mongodb"]["collections"] = collections
    except Exception as e:
        result["mongodb"]["status"] = "error"
        result["mongodb"]["error"] = str(e)
    
    return result

# API endpoint to manually reinitialize RAG system
@app.post("/api/system/reinitialize", tags=["System"])
async def reinitialize_rag(auth_data: AdminAuth):
    """
    Khởi tạo lại RAG system nếu gặp vấn đề.
    
    - **username**: Tên đăng nhập admin
    - **password**: Mật khẩu admin
    """
    # Xác thực admin
    if auth_data.username != "admin" or auth_data.password != "admin123":
        raise HTTPException(status_code=403, detail="Unauthorized")
    
    try:
        logger.info("Manual reinitialization of RAG system requested")
        
        # Force reinitialization
        if hasattr(get_rag_system, "instance"):
            del get_rag_system.instance
            
        # Get new instance
        rag_system = get_rag_system()
        
        if rag_system is None:
            return {"status": "error", "message": "Failed to reinitialize RAG system"}
            
        return {"status": "success", "message": "RAG system reinitialized successfully"}
    except Exception as e:
        error_detail = f"Error reinitializing RAG system: {str(e)}"
        logger.error(error_detail)
        logger.error(traceback.format_exc())
        raise HTTPException(status_code=500, detail=error_detail)

# Serve the main page
@app.get("/", response_class=HTMLResponse)
async def read_root():
    with open("static/index.html", encoding="utf-8") as f:
        return f.read()

# Serve the admin page
@app.get("/admin", response_class=HTMLResponse)
async def admin_panel():
    with open("static/admin.html", encoding="utf-8") as f:
        return f.read()

# API endpoint to check MongoDB Atlas vector index status
@app.get("/api/system/check-vector-index", tags=["System"])
async def check_vector_index(
    mongo_db=Depends(get_mongo_connection),
    rag_system=Depends(get_rag_system)
):
    """
    Kiểm tra trạng thái của vector index trong MongoDB Atlas.
    """
    try:
        if not rag_system:
            return {
                "status": "error",
                "message": "RAG system not initialized"
            }
            
        collection = mongo_db["product_embeddings"]
        
        # Check document count
        doc_count = collection.count_documents({})
        
        # Check indexes
        indexes = list(collection.list_indexes())
        index_names = [idx.get('name') for idx in indexes]
        
        # Check sample document structure
        sample_doc = None
        embedding_dims = None
        sample_fields = []
        
        if doc_count > 0:
            sample_doc = collection.find_one({})
            if sample_doc:
                sample_fields = list(sample_doc.keys())
                if 'embedding' in sample_doc and isinstance(sample_doc['embedding'], list):
                    embedding_dims = len(sample_doc['embedding'])
        
        # Get index suggestion if needed
        vector_index_exists = "vector_index" in index_names
        
        result = {
            "status": "success" if vector_index_exists else "warning",
            "vector_index_exists": vector_index_exists,
            "document_count": doc_count,
            "available_indexes": index_names,
            "sample_document_fields": sample_fields,
            "embedding_dimensions": embedding_dims,
            "message": "Vector index is properly configured" if vector_index_exists else "Vector index not found"
        }
        
        if not vector_index_exists:
            result["setup_instructions"] = """
            To create a vector index in MongoDB Atlas:
            
            1. Go to MongoDB Atlas UI
            2. Navigate to Search tab for your cluster
            3. Create a new search index with the following configuration:
            
            {
              "mappings": {
                "dynamic": true,
                "fields": {
                  "embedding": {
                    "dimensions": 384,
                    "similarity": "cosine",
                    "type": "vector"
                  }
                }
              }
            }
            
            4. Name the index 'vector_index' and select collection 'product_embeddings'
            """
        
        return result
    except Exception as e:
        error_detail = f"Error checking vector index: {str(e)}"
        logger.error(error_detail)
        logger.error(traceback.format_exc())
        return {
            "status": "error",
            "message": error_detail
        }

# API endpoint to test MongoDB Atlas vector search functionality
@app.get("/api/system/test-vector-search", tags=["System"])
async def test_vector_search(
    query: str = Query("test query", description="Test query to embed and search"),
    mongo_db=Depends(get_mongo_connection),
    rag_system=Depends(get_rag_system)
):
    """
    Test MongoDB Atlas vector search functionality directly.
    """
    try:
        if not rag_system:
            return {
                "status": "error",
                "message": "RAG system not initialized"
            }
            
        collection = mongo_db["product_embeddings"]
        
        # Get embedding for the query
        query_embedding = rag_system.embedding_model.embed_query(query)
        
        # Try different vector search methods
        results = {
            "status": "success",
            "query": query,
            "embedding_dimensions": len(query_embedding),
            "collection_count": collection.count_documents({}),
            "search_results": {}
        }
        
        # Test knnBeta search
        try:
            knn_pipeline = [
                {
                    "$search": {
                        "index": "vector_index",
                        "vectorSearch": {
                            "queryVector": query_embedding,
                            "path": "embedding",
                            "numCandidates": 100,
                            "limit": 3
                        }
                    }
                },
                {
                    "$project": {
                        "_id": 0,
                        "content": 1, 
                        "score": {"$meta": "searchScore"}
                    }
                }
            ]
            
            knn_results = list(collection.aggregate(knn_pipeline))
            results["search_results"]["knnBeta"] = {
                "success": True,
                "count": len(knn_results),
                "examples": [doc.get("content", "")[:100] + "..." for doc in knn_results[:2]] if knn_results else []
            }
        except Exception as e:
            results["search_results"]["knnBeta"] = {
                "success": False,
                "error": str(e)
            }
            
        # Test vectLucene search
        try:
            lucene_pipeline = [
                {
                    "$search": {
                        "index": "vector_index",
                        "vectorSearch": {
                            "queryVector": query_embedding,
                            "path": "embedding",
                            "numCandidates": 100,
                            "limit": 3
                        }
                    }
                },
                {
                    "$project": {
                        "_id": 0,
                        "content": 1,
                        "score": {"$meta": "searchScore"}
                    }
                }
            ]
            
            lucene_results = list(collection.aggregate(lucene_pipeline))
            results["search_results"]["vectLucene"] = {
                "success": True,
                "count": len(lucene_results),
                "examples": [doc.get("content", "")[:100] + "..." for doc in lucene_results[:2]] if lucene_results else []
            }
        except Exception as e:
            results["search_results"]["vectLucene"] = {
                "success": False,
                "error": str(e)
            }
            
        # Test text search
        try:
            text_pipeline = [
                {"$match": {"$text": {"$search": query}}},
                {"$limit": 3},
                {"$project": {"_id": 0, "content": 1, "score": {"$meta": "textScore"}}}
            ]
            
            text_results = list(collection.aggregate(text_pipeline))
            results["search_results"]["text"] = {
                "success": True,
                "count": len(text_results),
                "examples": [doc.get("content", "")[:100] + "..." for doc in text_results[:2]] if text_results else []
            }
        except Exception as e:
            results["search_results"]["text"] = {
                "success": False, 
                "error": str(e)
            }
            
        # Overall status
        vector_methods_working = results["search_results"].get("knnBeta", {}).get("success") or results["search_results"].get("vectLucene", {}).get("success")
        
        if not vector_methods_working:
            results["status"] = "warning"
            results["message"] = "Vector search methods failed. Create the proper vector index in MongoDB Atlas."
        
        return results
    except Exception as e:
        error_detail = f"Error testing vector search: {str(e)}"
        logger.error(error_detail)
        logger.error(traceback.format_exc())
        return {
            "status": "error",
            "message": error_detail
        }

@app.post("/api/try-on", tags=["Try-On"])
async def try_on_image(
    person_image: UploadFile = File(...), 
    product_image: UploadFile = File(None), 
    prompt: str = Form(""),
    clothing_type: Optional[str] = Form(None, description="Loại sản phẩm: top/shirt, bottom/pants, shoes, dress, hoặc để trống để tự động phát hiện"),
    # Body measurements - TẤT CẢ đều optional để tạo ảnh thử đồ chính xác hơn
    height: Optional[float] = Form(None, description="Chiều cao (cm)"),
    weight: Optional[float] = Form(None, description="Cân nặng (kg)"),
    gender: Optional[str] = Form(None, description="Giới tính: male/female/other"),
    chest: Optional[float] = Form(None, description="Vòng ngực (cm)"),
    waist: Optional[float] = Form(None, description="Vòng eo (cm)"),
    hips: Optional[float] = Form(None, description="Vòng mông (cm)"),
    shoulder_width: Optional[float] = Form(None, description="Rộng vai (cm)"),
    arm_length: Optional[float] = Form(None, description="Dài tay (cm)"),
    leg_length: Optional[float] = Form(None, description="Dài chân (cm)")
):
    try:
        # Tạo BodyMeasurements object từ các tham số
        body_measurements = BodyMeasurements(
            height=height,
            weight=weight,
            gender=gender,
            chest=chest,
            waist=waist,
            hips=hips,
            shoulder_width=shoulder_width,
            arm_length=arm_length,
            leg_length=leg_length
        )
        
        # Log thông tin request
        if prompt:
            logger.info(f"Processing try-on request with prompt: {prompt[:50]}...")
        else:
            logger.info("Processing try-on request without prompt")
        
        # Log body measurements nếu có
        body_desc = body_measurements.to_description()
        if body_desc != "Không có thông tin số đo":
            logger.info(f"Body measurements: {body_desc}")
        
        # QUAN TRỌNG: Đảm bảo thứ tự chính xác của ảnh
        # person_image: ảnh của người thật (nguồn)
        # product_image: ảnh của sản phẩm quần áo (đích)
        logger.info(f"PERSON IMAGE: {person_image.filename}, mime_type: {person_image.content_type}")
        if product_image:
            logger.info(f"PRODUCT IMAGE: {product_image.filename}, mime_type: {product_image.content_type}")
        
        # Kiểm tra file ảnh người
        if not person_image.content_type.startswith('image/'):
            logger.warning(f"Invalid person image type: {person_image.content_type}")
            return {"status": "error", "message": "Vui lòng tải lên file ảnh người hợp lệ (JPEG, PNG, etc.)"}
        
        # Kiểm tra kích thước ảnh đầu vào
        person_size = len(await person_image.read())
        await person_image.seek(0)  # Reset file pointer
        
        if person_size > 5 * 1024 * 1024:  # Nếu lớn hơn 5MB
            logger.warning(f"Person image too large: {person_size / (1024 * 1024):.2f} MB")
            # Nén ảnh
            person_pil = Image.open(io.BytesIO(await person_image.read()))
            await person_image.seek(0)  # Reset file pointer
            
            # Giảm kích thước nếu quá lớn
            if max(person_pil.width, person_pil.height) > 1500:
                ratio = 1500 / max(person_pil.width, person_pil.height)
                new_size = (int(person_pil.width * ratio), int(person_pil.height * ratio))
                person_pil = person_pil.resize(new_size, Image.LANCZOS)
            
            # Nén và chuyển đổi thành bytes
            buffer = io.BytesIO()
            person_pil.save(buffer, format="JPEG", quality=85)
            person_contents = buffer.getvalue()
            person_mime_type = "image/jpeg"
            logger.info(f"Compressed person image to {len(person_contents) / (1024 * 1024):.2f} MB")
        else:
            person_contents = await person_image.read()
            person_mime_type = person_image.content_type
        
        # Đọc file ảnh sản phẩm nếu có
        product_contents = None
        product_mime_type = None
        product_description = ""
        
        if product_image:
            if not product_image.content_type.startswith('image/'):
                logger.warning(f"Invalid product image type: {product_image.content_type}")
                return {"status": "error", "message": "Vui lòng tải lên file ảnh sản phẩm hợp lệ (JPEG, PNG, etc.)"}
            product_contents = await product_image.read()
            product_mime_type = product_image.content_type
            logger.info(f"Uploaded product image: {product_image.filename}, mime_type: {product_image.content_type}")
            
        # Kiểm tra API key
        api_key = os.environ.get("GEMINI_API_KEY")
        if not api_key:
            logger.error("GEMINI_API_KEY not found in environment variables")
            return {"status": "error", "message": "API key không được cấu hình. Vui lòng kiểm tra config.env"}
        
        # Sử dụng Google Genai API trực tiếp
        try:
            # Cấu hình client
            from google import genai
            from google.genai import types
            
            # Khởi tạo client
            client = genai.Client(api_key=api_key)
            
            # Đoạn code đơn giản nhất có thể
            try:
                # Tạo phần body measurements cho prompt (nếu có)
                body_info = body_measurements.to_description()
                body_section = ""
                if body_info != "Không có thông tin số đo":
                    body_section = f"""

PERSON'S BODY MEASUREMENTS (Use these to ensure ACCURATE FIT and PROPORTIONS):
{body_info}

IMPORTANT: Adjust the clothing fit, proportions, and sizing based on these measurements to create a REALISTIC and NATURAL-LOOKING result. The clothing should fit the person's body type appropriately - not too tight, not too loose."""
                
                # PHÁT HIỆN LOẠI SẢN PHẨM
                # Ưu tiên 1: Tham số clothing_type từ user
                # Ưu tiên 2: Phát hiện từ prompt
                # Ưu tiên 3: Phát hiện từ filename
                # Ưu tiên 4: Mặc định (clothing)
                
                detected_type = "clothing"  # Default
                replace_area = "clothing"
                keep_area = "other elements"
                
                # Nếu user chỉ định rõ loại sản phẩm
                if clothing_type:
                    detected_type = clothing_type.lower()
                    logger.info(f"[CLOTHING DETECTION] User specified type: {detected_type}")
                else:
                    # Tự động phát hiện từ prompt và filename
                    prompt_lower = prompt.lower() if prompt else ""
                    filename_lower = product_image.filename.lower() if product_image else ""
                    combined_text = prompt_lower + " " + filename_lower
                    
                    # Phát hiện loại sản phẩm
                    if any(word in combined_text for word in ["áo", "shirt", "top", "jacket", "coat", "hoodie", "sweater", "blouse", "t-shirt", "polo"]):
                        detected_type = "top/shirt"
                    elif any(word in combined_text for word in ["quần", "pants", "jeans", "trousers", "shorts", "skirt", "váy"]):
                        detected_type = "bottom/pants"
                    elif any(word in combined_text for word in ["giày", "shoes", "sneakers", "boots", "sandals"]):
                        detected_type = "shoes"
                    elif any(word in combined_text for word in ["đầm", "dress", "gown"]):
                        detected_type = "dress"
                    else:
                        detected_type = "clothing item"
                    
                    logger.info(f"[CLOTHING DETECTION] Auto-detected type: {detected_type}")
                
                # Xác định vùng thay thế và vùng giữ nguyên dựa trên loại sản phẩm
                if "top" in detected_type or "shirt" in detected_type or "áo" in detected_type:
                    replace_area = "upper body clothing (shirt/top)"
                    keep_area = "pants, shoes, and all other elements"
                    detected_type = "top/shirt"
                elif "bottom" in detected_type or "pants" in detected_type or "quần" in detected_type or "skirt" in detected_type or "váy" in detected_type:
                    replace_area = "lower body clothing (pants/skirt)"
                    keep_area = "shirt/top, shoes, and all other elements"
                    detected_type = "bottom/pants"
                elif "shoe" in detected_type or "giày" in detected_type:
                    replace_area = "footwear (shoes)"
                    keep_area = "clothing and all other elements"
                    detected_type = "shoes"
                elif "dress" in detected_type or "đầm" in detected_type:
                    replace_area = "entire outfit (dress)"
                    keep_area = "shoes and accessories"
                    detected_type = "dress"
                else:
                    replace_area = "clothing"
                    keep_area = "other elements"
                    detected_type = "clothing item"
                
                logger.info(f"[CLOTHING DETECTION] Final type: {detected_type}, will replace: {replace_area}, keep: {keep_area}")
                
                # Prompt động dựa trên loại sản phẩm
                edit_prompt = f"""CRITICAL INSTRUCTIONS: Transform the person in image 1 to wear EXACTLY the {detected_type} from image 2.

MOST IMPORTANT REQUIREMENTS:
1. PRESERVE the EXACT face, hair, facial expression, and head position from image 1 with ABSOLUTELY NO CHANGES - 100% IDENTICAL
2. COMPLETELY REPLACE the {replace_area} in image 1 with the EXACT {detected_type} from image 2 - matching ALL details including color, pattern, texture, style, and design
3. The {detected_type} from image 2 MUST be precisely transferred with its EXACT color and pattern intact - no alterations to the garment design
4. Maintain the person's original pose and body position from image 1
5. The {detected_type} must fit NATURALLY on the person with realistic wrinkles, shadows and lighting
6. Keep ALL image 1 elements EXCEPT for replacing the {replace_area} - specifically preserve: {keep_area}
7. Background must remain IDENTICAL to image 1
8. DO NOT add watermarks, borders, text or ANY artifacts
9. AVOID warping, distortion, blurring, color shifts, or unnatural elements
10. Generate a SINGLE, high-resolution, photorealistic image{body_section}

The final image MUST look completely natural as if the person from image 1 was originally photographed wearing the exact {detected_type} from image 2. The face MUST be 100% IDENTICAL to image 1 with NO alterations whatsoever.
{prompt if prompt else ""}"""
                
                # Nội dung đơn giản - ĐẢO NGƯỢC thứ tự ảnh
                content_parts = [
                    types.Part.from_text(text="Ảnh thứ hai (sản phẩm quần áo cần ghép vào người):"),
                    types.Part.from_bytes(mime_type=product_mime_type, data=product_contents),
                    types.Part.from_text(text="Ảnh thứ nhất (người cần mặc quần áo mới):"),
                    types.Part.from_bytes(mime_type=person_mime_type, data=person_contents),
                    types.Part.from_text(text=edit_prompt)
                ]
                
                # Gọi API với model mới gemini-2.5-flash-image
                generate_content_config = types.GenerateContentConfig(
                        response_modalities=["IMAGE", "TEXT"],
                    temperature=0.4,
                        safety_settings=[
                            {
                                "category": "HARM_CATEGORY_HARASSMENT",
                                "threshold": "BLOCK_ONLY_HIGH"
                            },
                            {
                                "category": "HARM_CATEGORY_HATE_SPEECH",
                                "threshold": "BLOCK_ONLY_HIGH"
                            },
                            {
                                "category": "HARM_CATEGORY_SEXUALLY_EXPLICIT",
                                "threshold": "BLOCK_ONLY_HIGH"
                            },
                            {
                                "category": "HARM_CATEGORY_DANGEROUS_CONTENT",
                                "threshold": "BLOCK_ONLY_HIGH"
                            }
                        ]
                    )
                
                # Sử dụng streaming để nhận kết quả
                # Thử nhiều model theo thứ tự ưu tiên (cập nhật Dec 2024)
                # NOTE: Yêu cầu PAID account với billing enabled để không bị quota limit
                models_to_try = [
                    "gemini-2.5-flash-image",  # Model chính cho image generation
                    "gemini-2.0-flash-exp",    # Backup nếu 2.5 không khả dụng
                    "gemini-exp-1206",         # Experimental fallback
                ]
                
                image_generated = False
                last_error = None
                successful_model = None
                
                for model_name in models_to_try:
                    try:
                        logger.info(f"[IMAGE GEN] Trying model: {model_name}")
                        
                        for chunk in client.models.generate_content_stream(
                            model=model_name,
                            contents=[types.Content(parts=content_parts)],
                            config=generate_content_config,
                        ):
                            if (
                                chunk.candidates is None
                                or chunk.candidates[0].content is None
                                or chunk.candidates[0].content.parts is None
                            ):
                                continue
                            
                            # Xử lý inline data (ảnh)
                            if chunk.candidates[0].content.parts[0].inline_data and chunk.candidates[0].content.parts[0].inline_data.data:
                                inline_data = chunk.candidates[0].content.parts[0].inline_data
                                image_data = inline_data.data
                                image_mime_type = inline_data.mime_type
                                logger.info(f"[IMAGE GEN] ✅ Success with {model_name}: {len(image_data)} bytes, mime: {image_mime_type}")
                                image_generated = True
                                successful_model = model_name
                        
                        if image_generated:
                            break
                    
                    except Exception as model_error:
                        last_error = str(model_error)
                        error_dict = str(model_error)
                        
                        logger.warning(f"[IMAGE GEN] ❌ Model {model_name} failed: {last_error[:200]}")
                        
                        # Xử lý các lỗi cụ thể
                        if "429" in error_dict or "RESOURCE_EXHAUSTED" in error_dict:
                            logger.info(f"[IMAGE GEN] Quota exceeded for {model_name}, trying next model...")
                            continue
                        elif "404" in error_dict or "NOT_FOUND" in error_dict:
                            logger.info(f"[IMAGE GEN] Model {model_name} not found/not supported, trying next model...")
                            continue
                        elif "403" in error_dict or "PERMISSION_DENIED" in error_dict:
                            logger.warning(f"[IMAGE GEN] Permission denied for {model_name}, trying next model...")
                            continue
                        else:
                            # Unknown error, try next model anyway
                            logger.warning(f"[IMAGE GEN] Unknown error, trying next model...")
                            continue
                
                if not image_generated:
                    error_msg = f"Tất cả các model đều thất bại. Lỗi cuối: {last_error[:300]}"
                    logger.error(f"[IMAGE GEN] {error_msg}")
                    raise Exception(error_msg)
                
                logger.info(f"[IMAGE GEN] ✅ Successfully generated image with model: {successful_model}")
                        
            except Exception as e:
                logger.error(f"Error: {str(e)}")
                return {"status": "error", "message": f"Lỗi: {str(e)}"}

            # Kiểm tra xem đã nhận được dữ liệu hình ảnh hay chưa
            if image_data:
                # Encode base64 để gửi về client
                image_base64 = base64.b64encode(image_data).decode("utf-8")
                logger.info(f"Generated image successfully: {len(image_base64)} bytes")
                
                return {
                    "status": "success", 
                    "image_base64": image_base64, 
                    "message": "Đã tạo ảnh thành công",
                    "description": product_description if product_contents else None
                }
            else:
                logger.warning("No image data received from API")
                return {
                    "status": "error", 
                    "message": "Không nhận được ảnh từ API sau khi thử tất cả các model. Vui lòng thử lại sau."
                }
                
        except Exception as api_error:
            logger.error(f"API error: {str(api_error)}")
            return {"status": "error", "message": f"Lỗi API: {str(api_error)}"}

    except Exception as e:
        logger.error(f"Error in try-on endpoint: {str(e)}")
        logger.error(traceback.format_exc())
        return {"status": "error", "message": f"Lỗi xử lý: {str(e)}"}

# Thêm endpoint này vào app.py
@app.post("/api/translate", tags=["Utils"])
async def translate_text(request: dict):
    """Dịch văn bản từ tiếng Việt sang tiếng Anh."""
    text = request.get("text", "")
    if not text:
        return {"status": "error", "message": "No text provided"}
    
    try:
        # Sử dụng Google Translate API hoặc Gemini để dịch
        translated = await translate_with_gemini(text)
        return {"status": "success", "translated": translated}
    except Exception as e:
        logger.error(f"Translation error: {str(e)}")
        return {"status": "error", "message": f"Translation error: {str(e)}"}

async def translate_with_gemini(text: str):
    """Sử dụng Gemini để dịch văn bản."""
    try:
        # Lấy API key
        api_key = os.environ.get("GEMINI_API_KEY")
        if not api_key:
            raise ValueError("GEMINI_API_KEY not found")
        
        # Khởi tạo client
        from google import genai
        client = genai.Client(api_key=api_key)
        
        # Tạo prompt dịch
        prompt = f"""Translate the following Vietnamese text to English accurately, maintaining the exact meaning and style:

Vietnamese: {text}

English translation:"""
        
        # Gọi API
        response = client.models.generate_content(
            model="gemini-1.5-flash",  # Model nhẹ và nhanh cho dịch thuật
            contents=prompt
        )
        
        # Trả về kết quả
        return response.text.strip()
    except Exception as e:
        logger.error(f"Gemini translation error: {str(e)}")
        # Fallback: dịch đơn giản bằng từ điển nếu Gemini lỗi
        simple_translations = {
            "áo": "shirt", "quần": "pants", "đầm": "dress", "váy": "skirt",
            "đen": "black", "trắng": "white", "đỏ": "red", "xanh": "blue", "vàng": "yellow",
            "lụa": "silk", "cotton": "cotton", "len": "wool", "da": "leather",
            "dài": "long", "ngắn": "short", "rộng": "wide", "ôm": "fitted"
        }
        
        # Thay thế các từ tiếng Việt bằng tiếng Anh
        translated = text
        for vn, en in simple_translations.items():
            translated = translated.replace(vn, en)
        
        return translated

# ==================== VOICE AGENT ENDPOINTS ====================

class VoiceCommandRequest(BaseModel):
    """Voice command request model"""
    text: str
    session_id: Optional[str] = None
    context: Optional[Dict] = None

class VoiceAgentResponse(BaseModel):
    """Voice agent response model"""
    success: bool
    message: str
    action_result: Optional[Dict] = None
    session_id: str

# Global voice agent instance
voice_agent_instance = None
voice_agent_thread = None

def initialize_voice_agent():
    """Initialize voice agent in background thread"""
    global voice_agent_instance
    
    try:
        # Initialize agent
        voice_agent_instance = VoiceAgent(
            groq_api_key=os.getenv("GROQ_API_KEY"),
            websocket_url="ws://localhost:8001/ws"
        )
        
        # Start WebSocket server in background
        server = VoiceAgentServer(voice_agent_instance, port=8001)
        
        # Run in new event loop
        loop = asyncio.new_event_loop()
        asyncio.set_event_loop(loop)
        loop.run_until_complete(server.start_server())
        
    except Exception as e:
        logger.error(f"Failed to initialize voice agent: {e}")

@app.on_event("startup")
async def startup_event():
    """Start voice agent on app startup"""
    global voice_agent_thread
    
    # Start voice agent in background thread
    voice_agent_thread = threading.Thread(target=initialize_voice_agent, daemon=True)
    voice_agent_thread.start()
    
    logger.info("Voice Agent initialization started")

@app.post("/api/voice/command")
async def process_voice_command(request: VoiceCommandRequest):
    """Process voice command"""
    
    if not voice_agent_instance:
        raise HTTPException(status_code=503, detail="Voice agent not initialized")
    
    try:
        # Create context if not provided
        if not request.context:
            context = AgentContext(session_id=request.session_id or str(uuid.uuid4()))
        else:
            context = AgentContext(**request.context)
        
        # Process command
        command = await voice_agent_instance.language_model.process_command(
            request.text, 
            context
        )
        
        # Execute action
        result = await voice_agent_instance.action_executor.execute(command, context)
        
        # Generate response
        response_text = await voice_agent_instance.language_model.generate_response(
            command, 
            result
        )
        
        return VoiceAgentResponse(
            success=result.success,
            message=response_text,
            action_result={
                "action_type": result.action_type.value,
                "data": result.data,
                "error": result.error
            },
            session_id=context.session_id
        )
        
    except Exception as e:
        logger.error(f"Error processing voice command: {e}")
        raise HTTPException(status_code=500, detail=str(e))

@app.get("/api/voice/status")
async def get_voice_agent_status():
    """Get voice agent status"""
    
    if not voice_agent_instance:
        return {"status": "not_initialized"}
    
    return {
        "status": "active",
        "state": voice_agent_instance.state.value,
        "session_id": voice_agent_instance.context.session_id,
        "websocket_url": "ws://localhost:8001/ws"
    }

@app.post("/api/voice/websocket-action")
async def handle_websocket_action(action: Dict = Body(...)):
    """Handle WebSocket action from browser (mock endpoint for testing)"""
    
    # This endpoint simulates browser actions for the voice agent
    action_type = action.get("type")
    session_id = action.get("session_id")
    
    # Simulate processing
    result = {
        "success": True,
        "action_type": action_type,
        "session_id": session_id,
        "data": {}
    }
    
    # Add specific handling based on action type
    if action_type == "search":
        result["results"] = [
            {"id": 1, "name": "Product 1", "price": 100000},
            {"id": 2, "name": "Product 2", "price": 200000}
        ]
    elif action_type == "add_to_cart":
        result["data"] = {"cart_total": 1, "message": "Added to cart"}
    elif action_type == "navigate":
        result["data"] = {"current_page": action.get("target", "home")}
    
    return result

if __name__ == "__main__":
    uvicorn.run("app:app", host="0.0.0.0", port=8000, reload=True) 