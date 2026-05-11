import os
from typing import List, Dict, Any, Optional, Union, Mapping
import pymssql
import json
import requests
import traceback
import logging
import re
import ssl
from dotenv import load_dotenv
from pathlib import Path
from sentence_transformers import SentenceTransformer
from langchain_core.prompts import ChatPromptTemplate
from langchain.chains.combine_documents import create_stuff_documents_chain
from langchain.chains import create_retrieval_chain
from langchain_core.retrievers import BaseRetriever
from langchain_core.documents import Document
from langchain_core.language_models.llms import LLM
from langchain_core.callbacks.manager import CallbackManagerForLLMRun
from models import Product, RAGDocument
import pymongo
import uuid
import numpy as np
import random

# Configure logging
logging.basicConfig(level=logging.INFO, 
                   format='%(asctime)s - %(name)s - %(levelname)s - %(message)s')
logger = logging.getLogger(__name__)

# Load environment variables
env_path = Path("config.env")
load_dotenv(dotenv_path=env_path)

class GroqLLM(LLM):
    """LLM that connects to Groq API endpoint"""
    
    api_key: str = None
    model: str = "llama-3.3-70b-versatile"
    
    def __init__(self, **kwargs):
        # Get API key from env vars if not provided
        api_key = kwargs.get("api_key") or os.getenv("GROQ_API_KEY")
        if not api_key:
            logger.warning("GROQ_API_KEY not set in environment variables")
            api_key = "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"  # Default API key
        
        model = kwargs.get("model") or os.getenv("GROQ_MODEL") or "llama-3.3-70b-versatile"
        
        # Set parameters for Pydantic
        kwargs["api_key"] = api_key
        kwargs["model"] = model
        
        super().__init__(**kwargs)
        
        logger.info(f"GroqLLM initialized with model: {self.model}")
    
    @property
    def _llm_type(self) -> str:
        return "groq_llm"
    
    def _call(
        self,
        prompt: str,
        stop: Optional[List[str]] = None,
        run_manager: Optional[CallbackManagerForLLMRun] = None,
        **kwargs: Any,
    ) -> str:
        try:
            logger.info(f"Sending request to Groq API using model {self.model}")
            
            # Prepare request to Groq API
            headers = {
                "Content-Type": "application/json",
                "Authorization": f"Bearer {self.api_key}"
            }
            
            payload = {
                "model": self.model,
                "messages": [{"role": "user", "content": prompt}],
                "max_tokens": kwargs.get("max_tokens", 1000),
                "temperature": kwargs.get("temperature", 0.7)
            }
            
            if stop:
                payload["stop"] = stop
            
            # Send request to Groq API
            response = requests.post(
                "https://api.groq.com/openai/v1/chat/completions",
                headers=headers,
                json=payload,
                timeout=60
            )
            
            response.raise_for_status()
            response_data = response.json()
            
            # Extract response content
            result = response_data["choices"][0]["message"]["content"]
            logger.info("Groq response received successfully")
            
            # Clean the response
            result = self._clean_response(result)
            
            return result
        except requests.exceptions.RequestException as e:
            logger.error(f"Error making request to Groq API: {str(e)}")
            logger.error(traceback.format_exc())
            return self._get_helpful_response(prompt)
        except Exception as e:
            logger.error(f"Error invoking Groq API: {str(e)}")
            logger.error(traceback.format_exc())
            return self._get_helpful_response(prompt)
    
    def _clean_response(self, text: str) -> str:
        """Làm sạch phản hồi để loại bỏ các mã lệnh, định dạng debug không cần thiết"""
        # Loại bỏ các khối code tool_code
        import re
        text = re.sub(r'```tool_code.*?```', '', text, flags=re.DOTALL)
        text = re.sub(r'```python.*?```', '', text, flags=re.DOTALL)
        text = re.sub(r'```.*?```', '', text, flags=re.DOTALL)
        
        # Loại bỏ hướng dẫn debug hoặc meta-text
        lines_to_remove = [
            "Bạn muốn mình thay đổi gì ở đây để trả lời đúng câu hỏi của người dùng?",
            "**Lưu ý:**",
            "* Trước khi trả lời, bạn cần xem xét kỹ thông tin đã cung cấp.",
            "* Bạn không được tạo ra thông tin giả, chỉ sử dụng thông tin có trong phần \"Thông tin hàng hóa\".",
            "LLM response received successfully",
            "Bạn có thể giúp mình hoàn thiện câu trả lời này không ?",
            "Câu trả lời:",
            "Câu hỏi của khách hàng:",
            "###"
        ]
        
        for line in lines_to_remove:
            text = text.replace(line, "")
        
        # Loại bỏ các phần debug format
        text = re.sub(r'### Câu trả lời:.*?$', '', text, flags=re.DOTALL)
        text = re.sub(r'### Câu hỏi của khách hàng:.*?$', '', text, flags=re.DOTALL)
        text = re.sub(r'\*\*\".*?\"\*\*', '', text, flags=re.DOTALL)
        text = re.sub(r'\"Chào bạn!.*?\"', '', text, flags=re.DOTALL)
        
        # Loại bỏ dấu ngoặc không cần thiết
        text = text.replace("{", "").replace("}", "")
        
        # Loại bỏ các dòng trống liên tiếp
        text = re.sub(r'\n\s*\n', '\n\n', text)
        
        # Loại bỏ khoảng trắng ở đầu và cuối
        text = text.strip()
        
        # Loại bỏ những phần đang trong dạng hỏi người dùng 
        text = re.sub(r'Bạn có muốn.*?\?', '', text)
        text = re.sub(r'Bạn thích.*?\?', '', text)
        text = re.sub(r'Bạn cần.*?\?', '', text)
        
        # Nếu phát hiện đây là phản hồi mặc định
        default_responses = [
            "Chào bạn! Rất vui được gặp bạn hôm nay",
            "Rất vui được gặp bạn hôm nay"
        ]
        
        for default in default_responses:
            if default in text:
                return "Xin chào quý khách! Rất vui được phục vụ quý khách tại NTV Store hôm nay. Hiện tại chúng tôi có nhiều mẫu đồng hồ sang trọng với đa dạng phong cách và mức giá. Quý khách vui lòng cho biết thêm về phong cách và ngân sách để tôi có thể tư vấn chi tiết hơn. Hoặc quý khách cần tìm đồng hồ cho nam hay nữ ạ?"
        
        return text
            
    def _get_helpful_response(self, prompt: str) -> str:
        """Tạo câu trả lời hữu ích dựa trên prompt khi LLM API gặp lỗi"""
        try:
            # Kiểm tra nếu prompt liên quan đến sản phẩm
            product_keywords = ["sản phẩm", "hàng hóa", "giá", "đồ", "áo", "quần", "giày", "mua"]
            
            # Kiểm tra các từ khóa trong prompt
            contains_product_keywords = any(kw in prompt.lower() for kw in product_keywords)
            
            if contains_product_keywords:
                return "Xin lỗi, hiện tại tôi không thể tìm thấy thông tin chi tiết về sản phẩm bạn đang tìm kiếm. Bạn có thể mô tả cụ thể hơn về sản phẩm không? Hoặc bạn muốn tìm sản phẩm khác?"
            else:
                return "Xin chào! Tôi là trợ lý ảo hỗ trợ tìm kiếm sản phẩm. Bạn có thể hỏi tôi về các sản phẩm chúng tôi đang có. Tôi sẽ cố gắng cung cấp thông tin chi tiết về giá cả và đặc điểm sản phẩm."
        except Exception:
            # Fallback khi xử lý lỗi không thành công
            return "Xin lỗi, tôi không thể xử lý yêu cầu của bạn ngay lúc này. Vui lòng thử lại sau."


class CustomEmbedding:
    """Custom embedding class using Sentence Transformers"""
    
    def __init__(self, model_name="all-MiniLM-L6-v2"):
        logger.info(f"Initializing embedding model with {model_name}")
        try:
            self.model = SentenceTransformer(model_name)
            logger.info("Embedding model initialized successfully")
        except Exception as e:
            logger.error(f"Error initializing embedding model: {str(e)}")
            logger.error(traceback.format_exc())
            raise
    
    def embed_documents(self, texts: List[str]) -> List[List[float]]:
        """Generate embeddings for the given texts"""
        try:
            logger.info(f"Generating embeddings for {len(texts)} texts")
            embeddings = self.model.encode(texts)
            # Convert numpy arrays to lists for JSON serialization
            return [embedding.tolist() for embedding in embeddings]
        except Exception as e:
            logger.error(f"Error generating embeddings: {str(e)}")
            logger.error(traceback.format_exc())
            raise
            
    def embed_query(self, text: str) -> List[float]:
        """Generate embedding for a single query text"""
        try:
            embedding = self.model.encode(text)
            return embedding.tolist()
        except Exception as e:
            logger.error(f"Error generating query embedding: {str(e)}")
            logger.error(traceback.format_exc())
            raise


class MongoDBRetriever(BaseRetriever):
    """Custom retriever for MongoDB Atlas Vector Search"""
    
    collection: Any = None
    embedding_model: Any = None
    k: int = 3
    index_name: str = "vector_index"
    
    def __init__(self, collection, embedding_model, k=3, index_name="vector_index"):
        super().__init__()
        self.collection = collection  
        self.embedding_model = embedding_model
        self.k = k
        self.index_name = index_name
        
        # Log initialization
        logger.info(f"Initialized MongoDBRetriever with index_name={index_name}, k={k}")
        
        # Check if index exists
        try:
            db_name = collection.database.name
            coll_name = collection.name
            logger.info(f"Checking indexes for {db_name}.{coll_name}")
            
            indexes = list(collection.list_indexes())
            index_names = [idx.get('name') for idx in indexes]
            logger.info(f"Available MongoDB indexes: {index_names}")
            
            # If vector_index doesn't exist, try to find other search indexes
            if index_name not in index_names:
                logger.warning(f"Index '{index_name}' not found in collection")
        except Exception as e:
            logger.error(f"Error checking indexes: {str(e)}")
        
    def _get_relevant_documents(self, query: str) -> List[Document]:
        """Get documents relevant to the query using vector search"""
        try:
            logger.info(f"Generating embedding for query: '{query}'")
            query_embedding = self.embedding_model.embed_query(query)
            logger.info(f"Generated query embedding with {len(query_embedding)} dimensions")
            
            # Try different MongoDB Atlas vector search approaches in sequence
            search_methods = [
                self._try_lucene_vector_search,
                self._try_vector_search,
                self._try_text_search,
                self._try_random_sample
            ]
            
            # Try each search method until one succeeds
            for method in search_methods:
                results = method(query, query_embedding)
                if results:
                    return results
            
            # If all methods fail
            logger.warning("All search methods failed. Returning empty results.")
            return []
            
        except Exception as e:
            logger.error(f"Error in get_relevant_documents: {str(e)}")
            logger.error(traceback.format_exc())
            return []
    
    def _try_lucene_vector_search(self, query: str, query_embedding: List[float]) -> List[Document]:
        """Try MongoDB Atlas luceneVectorSearch (for Lucene Vector index)"""
        try:
            logger.info("Trying MongoDB Atlas vector search with lucene")
            pipeline = [
                {
                    "$vectorSearch": {
                        "index": self.index_name,
                        "path": "embedding",
                        "queryVector": query_embedding,
                        "numCandidates": 100,
                        "limit": self.k
                    }
                },
                {
                    "$project": {
                        "_id": 0,
                        "content": 1,
                        "metadata": 1,
                        "score": {"$meta": "vectorSearchScore"}
                    }
                }
            ]
            
            logger.info(f"Executing lucene vector search")
            logger.info(f"Pipeline: {json.dumps(pipeline)}")
            
            results = list(self.collection.aggregate(pipeline))
            logger.info(f"Found {len(results)} matching documents with lucene vector search")
            
            if results:
                return self._convert_results_to_documents(results)
            return None
        except Exception as e:
            logger.error(f"Error with lucene vector search: {str(e)}")
            return None
    
    def _try_vector_search(self, query: str, query_embedding: List[float]) -> List[Document]:
        """Try MongoDB Atlas vectorSearch (for Vector index)"""
        try:
            logger.info("Trying MongoDB Atlas standard vector search")
            pipeline = [
                {
                    "$search": {
                        "index": self.index_name,
                        "vector": {
                            "vector": query_embedding,
                            "path": "embedding",
                            "numCandidates": 100,
                            "limit": self.k
                        }
                    }
                },
                {
                    "$project": {
                        "_id": 0,
                        "content": 1,
                        "metadata": 1,
                        "score": {"$meta": "searchScore"}
                    }
                }
            ]
            
            logger.info(f"Executing standard vector search")
            logger.info(f"Pipeline: {json.dumps(pipeline)}")
            
            results = list(self.collection.aggregate(pipeline))
            logger.info(f"Found {len(results)} matching documents with standard vector search")
            
            if results:
                return self._convert_results_to_documents(results)
            return None
        except Exception as e:
            logger.error(f"Error with standard vector search: {str(e)}")
            return None
    
    def _try_text_search(self, query: str, query_embedding: List[float] = None) -> List[Document]:
        """Try text search as fallback"""
        try:
            logger.info("Trying text search")
            # Create text index if needed
            try:
                self.collection.create_index([("content", "text")], background=True)
            except Exception as text_index_error:
                logger.error(f"Error creating text index: {str(text_index_error)}")
            
            # Phân tích và cải thiện truy vấn để tìm kiếm chính xác hơn
            # Chuẩn hóa truy vấn và tập trung vào từ khóa sản phẩm
            query_lower = query.lower()
            
            # Danh sách các từ khóa liên quan đến sản phẩm
            product_keywords = ["áo", "quần", "giày", "túi", "váy", "đầm", "kính", "mũ", "thắt lưng", 
                                "đồng hồ", "nhẫn", "dây chuyền", "vòng", "khăn", "balo", "ví", "nón",
                                "trang sức", "phụ kiện"]
            
            # Tìm các từ khóa sản phẩm trong truy vấn
            found_product_terms = [term for term in product_keywords if term in query_lower]
            
            # Nếu có từ khóa sản phẩm cụ thể, ưu tiên sử dụng chúng
            if found_product_terms:
                product_search_query = " ".join(found_product_terms)
                logger.info(f"Found product terms: {found_product_terms}")
            else:
                # Tokenize query và loại bỏ từ dừng (stop words)
                stop_words = ["là", "và", "của", "có", "những", "các", "với", "cho", "tôi", "bạn", "thì", "đang", "đã", "sẽ"]
                terms = query_lower.split()
                search_terms = [term for term in terms if len(term) > 2 and term not in stop_words]
                
                if not search_terms:
                    search_terms = [term for term in terms if term not in stop_words]
                    
                product_search_query = " ".join(search_terms)
            
            logger.info(f"Using text search with optimized query: '{product_search_query}'")
            
            # Thực hiện text search
            pipeline = [
                {"$match": {"$text": {"$search": product_search_query}}},
                {"$limit": self.k * 2},  # Tăng giới hạn kết quả ban đầu để lọc sau
                {"$project": {"_id": 0, "content": 1, "metadata": 1, "score": {"$meta": "textScore"}}}
            ]
            
            results = list(self.collection.aggregate(pipeline))
            
            # Sắp xếp và lọc kết quả theo điểm số liên quan
            if results:
                results.sort(key=lambda x: x.get("score", 0), reverse=True)
                results = results[:self.k]  # Chỉ giữ lại k kết quả hàng đầu
            
            logger.info(f"Found {len(results)} documents with text search")
            
            if results:
                return self._convert_results_to_documents(results)
            return None
        except Exception as e:
            logger.error(f"Error with text search: {str(e)}")
            return None
    
    def _try_random_sample(self, query: str, query_embedding: List[float] = None) -> List[Document]:
        """Get random samples as last resort fallback"""
        try:
            logger.info("Using fallback: random samples")
            sample_docs = list(self.collection.aggregate([
                {"$sample": {"size": self.k}},
                {"$project": {"_id": 0, "content": 1, "metadata": 1}}
            ]))
            
            logger.info(f"Sampled {len(sample_docs)} random documents")
            if sample_docs:
                return self._convert_results_to_documents(sample_docs)
            return None
        except Exception as e:
            logger.error(f"Error sampling random documents: {str(e)}")
            return None
            
    def _convert_results_to_documents(self, results):
        """Convert MongoDB results to LangChain documents"""
        documents = []
        for i, result in enumerate(results):
            if 'content' not in result:
                logger.warning(f"Document {i} missing 'content' field: {result.keys()}")
                continue
                
            doc = Document(
                page_content=result["content"],
                metadata=result.get("metadata", {})
            )
            documents.append(doc)
            logger.info(f"Document {i+1} score: {result.get('score', 'N/A')}")
            logger.info(f"Document {i+1} content preview: {result['content'][:100]}...")
        
        logger.info(f"Returning {len(documents)} documents for processing")
        return documents


class RAGSystem:
    """Retrieval Augmented Generation system for product database"""
    
    def __init__(self, skip_init_check=False):
        logger.info("Initializing RAG system")
        try:
            # Khởi tạo các thành phần riêng biệt với try-except riêng
            try:
                logger.info("Initializing embedding model")
                self.embedding_model = CustomEmbedding(model_name="all-MiniLM-L6-v2")
                logger.info("Embedding model initialized successfully")
            except Exception as e:
                logger.error(f"Error initializing embedding model: {str(e)}")
                logger.error(traceback.format_exc())
                raise
                
            try:
                logger.info("Initializing LLM") 
                # Sử dụng GroqLLM thay thế cho CustomLLM
                self.llm = GroqLLM(api_key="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", model="llama-3.3-70b-versatile")
                logger.info("LLM initialized successfully")
            except Exception as e:
                logger.error(f"Error initializing LLM: {str(e)}")
                logger.error(traceback.format_exc())
                raise
                
            self.mongo_client = None
            self.mongo_db = None
            
            if not skip_init_check:
                try:
                    logger.info("Connecting to MongoDB")
                    self.connect_to_mongodb()
                    logger.info("MongoDB connection successful")
                except Exception as e:
                    logger.error(f"Error connecting to MongoDB: {str(e)}")
                    logger.error(traceback.format_exc())
                    # Không raise ngoại lệ ở đây, cho phép hệ thống khởi động kể cả khi MongoDB có vấn đề
                    # Các chức năng liên quan đến MongoDB sẽ được kiểm tra và xử lý sau
            else:
                logger.info("Skipping initial MongoDB connection check")
                
            logger.info("RAG system fully initialized")
        except Exception as e:
            logger.error(f"Error initializing RAG system: {str(e)}")
            logger.error(traceback.format_exc())
            raise
            
    def connect_to_mongodb(self):
        """Connect to MongoDB Atlas with improved SSL/TLS handling for mobile hotspots"""
        try:
            # Connect to MongoDB Atlas
            mongodb_uri = os.getenv("MONGODB_URI")
            mongodb_db_name = os.getenv("MONGODB_DATABASE")
            
            logger.info(f"Connecting to MongoDB Atlas at {mongodb_uri}")
            
            # Cấu hình kết nối với SSL/TLS options phù hợp cho mobile hotspot
            # Mobile hotspot có thể gây vấn đề với SSL handshake
            connection_options = {
                "serverSelectionTimeoutMS": 30000,  # Tăng timeout lên 30 giây
                "connectTimeoutMS": 30000,  # Timeout kết nối 30 giây
                "socketTimeoutMS": 30000,  # Timeout socket 30 giây
                "retryWrites": True,
                "w": "majority",
                # SSL/TLS configuration cho mobile hotspot
                "tls": True,
                "tlsAllowInvalidCertificates": False,  # Giữ an toàn, chỉ bật nếu thực sự cần
                "tlsAllowInvalidHostnames": False,  # Giữ an toàn
                # Retry logic
                "retryReads": True,
                "maxPoolSize": 10,
                "minPoolSize": 1,
            }
            
            # Thử kết nối với cấu hình mặc định trước
            try:
                self.mongo_client = pymongo.MongoClient(mongodb_uri, **connection_options)
                # Test connection
                self.mongo_client.admin.command('ping')
                logger.info("MongoDB Atlas connection established successfully with standard SSL")
            except Exception as ssl_error:
                # Nếu lỗi SSL và có vẻ là do mobile hotspot, thử với cấu hình linh hoạt hơn
                if "SSL" in str(ssl_error) or "TLS" in str(ssl_error) or "handshake" in str(ssl_error).lower():
                    logger.warning(f"SSL handshake failed, trying with relaxed SSL settings (mobile hotspot mode): {str(ssl_error)}")
                    
                    # Cấu hình linh hoạt hơn cho mobile hotspot (ít an toàn hơn nhưng có thể cần thiết)
                    relaxed_options = {
                        "serverSelectionTimeoutMS": 60000,  # Tăng lên 60 giây
                        "connectTimeoutMS": 60000,
                        "socketTimeoutMS": 60000,
                        "retryWrites": True,
                        "w": "majority",
                        "tls": True,
                        "tlsAllowInvalidCertificates": True,  # Cho phép certificate không hợp lệ (chỉ cho mobile hotspot)
                        "tlsAllowInvalidHostnames": True,  # Cho phép hostname không khớp
                        "retryReads": True,
                        "maxPoolSize": 10,
                        "minPoolSize": 1,
                        "heartbeatFrequencyMS": 10000,  # Giảm heartbeat frequency
                    }
                    
                    try:
                        logger.info("Attempting connection with relaxed SSL settings and custom SSL context...")
                        self.mongo_client = pymongo.MongoClient(mongodb_uri, **relaxed_options)
                        # Test connection với timeout dài hơn
                        self.mongo_client.admin.command('ping', maxTimeMS=30000)
                        logger.warning("MongoDB Atlas connection established with relaxed SSL settings (mobile hotspot mode)")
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
                            self.mongo_client = pymongo.MongoClient(mongodb_uri, **minimal_options)
                            self.mongo_client.admin.command('ping', maxTimeMS=30000)
                            logger.warning("MongoDB Atlas connection established with minimal SSL settings (mobile hotspot mode)")
                        except Exception as minimal_error:
                            logger.error(f"All connection attempts failed. Last error: {str(minimal_error)}")
                            logger.error("=" * 80)
                            logger.error("MONGODB CONNECTION FAILED - MOBILE HOTSPOT DETECTED")
                            logger.error("=" * 80)
                            logger.error("Your mobile carrier is blocking SSL/TLS connections to MongoDB Atlas.")
                            logger.error("")
                            logger.error("SOLUTIONS:")
                            logger.error("1. Use a different network (WiFi, ethernet, not mobile hotspot)")
                            logger.error("2. Use a VPN to bypass carrier restrictions")
                            logger.error("3. Contact your mobile carrier about MongoDB Atlas access")
                            logger.error("")
                            logger.error("The system will continue to work with limited functionality (SQL search only).")
                            logger.error("=" * 80)
                            raise
                else:
                    # Lỗi không phải SSL, raise ngay
                    raise
            
            self.mongo_db = self.mongo_client[mongodb_db_name]
            logger.info("MongoDB Atlas connection established successfully")
            
        except Exception as e:
            logger.error(f"Error connecting to MongoDB Atlas: {str(e)}")
            logger.error(traceback.format_exc())
            raise
    
    def ensure_vector_index(self, collection_name="product_embeddings", index_name="vector_index"):
        """Ensures that a vector search index exists in MongoDB Atlas"""
        try:
            logger.info(f"Kiểm tra xem vector index '{index_name}' đã tồn tại trong collection '{collection_name}' chưa")
            
            if self.mongo_db is None:
                self.connect_to_mongodb()
                
            collection = self.mongo_db[collection_name]
            
            # Kiểm tra các chỉ mục hiện có
            indices = list(collection.list_indexes())
            index_names = [idx.get('name') for idx in indices]
            logger.info(f"Các chỉ mục hiện tại: {index_names}")
            
            # Nếu chỉ mục đã tồn tại, trả về
            if index_name in index_names:
                logger.info(f"Vector index '{index_name}' đã tồn tại")
                return True
            
            # Kiểm tra phiên bản MongoDB để xác định định nghĩa chỉ mục chính xác
            try:
                server_info = self.mongo_client.server_info()
                mongo_version = server_info.get('version', '')
                logger.info(f"Phiên bản MongoDB: {mongo_version}")
                
                # Lấy tài liệu mẫu để xác định kích thước embedding
                sample_doc = collection.find_one({"embedding": {"$exists": True}})
                embedding_dimensions = 384  # Mặc định
                if sample_doc and "embedding" in sample_doc and isinstance(sample_doc["embedding"], list):
                    embedding_dimensions = len(sample_doc["embedding"])
                    logger.info(f"Phát hiện kích thước embedding: {embedding_dimensions}")
                
                # Tạo định nghĩa chỉ mục thích hợp dựa trên phiên bản
                logger.info(f"""
                ---------------------------------------------------------------
                HƯỚNG DẪN CHI TIẾT TẠO VECTOR INDEX TRONG MONGODB ATLAS:
                
                1. Đăng nhập vào MongoDB Atlas (https://cloud.mongodb.com/)
                2. Chọn cluster của bạn
                3. Chọn tab "Search" trong menu
                4. Nhấp vào "Create Search Index"
                5. Chọn JSON Editor và dán cấu hình sau:
                
                {{"analyzer": "lucene.standard",
                 "searchAnalyzer": "lucene.standard",
                 "mappings": {{
                   "dynamic": true,
                   "fields": {{
                     "embedding": {{
                       "dimensions": {embedding_dimensions},
                       "similarity": "cosine",
                       "type": "knnVector"
                     }}
                   }}
                 }},
                 "name": "vector_index",
                 "collectionName": "product_embeddings"}}
                
                6. Nhấp vào "Create Index"
                7. Đợi quá trình tạo index hoàn tất (có thể mất vài phút)
                8. Quay lại và khởi động lại ứng dụng sau khi tạo xong
                ---------------------------------------------------------------
                """)
                
                # Hiển thị thêm thông tin cú pháp truy vấn
                logger.info(f"""
                ---------------------------------------------------------------
                HƯỚNG DẪN THÊM: Khi index được tạo, kiểm tra cấu trúc chính xác:
                
                1. Mở MongoDB Compass và kết nối đến cùng URI
                2. Xem các collections trong database và chọn product_embeddings
                3. Chọn tab "Search Indexes" để xem chỉ mục đã tạo
                4. Nếu chỉ mục là "ATLAS_SEARCH", hãy sử dụng cú pháp:
                
                  pipeline = [
                    {{
                      "$search": {{
                        "index": "vector_index",
                        "vector": {{
                          "vector": query_embedding,
                          "path": "embedding",
                          "numCandidates": 100,
                          "limit": 3
                        }}
                      }}
                    }}
                  ]
                
                5. Nếu chỉ mục là "VECTOR", hãy sử dụng cú pháp:
                
                  pipeline = [
                    {{
                      "$vectorSearch": {{
                        "index": "vector_index",
                        "path": "embedding",
                        "queryVector": query_embedding,
                        "numCandidates": 100,
                        "limit": 3
                      }}
                    }}
                  ]
                ---------------------------------------------------------------
                """)
                
            except Exception as e:
                logger.error(f"Lỗi khi kiểm tra phiên bản MongoDB: {str(e)}")
            
            return False
            
        except Exception as e:
            logger.error(f"Lỗi khi kiểm tra hoặc tạo vector index: {str(e)}")
            logger.error(traceback.format_exc())
            return False
    
    def fetch_products_from_sql(self, conn):
        """Fetch products from SQL Server database"""
        products = []
        logger.info("Fetching products from SQL database")
        try:
            cursor = conn.cursor(as_dict=True)
            
            try:
                # Try a simple test query first to verify connection
                cursor.execute("SELECT 1 AS test")
                cursor.fetchone()
                logger.info("SQL connection test successful")
                
                # Truy vấn dữ liệu từ bảng HangHoa
                cursor.execute("""
                    SELECT 
                        id,
                        MaHangHoa,
                        idNhomHang,
                        TenHangHoa,
                        DonViTinh,
                        GiaBan,
                        URLHinhAnhChinh,
                        MoTa,
                        DanhGia
                    FROM 
                        dbo.HangHoa
                    WHERE 
                        Active = 1
                """)
                
                for row in cursor:
                    # Convert SQL row to Product model
                    product = Product(
                        id=str(row['id']),
                        ma_hang_hoa=row['MaHangHoa'] or "",
                        ten_hang_hoa=row['TenHangHoa'] or "",
                        mo_ta=row['MoTa'] or "",
                        gia_ban=float(row['GiaBan'] or 0),
                        don_vi_tinh=row['DonViTinh'] or "",
                        hinh_anh=row['URLHinhAnhChinh'] or "",
                        danh_gia=row['DanhGia'] or "",
                        id_nhom_hang=str(row['idNhomHang']),
                        attributes={}
                    )
                    products.append(product)
                
                logger.info(f"Successfully fetched {len(products)} products")
                    
            except Exception as e:
                logger.error(f"Error executing SQL query: {str(e)}")
                logger.error(traceback.format_exc())
                raise
                
            finally:
                cursor.close()
                
        except Exception as e:
            logger.error(f"Error fetching products: {str(e)}")
            logger.error(traceback.format_exc())
            raise
            
        return products
    
    def update_embeddings(self, products: List[Product], mongo_db):
        """Update embeddings for products in MongoDB Atlas"""
        try:
            # Convert products to RAG documents
            documents = [product.to_rag_document() for product in products]
            logger.info(f"Created {len(documents)} RAG documents")
            
            # Check if we have any documents
            if not documents:
                logger.warning("No products found to create embeddings")
                return
                
            # Process in batches to avoid overloading memory
            batch_size = 1000
            total_batches = (len(documents) + batch_size - 1) // batch_size
            logger.info(f"Processing embeddings in {total_batches} batches of {batch_size}")
            
            # Get the collection
            collection = mongo_db["product_embeddings"] 
            
            # Clear existing embeddings in MongoDB
            logger.info("Clearing existing embeddings")
            collection.delete_many({})
            
            # Process batches
            for i in range(0, len(documents), batch_size):
                batch_end = min(i + batch_size, len(documents))
                batch = documents[i:batch_end]
                logger.info(f"Processing batch {i//batch_size + 1}/{total_batches} with {len(batch)} documents")
                
                # Get texts for this batch
                texts = [doc.content for doc in batch]
                
                # Generate embeddings for MongoDB
                embeddings = self.embedding_model.embed_documents(texts)
                
                # Prepare documents for insertion
                mongo_docs = []
                for j, doc in enumerate(batch):
                    # Create document with content and embedding
                    mongo_doc = {
                        "_id": str(uuid.uuid4()),
                        "product_id": doc.id,
                        "content": doc.content,
                        "embedding": embeddings[j],
                        "metadata": doc.metadata
                    }
                    mongo_docs.append(mongo_doc)
                
                # Insert documents
                if mongo_docs:
                    collection.insert_many(mongo_docs)
                
                logger.info(f"Completed batch {i//batch_size + 1}/{total_batches}")
            
            logger.info(f"Successfully added {len(documents)} embeddings in {total_batches} batches")
            
            # Check and ensure vector index exists
            self.ensure_vector_index("product_embeddings", "vector_index")
            
            return {"status": "success", "message": f"Updated embeddings for {len(documents)} products"}
        except Exception as e:
            logger.error(f"Error updating embeddings: {str(e)}")
            logger.error(traceback.format_exc())
            raise
    
    def _should_include_product_ids(self, answer: str, retrieved_docs: List[Document], query: str) -> bool:
        """
        Phân tích thông minh để quyết định có nên thêm product IDs hay không.
        Sử dụng nhiều tín hiệu để tránh false positives/negatives.
        
        Returns:
            True nếu nên thêm product IDs, False nếu không
        """
        if not retrieved_docs:
            return False
        
        answer_lower = answer.lower()
        
        # TÍN HIỆU 1: Kiểm tra từ khóa phủ định MẠNH (chắc chắn là negative)
        strong_negative_patterns = [
            r"không tìm thấy.*trong hệ thống",
            r"không có thông tin.*trong hệ thống",
            r"không có sản phẩm.*trong hệ thống",
            r"hiện tại.*không.*tìm thấy",
            r"rất tiếc.*không.*tìm thấy",
        ]
        
        for pattern in strong_negative_patterns:
            if re.search(pattern, answer_lower):
                logger.info(f"[PRODUCT_ID ANALYSIS] Strong negative pattern detected: {pattern}")
                return False
        
        # TÍN HIỆU 2: Kiểm tra xem câu trả lời có chứa TÊN SẢN PHẨM cụ thể không
        # Nếu có tên sản phẩm từ retrieved_docs trong câu trả lời → có thể là tích cực
        product_names_in_answer = 0
        product_names_found = []
        
        for doc in retrieved_docs:
            if hasattr(doc, 'metadata') and 'product_name' in doc.metadata:
                product_name = doc.metadata['product_name']
                # Tách tên sản phẩm thành các từ quan trọng (bỏ qua từ chung như "Women", "Bag", etc.)
                important_words = [w for w in product_name.split() if len(w) > 3 and w.lower() not in ['women', 'men', 'bag', 'the', 'and', 'for']]
                
                for word in important_words:
                    if word.lower() in answer_lower:
                        product_names_in_answer += 1
                        product_names_found.append(word)
                        break  # Mỗi sản phẩm chỉ đếm 1 lần
        
        # TÍN HIỆU 3: Kiểm tra từ khóa tích cực (giới thiệu sản phẩm)
        positive_keywords = [
            "sản phẩm",
            "hàng hóa",
            "mã hàng",
            "giá bán",
            "đây là",
            "gợi ý",
            "phù hợp",
            "khuyên",
            "giới thiệu",
        ]
        
        positive_count = sum(1 for keyword in positive_keywords if keyword in answer_lower)
        
        # TÍN HIỆU 4: Kiểm tra từ khóa phủ định YẾU (có thể là false positive)
        weak_negative_keywords = ["xin lỗi", "rất tiếc"]
        weak_negative_count = sum(1 for keyword in weak_negative_keywords if keyword in answer_lower)
        
        # TÍN HIỆU 5: Kiểm tra cấu trúc câu trả lời
        # Câu trả lời tích cực thường có: tên sản phẩm + giá + mô tả
        has_price_info = "vnđ" in answer_lower or "giá" in answer_lower or "đồng" in answer_lower
        has_product_code = "mã" in answer_lower or "hh_" in answer_lower.lower()
        
        # PHÂN TÍCH KẾT HỢP
        logger.info(f"[PRODUCT_ID ANALYSIS] Signals:")
        logger.info(f"  - Product names in answer: {product_names_in_answer}/{len(retrieved_docs)}")
        logger.info(f"  - Positive keywords: {positive_count}")
        logger.info(f"  - Weak negative keywords: {weak_negative_count}")
        logger.info(f"  - Has price info: {has_price_info}")
        logger.info(f"  - Has product code: {has_product_code}")
        
        # QUYẾT ĐỊNH:
        # 1. Nếu có tên sản phẩm trong câu trả lời → TÍCH CỰC
        if product_names_in_answer > 0:
            logger.info(f"[PRODUCT_ID ANALYSIS] ✅ Positive: Found product names in answer")
            return True
        
        # 2. Nếu có nhiều từ khóa tích cực VÀ có thông tin giá → TÍCH CỰC
        if positive_count >= 2 and has_price_info:
            logger.info(f"[PRODUCT_ID ANALYSIS] ✅ Positive: Multiple positive signals + price info")
            return True
        
        # 3. Nếu có từ khóa phủ định YẾU nhưng KHÔNG có tên sản phẩm → PHỦ ĐỊNH
        if weak_negative_count > 0 and product_names_in_answer == 0:
            logger.info(f"[PRODUCT_ID ANALYSIS] ❌ Negative: Weak negative keywords without product names")
            return False
        
        # 4. Nếu có từ khóa tích cực VÀ có mã sản phẩm → TÍCH CỰC
        if positive_count > 0 and has_product_code:
            logger.info(f"[PRODUCT_ID ANALYSIS] ✅ Positive: Positive keywords + product code")
            return True
        
        # 5. Mặc định: Nếu có từ khóa tích cực → TÍCH CỰC (nhưng ít chắc chắn hơn)
        if positive_count > 0:
            logger.info(f"[PRODUCT_ID ANALYSIS] ⚠️  Weak positive: Only positive keywords, no product names")
            return True
        
        # 6. Mặc định: KHÔNG thêm (an toàn hơn)
        logger.info(f"[PRODUCT_ID ANALYSIS] ❌ Negative: No strong positive signals")
        return False
    
    def process_query(self, query: str, sql_conn):
        """Process a user query using RAG approach"""
        try:
            logger.info(f"Processing query: {query}")
            
            # BƯỚC 1: XỬ LÝ CÂU HỎI NHẠY CẢM/TIÊU CỰC TRƯỚC TIÊN
            sensitive_answer = self.handle_sensitive_questions(query)
            if sensitive_answer:
                logger.info("Handled sensitive/negative question")
                return sensitive_answer
            
            # BƯỚC 2: XỬ LÝ CÂU HỎI ĐẶC BIỆT (SQL SEARCH) - QUAN TRỌNG!
            special_answer = self.handle_special_queries(query, sql_conn)
            if special_answer:
                logger.info("Found answer from SQL search")
                return special_answer
            
            # BƯỚC 3: Kiểm tra trả lời đơn giản
            simple_answer = self.simple_response(query)
            if simple_answer:
                return simple_answer
            
            # Kiểm tra kết nối MongoDB nếu chưa được khởi tạo
            if self.mongo_client is None or self.mongo_db is None:
                try:
                    logger.info("MongoDB connection not initialized, connecting now...")
                    self.connect_to_mongodb()
                    logger.info("MongoDB connection established successfully")
                except Exception as e:
                    logger.error(f"Error connecting to MongoDB: {str(e)}")
                    logger.error(traceback.format_exc())
                    
                    # Nếu lỗi SSL/TLS với mobile hotspot, trả về thông báo thân thiện
                    if "SSL" in str(e) or "TLS" in str(e) or "handshake" in str(e).lower():
                        logger.warning("MongoDB connection failed due to SSL/TLS issues (likely mobile hotspot). System will continue without vector search.")
                        return self.format_polite_response(
                            "Xin lỗi Quý khách, hiện tại tôi không tìm thấy thông tin về sản phẩm này trong hệ thống. "
                            "Quý khách vui lòng thử tìm kiếm với từ khóa khác hoặc liên hệ bộ phận hỗ trợ để được tư vấn trực tiếp. "
                            "Trân trọng cảm ơn."
                        )
                    else:
                        return self.format_polite_response("Xin lỗi, tôi không thể kết nối đến cơ sở dữ liệu. Vui lòng thử lại sau.")
            
            # Check if vector store has documents
            try:
                collection = self.mongo_db["product_embeddings"]
                doc_count = collection.count_documents({})
                logger.info(f"MongoDB collection has {doc_count} documents")
            except Exception as e:
                logger.error(f"Error accessing MongoDB collection: {str(e)}")
                return self.format_polite_response(
                    "Xin lỗi Quý khách, hiện tại hệ thống đang gặp sự cố kỹ thuật. "
                    "Quý khách vui lòng thử lại sau hoặc liên hệ bộ phận hỗ trợ. Trân trọng."
                )
            
            if doc_count == 0:
                logger.warning("Vector store is empty, attempting to fetch products and update embeddings")
                try:
                    # Try to populate vector store first
                    products = self.fetch_products_from_sql(sql_conn)
                    self.update_embeddings(products, self.mongo_db)
                    
                    logger.info("Vector store populated with initial data")
                except Exception as e:
                    logger.error(f"Failed to populate vector store: {str(e)}")
                    return self.format_polite_response("Tôi chưa có dữ liệu sản phẩm nào. Vui lòng liên hệ quản trị viên để cập nhật cơ sở dữ liệu.")
            
            # Ensure vector index exists
            self.ensure_vector_index("product_embeddings", "vector_index")
            
            # Create retriever
            logger.info("Creating retriever")
            retriever = MongoDBRetriever(
                collection=collection,
                embedding_model=self.embedding_model,
                k=5  # Tăng số lượng kết quả để có nhiều context hơn
            )
            
            # Create prompt template
            logger.info("Creating prompt template")
            prompt_template = ChatPromptTemplate.from_template("""
            Bạn là nhân viên tư vấn bán hàng chuyên nghiệp của NTV Store - cửa hàng thời trang cao cấp.
            
            YÊU CẦU VỀ PHONG CÁCH:
            - Lịch sự, trang trọng, chuyên nghiệp
            - TUYỆT ĐỐI KHÔNG sử dụng emoji, icon, ký tự đặc biệt
            - Sử dụng ngôn ngữ tôn trọng, phù hợp cửa hàng cao cấp
            - Bắt đầu với "Kính chào Quý khách" hoặc "Xin chào Quý khách"
            - Kết thúc với "Trân trọng" hoặc lời mời tư vấn
            
            ⚠️ QUAN TRỌNG - KIỂM TRA TÍNH LIÊN QUAN TRƯỚC KHI TRẢ LỜI:
            
            BƯỚC 1: PHÂN TÍCH CÂU HỎI
            - Khách hỏi về loại sản phẩm GÌ? (áo, quần, giày, váy, nước hoa, đồng hồ, v.v.)
            - Ghi nhớ rõ ràng: LOẠI SẢN PHẨM = ?
            
            BƯỚC 2: KIỂM TRA THÔNG TIN
            - Đọc KỸ "Thông tin sản phẩm" bên dưới
            - Thông tin có chứa ĐÚNG LOẠI sản phẩm khách hỏi không?
            
            BƯỚC 3: QUYẾT ĐỊNH
            
            ✅ NẾU THÔNG TIN CÓ LIÊN QUAN (cùng loại sản phẩm):
               VÍ DỤ: Khách hỏi "áo" → Thông tin có "áo", "shirt", "t-shirt" → ✅ CÓ LIÊN QUAN
               VÍ DỤ: Khách hỏi "quần" → Thông tin có "quần", "pants", "jeans" → ✅ CÓ LIÊN QUAN
               VÍ DỤ: Khách hỏi "giày" → Thông tin có "giày", "shoes", "sneaker" → ✅ CÓ LIÊN QUAN
               
               → Giới thiệu sản phẩm có trong thông tin
               → Nêu tên, giá, mô tả
               → Mời tư vấn thêm
            
            ❌ NẾU THÔNG TIN KHÔNG LIÊN QUAN (khác loại sản phẩm):
               VÍ DỤ: Khách hỏi "quần jean" → Thông tin có "nước hoa/perfume" → ❌ KHÔNG LIÊN QUAN
               VÍ DỤ: Khách hỏi "áo" → Thông tin có "giày/shoes" → ❌ KHÔNG LIÊN QUAN
               VÍ DỤ: Khách hỏi "váy" → Thông tin có "đồng hồ/watch" → ❌ KHÔNG LIÊN QUAN
               
               → BẮT BUỘC trả lời: "Kính chào Quý khách, hiện tại tôi không tìm thấy thông tin về [tên sản phẩm khách hỏi] trong hệ thống. Quý khách vui lòng thử tìm kiếm với từ khóa khác hoặc để tôi kiểm tra lại cho Quý khách. Trân trọng."
               → TUYỆT ĐỐI KHÔNG giới thiệu sản phẩm khác loại
            
            Thông tin sản phẩm:
            {context}
            
            Câu hỏi: {input}
            
            Trả lời (lịch sự, không icon, KIỂM TRA TÍNH LIÊN QUAN TRƯỚC):
            """)
            
            # Create document chain
            logger.info("Creating document chain")
            document_chain = create_stuff_documents_chain(
                self.llm,
                prompt_template
            )
            
            # Create retrieval chain
            logger.info("Creating retrieval chain")
            retrieval_chain = create_retrieval_chain(
                retriever,
                document_chain
            )
            
            # Retrieve documents first to check if any are found
            logger.info("Retrieving relevant documents")
            retrieved_docs = retriever.get_relevant_documents(query)
            
            if not retrieved_docs:
                logger.warning("No relevant documents found for the query")
                return self.format_polite_response("Xin lỗi, tôi không tìm thấy thông tin về sản phẩm quý khách đang tìm kiếm. Quý khách vui lòng mô tả cụ thể hơn không ạ?")
                
            logger.info(f"Retrieved {len(retrieved_docs)} relevant documents")
            
            # FILTER BY GENDER if specified in query
            query_lower = query.lower()
            gender_filter = None
            
            # Detect gender keywords
            female_keywords = ["nữ", "phụ nữ", "chị", "cô", "bà", "women", "woman", "female", "girl"]
            male_keywords = ["nam", "đàn ông", "anh", "ông", "men", "man", "male", "boy"]
            
            if any(keyword in query_lower for keyword in female_keywords):
                gender_filter = "Women"
                logger.info(f"[GENDER FILTER] Detected FEMALE request, filtering for Women products")
            elif any(keyword in query_lower for keyword in male_keywords):
                gender_filter = "Men"
                logger.info(f"[GENDER FILTER] Detected MALE request, filtering for Men products")
            
            # Apply gender filter if detected
            if gender_filter:
                original_count = len(retrieved_docs)
                retrieved_docs = [
                    doc for doc in retrieved_docs 
                    if gender_filter in doc.page_content or f"cho {gender_filter}" in doc.page_content
                ]
                logger.info(f"[GENDER FILTER] Filtered from {original_count} to {len(retrieved_docs)} documents for {gender_filter}")
                
                # If no documents match gender, return appropriate message
                if not retrieved_docs:
                    gender_vn = "nữ" if gender_filter == "Women" else "nam"
                    logger.warning(f"No {gender_filter} products found after filtering")
                    return self.format_polite_response(
                        f"Xin lỗi Quý khách, hiện tại tôi không tìm thấy sản phẩm phù hợp cho {gender_vn} trong hệ thống. "
                        f"Quý khách vui lòng thử tìm kiếm với từ khóa khác hoặc liên hệ bộ phận hỗ trợ để được tư vấn chi tiết hơn. Trân trọng."
                    )
            
            for i, doc in enumerate(retrieved_docs):
                logger.info(f"Document {i+1} content preview: {doc.page_content[:100]}...")
            
            # Execute chain
            logger.info("Executing retrieval chain")
            response = retrieval_chain.invoke({"input": query})
            logger.info(f"Retrieved response: {response}")
            
            # Kiểm tra và đảm bảo câu trả lời hợp lý
            answer = response.get("answer", "")
            
            # Nếu câu trả lời trống hoặc không hợp lệ, tạo câu trả lời dựa trên tài liệu
            if not answer or answer.startswith("{'error':") or "{" in answer or "}" in answer or "```" in answer:
                logger.warning(f"Received invalid answer from LLM: {answer}")
                
                # Tạo câu trả lời thay thế dựa trên tài liệu tìm được
                if retrieved_docs:
                    answer = self.generate_fallback_answer(query, retrieved_docs)
                else:
                    answer = "Xin lỗi quý khách, tôi không tìm thấy thông tin phù hợp cho yêu cầu của quý khách. Quý khách vui lòng mô tả chi tiết hơn để tôi có thể hỗ trợ tốt hơn."
            
            # Lọc bỏ các ký tự không mong muốn trong câu trả lời
            answer = answer.replace("{'error':", "").replace("'}", "").strip()
            
            # Kiểm tra xem câu trả lời có ý nghĩa không
            if len(answer.split()) < 3:  # Nếu câu trả lời quá ngắn
                answer = "Xin lỗi quý khách, tôi không thể tạo câu trả lời phù hợp cho yêu cầu này. Quý khách vui lòng cho biết cụ thể hơn về sản phẩm đang tìm kiếm."
            
            # Thêm phần kết thúc lịch sự vào câu trả lời
            formatted_answer = self.format_polite_response(answer)
            
            # PHÂN TÍCH THÔNG MINH: Quyết định có nên thêm PRODUCT_IDS hay không
            # Sử dụng nhiều tín hiệu để tránh false positives/negatives
            
            should_add_product_ids = self._should_include_product_ids(
                answer=answer,
                retrieved_docs=retrieved_docs,
                query=query
            )
            
            if should_add_product_ids:
                product_ids = []
                for doc in retrieved_docs:
                    if hasattr(doc, 'metadata') and 'product_id' in doc.metadata:
                        product_ids.append(str(doc.metadata['product_id']))
                
                # Append product IDs vào cuối (để frontend parse)
                if product_ids:
                    # Lấy tối đa 5 product IDs
                    product_ids_str = ",".join(product_ids[:5])
                    formatted_answer += f"\n\n[PRODUCT_IDS: {product_ids_str}]"
                    logger.info(f"[VECTOR SEARCH] Added product IDs: {product_ids_str}")
            else:
                logger.info(f"[VECTOR SEARCH] Skipped adding product IDs - analysis determined response is negative or not product-focused")
            
            return formatted_answer
        except Exception as e:
            logger.error(f"Error processing query: {str(e)}")
            logger.error(traceback.format_exc())
            return self.format_polite_response("Xin lỗi quý khách, tôi gặp sự cố khi xử lý câu hỏi. Quý khách vui lòng thử lại sau hoặc liên hệ bộ phận hỗ trợ của NTV Store.")
            
    def format_polite_response(self, core_answer: str) -> str:
        """Thêm phần kết thúc lịch sự vào câu trả lời"""
        # Loại bỏ các kết thúc lịch sự có thể đã có sẵn trong câu trả lời
        endings = [
            "Quý khách cần tư vấn thêm về sản phẩm nào không ạ?",
            "Quý khách có cần tôi tư vấn thêm không ạ?",
            "Quý khách có câu hỏi gì thêm không ạ?",
            "Quý khách cần hỗ trợ gì thêm không ạ?",
            "Rất mong được phục vụ quý khách."
        ]
        
        for ending in endings:
            if core_answer.endswith(ending):
                # Câu trả lời đã có kết thúc lịch sự
                return core_answer
        
        # Thêm phần kết thúc lịch sự ngẫu nhiên
        polite_endings = [
            "Quý khách cần tư vấn thêm về sản phẩm nào không ạ?",
            "NTV Store rất hân hạnh được phục vụ quý khách. Quý khách cần hỗ trợ gì thêm không ạ?",
            "Quý khách có nhu cầu tư vấn thêm về sản phẩm nào khác không ạ?",
            "Rất mong được phục vụ quý khách. Quý khách cần hỗ trợ gì thêm không ạ?",
            "Nếu quý khách có bất kỳ câu hỏi nào khác, đừng ngần ngại hỏi tôi nhé!"
        ]
        
        # Kiểm tra nếu câu trả lời đã khá dài, sử dụng kết thúc ngắn gọn hơn
        if len(core_answer) > 300:
            short_endings = ["Rất hân hạnh được phục vụ quý khách!", "Cảm ơn quý khách đã quan tâm đến sản phẩm của NTV Store!"]
            ending = random.choice(short_endings)
        else:
            ending = random.choice(polite_endings)
            
        # Đảm bảo có khoảng cách giữa nội dung và kết thúc
        if not core_answer.endswith("\n\n"):
            if core_answer.endswith("\n"):
                core_answer += "\n"
            else:
                core_answer += "\n\n"
                
        return f"{core_answer}{ending}"
    
    def handle_special_queries(self, query: str, sql_conn):
        """Xử lý các câu hỏi đặc biệt cần truy vấn thông tin chính xác"""
        query_lower = query.lower()
        
        # ƯU TIÊN 0: XỬ LÝ CÂU HỎI PHỦ ĐỊNH/TIÊU CỰC (Negative/Tricky Questions)
        # Ví dụ: "Áo này không đẹp phải không?", "Shop có lừa đảo không?", "Hàng giả phải không?"
        # QUAN TRỌNG: Phải xử lý TRƯỚC khi check product query để tránh trả về sản phẩm
        negative_patterns = [
            # Câu hỏi tiêu cực về cửa hàng
            ("lừa đảo", "Kính chào Quý khách, NTV Store là cửa hàng uy tín với chính sách bảo hành, đổi trả rõ ràng và minh bạch. Chúng tôi cam kết mang đến sản phẩm chất lượng và dịch vụ tốt nhất cho khách hàng. Quý khách có thể yên tâm mua sắm. Quý khách đang quan tâm đến sản phẩm nào để tôi có thể tư vấn chi tiết ạ? Trân trọng."),
            ("hàng giả", "Kính chào Quý khách, NTV Store cam kết 100% hàng chính hãng với đầy đủ tem mác, giấy tờ xuất xứ. Chúng tôi có chính sách đổi trả nếu phát hiện hàng không đúng cam kết. Quý khách hoàn toàn yên tâm về chất lượng sản phẩm. Quý khách quan tâm đến sản phẩm nào ạ? Trân trọng."),
            ("hàng fake", "Kính chào Quý khách, tất cả sản phẩm tại NTV Store đều là hàng chính hãng, có nguồn gốc xuất xứ rõ ràng. Chúng tôi cam kết hoàn tiền 100% nếu phát hiện hàng không chính hãng. Quý khách có thể yên tâm mua sắm. Quý khách đang tìm kiếm sản phẩm gì ạ? Trân trọng."),
            ("chất lượng kém", "Kính chào Quý khách, NTV Store luôn đặt chất lượng sản phẩm lên hàng đầu. Chúng tôi có quy trình kiểm tra nghiêm ngặt và chính sách đổi trả linh hoạt. Quý khách có thể chia sẻ cụ thể về sản phẩm nào để tôi tư vấn chi tiết hơn không ạ? Trân trọng."),
            ("đắt quá", "Kính chào Quý khách, giá sản phẩm tại NTV Store phản ánh chất lượng và dịch vụ chúng tôi mang lại. Chúng tôi cũng thường xuyên có các chương trình khuyến mãi hấp dẫn. Quý khách đang quan tâm đến sản phẩm nào để tôi có thể tư vấn về giá và ưu đãi hiện tại ạ? Trân trọng."),
            ("bán đắt", "Kính chào Quý khách, NTV Store cam kết giá cả cạnh tranh với chất lượng sản phẩm tương xứng. Chúng tôi có nhiều mức giá phù hợp với nhu cầu khác nhau. Quý khách đang tìm kiếm loại sản phẩm nào để tôi có thể tư vấn chi tiết ạ? Trân trọng."),
            ("rẻ hơn chỗ khác", "Kính chào Quý khách, NTV Store cam kết giá cả hợp lý với chất lượng sản phẩm và dịch vụ chăm sóc khách hàng tốt nhất. Quý khách đang quan tâm đến sản phẩm cụ thể nào để tôi có thể tư vấn về giá và chất lượng ạ? Trân trọng."),
            # Câu hỏi phủ định về sản phẩm
            ("không đẹp phải không", "Kính chào Quý khách, mỗi sản phẩm đều có vẻ đẹp riêng và phù hợp với từng phong cách khác nhau. Quý khách có thể cho tôi biết rõ hơn về sở thích của Quý khách để tôi tư vấn những sản phẩm phù hợp hơn không ạ? Trân trọng."),
            ("không phù hợp", "Kính chào Quý khách, để tư vấn chính xác hơn, Quý khách có thể chia sẻ thêm về phong cách yêu thích, dịp sử dụng hoặc ngân sách của Quý khách không ạ? Chúng tôi sẽ tìm những sản phẩm phù hợp nhất. Trân trọng."),
            ("không thích", "Kính chào Quý khách, cảm ơn Quý khách đã chia sẻ. Quý khách có thể cho tôi biết thêm về phong cách hoặc loại sản phẩm Quý khách yêu thích để tôi gợi ý những lựa chọn khác phù hợp hơn không ạ? Trân trọng."),
            # Câu hỏi về tồn kho - chỉ xử lý nếu KHÔNG có tên sản phẩm cụ thể
            ("không có", "Kính chào Quý khách, để tôi kiểm tra xem cửa hàng có sản phẩm Quý khách đang tìm không. Quý khách vui lòng cho tôi biết cụ thể Quý khách đang tìm kiếm sản phẩm gì ạ? Trân trọng."),
            ("không bán", "Kính chào Quý khách, NTV Store có đa dạng các sản phẩm thời trang. Quý khách vui lòng cho tôi biết cụ thể Quý khách đang tìm kiếm sản phẩm nào để tôi có thể kiểm tra và tư vấn chính xác nhất ạ? Trân trọng.")
        ]
        
        # Kiểm tra các pattern tiêu cực TRƯỚC
        for pattern, response in negative_patterns:
            if pattern in query_lower:
                return response
        
        # XỬ LÝ CÂU HỎI MƠ HỒ (Vague Questions)
        # Ví dụ: "Cái này bao nhiêu?", "Cái kia có màu gì?", "Cái đó đẹp không?"
        vague_patterns = ["cái này", "cái kia", "cái đó", "cái nọ", "thằng này", "thằng kia", "món này", "món kia"]
        if any(pattern in query_lower for pattern in vague_patterns):
            return "Kính chào Quý khách, để tôi có thể tư vấn chính xác, Quý khách vui lòng cho tôi biết cụ thể tên sản phẩm hoặc loại sản phẩm Quý khách đang quan tâm ạ? Ví dụ: áo sơ mi, quần jean, giày thể thao... Trân trọng."
        
        # XỬ LÝ CÂU HỎI SO SÁNH KHÔNG ĐẦY ĐỦ
        # Ví dụ: "Cái nào đẹp hơn?", "Loại nào tốt hơn?"
        comparison_patterns = ["nào đẹp hơn", "nào tốt hơn", "nào rẻ hơn", "nào đắt hơn", "nào phù hợp hơn", "cái nào tốt", "cái nào đẹp"]
        if any(pattern in query_lower for pattern in comparison_patterns):
            # Kiểm tra xem có đề cập đến sản phẩm cụ thể không
            product_mentioned = any(term in query_lower for term in ["áo", "quần", "giày", "váy", "đầm", "túi", "kính", "đồng hồ"])
            if not product_mentioned:
                return "Kính chào Quý khách, để so sánh và tư vấn chính xác, Quý khách vui lòng cho tôi biết Quý khách đang so sánh giữa những loại sản phẩm nào ạ? Ví dụ: áo sơ mi và áo thun, giày thể thao và giày tây... Trân trọng."
        
        # ƯU TIÊN 0.5: XỬ LÝ CÂU HỎI KẾT HỢP - TƯ VẤN SIZE + TÌM SẢN PHẨM
        # Ví dụ: "Tôi là nam 29 tuổi cao 1m65 nặng 65 kg size gì, có áo sơ mi nào không"
        # Hoặc: "Tôi cao 1m70 nặng 60kg size gì, có quần jean nào không"
        combined_result = self.handle_combined_size_and_product_query(query, sql_conn)
        if combined_result:
            return combined_result
        
        # ƯU TIÊN 1: XỬ LÝ CÂU HỎI VỀ SIZE - TƯ VẤN SIZE NAM NỮ
        # CHỈ xử lý nếu là câu hỏi TƯ VẤN size, KHÔNG phải tìm sản phẩm với size cụ thể
        # Ví dụ TƯ VẤN: "tôi 1m70 60kg size gì", "size nào phù hợp", "bảng size áo"
        # Ví dụ TÌM SẢN PHẨM: "tôi muốn mua áo size XL", "tìm giày size 42"
        
        # Kiểm tra xem có phải câu hỏi MUA SẢN PHẨM không
        is_buying_query = any(term in query_lower for term in ["mua", "tìm", "có bán", "bán", "shop có", "cửa hàng có", "tìm kiếm"])
        
        # Chỉ trigger size advisory nếu KHÔNG phải câu mua hàng
        if not is_buying_query:
            size_advisory_patterns = [
                "tôi", "mình", "em", "anh", "chị", "nên mặc", "phù hợp", 
                "bảng size", "size nào", "size gì", "cỡ nào", "cỡ gì"
            ]
            has_size_keyword = any(term in query_lower for term in ["size", "kích cỡ", "kích thước", "số đo"])
            is_size_advisory = has_size_keyword and any(pattern in query_lower for pattern in size_advisory_patterns)
            
            if is_size_advisory:
                return self.handle_size_query(query, sql_conn)
        
        # ƯU TIÊN 2: XỬ LÝ CÂU HỎI "CÓ BÁN X KHÔNG" - QUAN TRỌNG CHO DEMO!
        # Danh sách từ khóa sản phẩm tiếng Việt (sắp xếp từ dài đến ngắn để match chính xác hơn)
        product_keywords = [
            "áo sơ mi", "áo khoác", "áo thun", "áo polo", "áo len", "áo vest",
            "quần jean", "quần jeans", "quần tây", "quần short", "quần kaki", 
            "giày thể thao", "giày cao gót", "chân váy", "váy ngắn", "váy dài",
            "túi xách", "túi đeo chéo", "mắt kính", "kính râm",
            "mũ lưỡi trai", "thắt lưng", "dây chuyền", "bông tai",
            "sơ mi", "váy", "đầm", "quần", "giày", "dép", "sandal", "boot",
            "túi", "balo", "ví", "kính", "mũ", "nón", "dây nịt", "khăn",
            "trang sức", "nhẫn", "vòng", "đồng hồ", "phụ kiện", "áo"
        ]
        
        # Mapping từ khóa tiếng Việt sang tiếng Anh để tìm kiếm linh hoạt hơn
        product_keyword_translation = {
            "ví": ["wallet", "purse", "handbag", "clutch"],
            "túi": ["bag", "handbag", "purse", "tote"],
            "túi xách": ["handbag", "bag", "purse", "tote"],
            "áo sơ mi": ["shirt", "blouse"],
            "sơ mi": ["shirt", "blouse"],
            "quần jean": ["jeans", "denim"],
            "quần jeans": ["jeans", "denim"],
            "giày": ["shoe", "sneaker", "boot"],
            "giày thể thao": ["sneaker", "sport shoe", "athletic shoe"],
            "váy": ["dress", "skirt"],
            "đầm": ["dress"],
            "kính": ["glasses", "sunglasses", "eyewear"],
            "mắt kính": ["glasses", "sunglasses", "eyewear"],
            "mũ": ["hat", "cap"],
            "thắt lưng": ["belt"],
            "dây chuyền": ["necklace", "chain"],
            "nhẫn": ["ring"],
            "đồng hồ": ["watch", "timepiece"]
        }
        
        # Check xem có từ khóa sản phẩm không
        has_product_keyword = any(keyword in query_lower for keyword in product_keywords)
        
        # PHÁT HIỆN CÁC THUỘC TÍNH (để check trigger)
        # Giới tính
        is_male = any(term in query_lower for term in ["nam", "men", "man", "đàn ông", "chồng", "bạn trai", "anh", "con trai", "cho nam"])
        is_female = any(term in query_lower for term in ["nữ", "women", "woman", "phụ nữ", "vợ", "bạn gái", "chị", "em gái", "con gái", "cho nữ", "girl"])
        
        # Màu sắc
        color_keywords = {
            "trắng": ["trắng", "white", "màu trắng"],
            "đen": ["đen", "black", "màu đen"],
            "đỏ": ["đỏ", "red", "màu đỏ"],
            "xanh": ["xanh", "blue", "green", "xanh dương", "xanh lá", "màu xanh"],
            "vàng": ["vàng", "yellow", "màu vàng"],
            "hồng": ["hồng", "pink", "màu hồng"],
            "tím": ["tím", "purple", "violet", "màu tím"],
            "cam": ["cam", "orange", "màu cam"],
            "nâu": ["nâu", "brown", "màu nâu"],
            "xám": ["xám", "ghi", "gray", "grey", "màu xám"],
            "be": ["be", "kem", "cream", "beige", "màu be"]
        }
        
        detected_color = None
        for main_color, variations in color_keywords.items():
            if any(color_term in query_lower for color_term in variations):
                detected_color = main_color
                break
        
        # Size cụ thể
        import re
        size_pattern = r'size\s*([SMLX]{1,3}|[0-9]{2})'
        size_match = re.search(size_pattern, query_lower)
        detected_size = size_match.group(1).upper() if size_match else None
        
        # Mở rộng trigger để bắt nhiều dạng câu hỏi hơn
        is_product_query = (
            any(term in query_lower for term in ["có bán", "bán", "shop có", "cửa hàng có", "mua", "tìm", "tìm kiếm"]) or
            ("có" in query_lower and "không" in query_lower and not any(neg_p in query_lower for neg_p, _ in negative_patterns)) or  # "có X không"
            any(term in query_lower for term in ["nào", "nào đẹp", "nào tốt", "gì đẹp"]) or
            # THÊM: Nếu có tên sản phẩm + thuộc tính (màu/size/giới tính) → coi như tìm sản phẩm
            (has_product_keyword and (detected_color or detected_size or is_male or is_female))
        )
        
        if is_product_query:
            
            # Tìm từ khóa sản phẩm trong câu hỏi (từ dài đến ngắn để ưu tiên match chính xác)
            found_products = []
            for keyword in product_keywords:
                if keyword in query_lower and keyword not in ' '.join(found_products):
                    found_products.append(keyword)
            
            if found_products and sql_conn:
                try:
                    logger.info(f"[SQL SEARCH] Searching for Vietnamese keywords: {found_products}")
                    cursor = sql_conn.cursor(as_dict=True)
                    all_results = []
                    
                    # Tìm kiếm cho mỗi từ khóa TIẾNG VIỆT trong cột TenHangHoa_vi
                    for product_term in found_products:
                        # Tách các từ trong product_term để tìm linh hoạt hơn
                        # VD: "áo sơ mi nam" → tìm sản phẩm có cả "áo" + "sơ mi" + "nam"
                        words = product_term.split()
                        
                        # Lấy từ khóa tiếng Anh tương ứng (nếu có)
                        english_keywords = product_keyword_translation.get(product_term, [])
                        
                        # Build flexible WHERE clause
                        if len(words) > 1:
                            # Multi-word: tìm sản phẩm có TẤT CẢ các từ (AND)
                            word_conditions = []
                            for word in words:
                                word_conditions.append(f"(TenHangHoa_vi LIKE N'%{word}%' OR TenHangHoa LIKE N'%{word}%' OR MoTa LIKE N'%{word}%')")
                            where_clause = "(" + " AND ".join(word_conditions) + ")"
                            
                            # Nếu có từ khóa tiếng Anh, thêm vào như một lựa chọn (OR)
                            if english_keywords:
                                eng_conditions = []
                                for eng_keyword in english_keywords:
                                    eng_conditions.append(f"(TenHangHoa LIKE N'%{eng_keyword}%' OR MoTa LIKE N'%{eng_keyword}%')")
                                where_clause = f"({where_clause} OR ({' OR '.join(eng_conditions)}))"
                        else:
                            # Single word: tìm từ đó HOẶC từ khóa tiếng Anh (OR)
                            conditions = [
                                f"TenHangHoa_vi LIKE N'%{product_term}%'",
                                f"TenHangHoa LIKE N'%{product_term}%'",
                                f"MoTa LIKE N'%{product_term}%'"
                            ]
                            
                            # Thêm từ khóa tiếng Anh
                            for eng_keyword in english_keywords:
                                conditions.append(f"TenHangHoa LIKE N'%{eng_keyword}%'")
                                conditions.append(f"MoTa LIKE N'%{eng_keyword}%'")
                            
                            where_clause = "(" + " OR ".join(conditions) + ")"
                        
                        logger.info(f"[SQL SEARCH] Searching for '{product_term}' with English keywords: {english_keywords}")
                        
                        # THÊM CÁC FILTER VÀO WHERE CLAUSE
                        additional_filters = ""
                        
                        # 1. FILTER GIỚI TÍNH - LỌC BỎ GIỚI TÍNH ĐỐI LẬP
                        # Quan trọng: Phải LỌC BỎ giới tính không mong muốn, không chỉ thêm từ khóa
                        if is_male and not is_female:
                            # Nếu hỏi về NAM → Loại bỏ TẤT CẢ sản phẩm có từ khóa NỮ
                            logger.info(f"[GENDER FILTER] Filtering for MALE products - Excluding FEMALE keywords")
                            additional_filters += """
                                AND TenHangHoa NOT LIKE N'%women%'
                                AND TenHangHoa NOT LIKE N'%woman%'
                                AND TenHangHoa NOT LIKE N'%girl%'
                                AND TenHangHoa NOT LIKE N'%female%'
                                AND TenHangHoa_vi NOT LIKE N'%nữ%'
                                AND TenHangHoa_vi NOT LIKE N'%gái%'
                                AND MoTa NOT LIKE N'%women%'
                                AND MoTa NOT LIKE N'%woman%'
                                AND MoTa NOT LIKE N'%girl%'
                                AND MoTa NOT LIKE N'%nữ%'
                            """
                        elif is_female and not is_male:
                            # Nếu hỏi về NỮ → Loại bỏ TẤT CẢ sản phẩm có từ khóa NAM
                            logger.info(f"[GENDER FILTER] Filtering for FEMALE products - Excluding MALE keywords")
                            additional_filters += """
                                AND TenHangHoa NOT LIKE N'%men%'
                                AND TenHangHoa NOT LIKE N'%man%'
                                AND TenHangHoa NOT LIKE N'%boy%'
                                AND TenHangHoa NOT LIKE N'%male%'
                                AND TenHangHoa_vi NOT LIKE N'%nam%'
                                AND TenHangHoa_vi NOT LIKE N'%trai%'
                                AND MoTa NOT LIKE N'%men%'
                                AND MoTa NOT LIKE N'%man%'
                                AND MoTa NOT LIKE N'%boy%'
                                AND MoTa NOT LIKE N'%nam%'
                            """
                        
                        # 2. FILTER MÀU SẮC
                        if detected_color:
                            color_variations = color_keywords[detected_color]
                            color_conditions = []
                            for color_term in color_variations:
                                color_conditions.append(f"TenHangHoa LIKE N'%{color_term}%' OR TenHangHoa_vi LIKE N'%{color_term}%' OR MoTa LIKE N'%{color_term}%'")
                            additional_filters += f" AND ({' OR '.join(color_conditions)})"
                            logger.info(f"[COLOR FILTER] Filtering for color: {detected_color}")
                        
                        # 3. FILTER SIZE CỤ THỂ
                        if detected_size:
                            additional_filters += f" AND (TenHangHoa LIKE N'%{detected_size}%' OR TenHangHoa_vi LIKE N'%{detected_size}%' OR MoTa LIKE N'%{detected_size}%')"
                            logger.info(f"[SIZE FILTER] Filtering for size: {detected_size}")
                        
                        search_query = f"""
                            SELECT TOP 5 
                                id,
                                TenHangHoa,
                                TenHangHoa_vi,
                                GiaBan,
                                DonViTinh,
                                MoTa
                            FROM 
                                dbo.HangHoa 
                            WHERE 
                                Active = 1 
                                AND {where_clause}
                                {additional_filters}
                            ORDER BY 
                                CASE 
                                    WHEN TenHangHoa_vi LIKE N'%{product_term}%' THEN 1
                                    WHEN TenHangHoa LIKE N'%{product_term}%' THEN 2
                                    ELSE 3
                                END,
                                GiaBan ASC
                        """
                        
                        cursor.execute(search_query)
                        products = cursor.fetchall()
                        
                        if products:
                            all_results.extend(products[:3])  # Lấy tối đa 3 sản phẩm mỗi loại
                            break  # Tìm thấy rồi thì dừng, không cần tìm từ khóa ngắn hơn
                    
                    if all_results:
                        # Tìm thấy sản phẩm - TRẢ LỜI CÓ!
                        product_list = []
                        product_ids = []
                        seen_names = set()
                        
                        for p in all_results[:5]:  # Chỉ hiển thị 5 sản phẩm
                            # Ưu tiên hiển thị tên tiếng Việt nếu có
                            display_name = p.get('TenHangHoa_vi') or p['TenHangHoa']
                            if display_name not in seen_names:
                                product_list.append(f"- {display_name}: {p['GiaBan']:,.0f} VNĐ")
                                # Lấy product_id (cột 'id')
                                if 'id' in p:
                                    product_ids.append(str(p['id']))
                                seen_names.add(display_name)
                        
                        product_display = "\n".join(product_list)
                        main_product = found_products[0]
                        
                        # Thêm product_id vào cuối câu trả lời (format: [PRODUCT_IDS: id1,id2,id3])
                        product_ids_str = ",".join(product_ids) if product_ids else ""
                        
                        logger.info(f"[SQL SEARCH] Found {len(all_results)} products with IDs: {product_ids_str}")
                        
                        response = f"""Kính chào Quý khách,

Vâng ạ, cửa hàng chúng tôi có bán {main_product}. Dưới đây là một số sản phẩm {main_product} đang có sẵn tại NTV Store:

{product_display}

Chúng tôi còn nhiều mẫu {main_product} khác với đa dạng kiểu dáng, màu sắc và kích cỡ. Quý khách có thể cho chúng tôi biết thêm về sở thích để được tư vấn chi tiết hơn không ạ?

Trân trọng,
NTV Store"""
                        
                        # Thêm product_ids vào cuối (ẩn cho người dùng, nhưng frontend có thể parse)
                        if product_ids_str:
                            response += f"\n\n[PRODUCT_IDS: {product_ids_str}]"
                        
                        return response
                    else:
                        logger.info(f"[SQL SEARCH] No products found with gender filter for: {found_products}")
                        
                        # RETRY: Nếu không tìm thấy với gender filter, thử tìm KHÔNG có gender filter
                        # Nhưng vẫn ưu tiên sản phẩm đúng giới tính (nếu có)
                        if (is_male and not is_female) or (is_female and not is_male):
                            logger.info(f"[SQL SEARCH] Retrying WITHOUT gender filter (but will prioritize correct gender)...")
                            
                            # Tạo lại query KHÔNG có gender filter
                            retry_query = f"""
                                SELECT TOP 5 
                                    id,
                                    TenHangHoa,
                                    TenHangHoa_vi,
                                    GiaBan,
                                    DonViTinh,
                                    MoTa
                                FROM 
                                    dbo.HangHoa 
                                WHERE 
                                    Active = 1 
                                    AND {where_clause}
                                ORDER BY
                                    CASE 
                                        WHEN TenHangHoa_vi LIKE N'%{found_products[0]}%' THEN 1
                                        WHEN TenHangHoa LIKE N'%{found_products[0]}%' THEN 2
                                        ELSE 3
                                    END,
                                    GiaBan ASC
                            """
                            
                            cursor.execute(retry_query)
                            retry_results = cursor.fetchall()
                            
                            if retry_results:
                                logger.info(f"[SQL SEARCH] Found {len(retry_results)} products WITHOUT gender filter")
                                
                                # LỌC KẾT QUẢ: Ưu tiên sản phẩm đúng giới tính, loại bỏ sản phẩm sai giới tính
                                filtered_results = []
                                for row in retry_results:
                                    ten_hang = (row.get('TenHangHoa') or '').lower()
                                    ten_hang_vi = (row.get('TenHangHoa_vi') or '').lower()
                                    mo_ta = (row.get('MoTa') or '').lower()
                                    
                                    # Kiểm tra xem có từ khóa giới tính SAI không
                                    has_wrong_gender = False
                                    if is_female:
                                        # Hỏi về NỮ → Loại bỏ nếu có từ khóa NAM
                                        wrong_keywords = ['men', 'man', 'boy', 'male', 'nam', 'trai']
                                        has_wrong_gender = any(kw in ten_hang or kw in ten_hang_vi or kw in mo_ta for kw in wrong_keywords)
                                    elif is_male:
                                        # Hỏi về NAM → Loại bỏ nếu có từ khóa NỮ
                                        wrong_keywords = ['women', 'woman', 'girl', 'female', 'nữ', 'gái']
                                        has_wrong_gender = any(kw in ten_hang or kw in ten_hang_vi or kw in mo_ta for kw in wrong_keywords)
                                    
                                    # Chỉ thêm nếu KHÔNG có từ khóa giới tính sai
                                    if not has_wrong_gender:
                                        filtered_results.append(row)
                                
                                if filtered_results:
                                    logger.info(f"[SQL SEARCH] After filtering, found {len(filtered_results)} products with correct gender")
                                    
                                    # Tạo response
                                    gender_note = "nữ" if is_female else "nam"
                                    response = f"Kính chào Quý khách, chúng tôi có các sản phẩm {found_products[0]} sau đây:\n\n"
                                    
                                    product_ids = []
                                    for p in filtered_results[:5]:
                                        display_name = p.get('TenHangHoa_vi') or p.get('TenHangHoa')
                                        product_ids.append(str(p.get('id')))
                                        response += f"• {display_name}\n"
                                        response += f"  Giá: {p.get('GiaBan', 0):,.0f} VNĐ/{p.get('DonViTinh', '')}\n\n"
                                    
                                    response += f"Quý khách có thể cho tôi biết thêm về sở thích để tôi tư vấn chi tiết hơn ạ.\n\nTrân trọng,\nNTV Store"
                                    
                                    product_ids_str = ",".join(product_ids)
                                    if product_ids_str:
                                        response += f"\n\n[PRODUCT_IDS: {product_ids_str}]"
                                    
                                    return response
                                else:
                                    logger.info(f"[SQL SEARCH] After filtering, no products with correct gender found")
                        # Không tìm thấy → Để vector search xử lý hoặc trả về "không tìm thấy"
                    
                except Exception as e:
                    logger.error(f"[SQL SEARCH] Error searching products: {str(e)}")
                    logger.error(traceback.format_exc())
                    # Nếu SQL lỗi, để vector search xử lý
                    return None
        
        # Kiểm tra nếu query là về đồng hồ
        if "đồng hồ" in query_lower:
            return self.handle_watch_query(query, sql_conn)
            
        # Câu hỏi về số lượng sản phẩm
        if any(term in query_lower for term in ["có bao nhiêu sản phẩm", "số lượng sản phẩm", "tổng số sản phẩm", "có mấy sản phẩm"]):
            try:
                if self.mongo_db:
                    collection = self.mongo_db["product_embeddings"]
                    product_count = collection.count_documents({})
                    return f"Hiện tại cửa hàng có tổng cộng {product_count:,} sản phẩm các loại."
                elif sql_conn:
                    cursor = sql_conn.cursor()
                    cursor.execute("SELECT COUNT(*) FROM dbo.HangHoa WHERE Active = 1")
                    product_count = cursor.fetchone()[0]
                    return f"Hiện tại cửa hàng có tổng cộng {product_count:,} sản phẩm các loại."
            except Exception as e:
                logger.error(f"Error counting products: {str(e)}")
        
        # Câu hỏi về giá sản phẩm rẻ nhất/đắt nhất
        if any(term in query_lower for term in ["sản phẩm rẻ nhất", "giá rẻ nhất", "sản phẩm đắt nhất", "giá đắt nhất"]):
            try:
                if sql_conn:
                    cursor = sql_conn.cursor(as_dict=True)
                    order_type = "ASC" if "rẻ nhất" in query_lower else "DESC"
                    cursor.execute(f"""
                        SELECT TOP 3 
                            TenHangHoa, 
                            GiaBan,
                            DonViTinh
                        FROM 
                            dbo.HangHoa 
                        WHERE 
                            Active = 1 
                        ORDER BY 
                            GiaBan {order_type}
                    """)
                    products = cursor.fetchall()
                    
                    if not products:
                        return None
                        
                    product_list = "\n".join([f"- {p['TenHangHoa']}: {p['GiaBan']:,} VNĐ/{p['DonViTinh']}" for p in products])
                    price_type = "rẻ nhất" if "rẻ nhất" in query_lower else "đắt nhất"
                    
                    return f"Dưới đây là một số sản phẩm có giá {price_type} trong cửa hàng:\n\n{product_list}"
            except Exception as e:
                logger.error(f"Error finding products by price: {str(e)}")
                
        return None
        
    def handle_size_query(self, query: str, sql_conn):
        """Xử lý câu hỏi về size/kích cỡ - TRẢ VỀ SIZE CỤ THỂ nếu có thông tin"""
        query_lower = query.lower()
        
        # TRÍCH XUẤT chiều cao và cân nặng từ câu hỏi
        import re
        
        # Tìm chiều cao - nhiều format khác nhau
        height = None
        
        # Format 1: 1m78, 1m60, 1m65
        height_match1 = re.search(r'(\d)m(\d{2})', query_lower)
        if height_match1:
            height = float(f"{height_match1.group(1)}.{height_match1.group(2)}")
        
        # Format 2: 1.78m, 1.65m
        if not height:
            height_match2 = re.search(r'(\d)[.,](\d+)\s*m', query_lower)
            if height_match2:
                height = float(f"{height_match2.group(1)}.{height_match2.group(2)}")
        
        # Format 3: 178cm, 165cm
        if not height:
            height_match3 = re.search(r'(\d{3})\s*cm', query_lower)
            if height_match3:
                height = float(height_match3.group(1)) / 100
        
        # Format 4: cao 1.78, cao 1.65
        if not height:
            height_match4 = re.search(r'cao\s+(\d)[.,](\d+)', query_lower)
            if height_match4:
                height = float(f"{height_match4.group(1)}.{height_match4.group(2)}")
        
        # Tìm cân nặng (VD: 80kg, 80 kg, nặng 80kg)
        weight_match = re.search(r'(\d+)\s*kg', query_lower)
        weight = None
        if weight_match:
            weight = int(weight_match.group(1))
        
        # Xác định giới tính (ưu tiên từ rõ ràng trước)
        is_female = any(term in query_lower for term in ["nữ", "women", "woman", "phụ nữ", "vợ", "bạn gái", "chị", "em gái", "con gái"])
        is_male = any(term in query_lower for term in ["nam", "men", "man", "đàn ông", "chồng", "bạn trai", "anh", "con trai"]) and not is_female
        
        # Xác định loại sản phẩm
        product_type = None
        if any(term in query_lower for term in ["áo", "shirt", "t-shirt", "top", "jacket", "áo khoác", "áo thun", "áo sơ mi"]):
            product_type = "áo"
        elif any(term in query_lower for term in ["quần", "pants", "jeans", "trouser", "quần jean", "quần tây", "quần short"]):
            product_type = "quần"
        elif any(term in query_lower for term in ["giày", "shoe", "sneaker", "giày thể thao", "giày cao gót"]):
            product_type = "giày"
        elif any(term in query_lower for term in ["váy", "đầm", "dress", "skirt"]):
            product_type = "váy"
        
        # XỬ LÝ CÂU HỎI ĐẶC BIỆT VỀ SIZE
        # 1. Hỏi về size cho người khác (vợ, chồng, bạn gái, bạn trai...)
        if any(term in query_lower for term in ["vợ tôi", "chồng tôi", "bạn gái", "bạn trai", "mẹ tôi", "bố tôi", "con tôi"]):
            if not height or not weight:
                return self.format_polite_response(
                    "Để tư vấn size chính xác cho người thân của quý khách, tôi cần biết thêm thông tin:\n"
                    "- Chiều cao (ví dụ: 1m65, 170cm)\n"
                    "- Cân nặng (ví dụ: 55kg, 60kg)\n"
                    "- Giới tính (nam/nữ)\n"
                    "- Loại sản phẩm (áo/quần/giày/váy...)\n\n"
                    "Ví dụ: 'Vợ tôi cao 1m60, nặng 50kg, size áo nào phù hợp?'\n\n"
                    "Quý khách vui lòng cung cấp thông tin để tôi tư vấn chính xác nhất ạ."
                )
        
        # 2. Hỏi về size trẻ em
        if any(term in query_lower for term in ["trẻ em", "bé", "con", "cháu", "kid", "children"]):
            age_match = re.search(r'(\d+)\s*tuổi', query_lower)
            if age_match:
                age = int(age_match.group(1))
                return self._calculate_kids_size(age, height, weight, product_type)
            else:
                return self.format_polite_response(
                    "Để tư vấn size cho trẻ em, tôi cần biết:\n"
                    "- Tuổi của bé (ví dụ: 5 tuổi, 10 tuổi)\n"
                    "- Chiều cao (nếu có)\n"
                    "- Cân nặng (nếu có)\n\n"
                    "Ví dụ: 'Con tôi 8 tuổi, cao 1m25, nặng 25kg, size áo nào?'\n\n"
                    "Quý khách vui lòng cung cấp thông tin để tôi tư vấn ạ."
                )
        
        # 3. Hỏi về size khi đang mang thai
        if any(term in query_lower for term in ["mang thai", "bầu", "pregnant", "thai"]):
            return self.format_polite_response(
                "Đối với mẹ bầu, NTV Store khuyến nghị:\n\n"
                "**Tháng 1-3:** Có thể mặc size thường (hoặc tăng 1 size nếu muốn thoải mái)\n"
                "**Tháng 4-6:** Nên tăng 1-2 size so với bình thường\n"
                "**Tháng 7-9:** Nên chọn đồ bầu chuyên dụng hoặc tăng 2-3 size\n\n"
                "Lưu ý:\n"
                "- Ưu tiên chất liệu co giãn, thoáng mát\n"
                "- Chọn đồ rộng rãi ở vùng bụng\n"
                "- Có thể điều chỉnh được (dây rút, nút...)\n\n"
                "Quý khách đang ở tháng thứ mấy và cần tư vấn loại sản phẩm nào ạ?"
            )
        
        # 4. Hỏi về size khi béo/gầy bất thường
        if any(term in query_lower for term in ["béo", "mập", "to", "oversize", "plus size"]):
            if not height or not weight:
                return self.format_polite_response(
                    "NTV Store có đa dạng size phù hợp với mọi vóc dáng, bao gồm cả plus size.\n\n"
                    "Để tư vấn chính xác, quý khách vui lòng cho biết:\n"
                    "- Chiều cao (ví dụ: 1m70)\n"
                    "- Cân nặng (ví dụ: 85kg)\n"
                    "- Loại sản phẩm cần tư vấn\n\n"
                    "Chúng tôi sẽ gợi ý size phù hợp nhất và các kiểu dáng tôn dáng cho quý khách."
                )
        
        if any(term in query_lower for term in ["gầy", "nhỏ", "ốm", "slim", "skinny"]):
            if not height or not weight:
                return self.format_polite_response(
                    "NTV Store có các size nhỏ phù hợp với người gầy.\n\n"
                    "Để tư vấn chính xác, quý khách vui lòng cho biết:\n"
                    "- Chiều cao (ví dụ: 1m65)\n"
                    "- Cân nặng (ví dụ: 45kg)\n"
                    "- Loại sản phẩm cần tư vấn\n\n"
                    "Chúng tôi sẽ gợi ý size vừa vặn và kiểu dáng phù hợp nhất."
                )
        
        # NẾU CÓ CHIỀU CAO VÀ CÂN NẶNG → TÍNH SIZE CỤ THỂ
        if height and weight:
            return self._calculate_specific_size(height, weight, is_male, is_female, product_type)
        
        # NẾU KHÔNG CÓ THÔNG TIN → TRẢ VỀ BẢNG SIZE
        # Build response
        response = "Kính chào Quý khách,\n\n"
        
        # Tư vấn size theo giới tính và loại sản phẩm
        if product_type == "áo":
            if is_male:
                response += """Dưới đây là bảng size áo nam chuẩn của NTV Store:

- Size S: Chiều cao 1m60-1m65, Cân nặng 55-60kg, Vòng ngực 86-90cm
- Size M: Chiều cao 1m65-1m70, Cân nặng 60-68kg, Vòng ngực 90-94cm
- Size L: Chiều cao 1m70-1m75, Cân nặng 68-75kg, Vòng ngực 94-98cm
- Size XL: Chiều cao 1m75-1m80, Cân nặng 75-82kg, Vòng ngực 98-104cm
- Size XXL: Chiều cao trên 1m80, Cân nặng trên 82kg, Vòng ngực trên 104cm"""
            elif is_female:
                response += """Dưới đây là bảng size áo nữ chuẩn của NTV Store:

- Size S: Chiều cao 1m50-1m58, Cân nặng 42-50kg, Vòng ngực 78-82cm
- Size M: Chiều cao 1m58-1m62, Cân nặng 50-55kg, Vòng ngực 82-86cm
- Size L: Chiều cao 1m62-1m68, Cân nặng 55-62kg, Vòng ngực 86-90cm
- Size XL: Chiều cao 1m68-1m72, Cân nặng 62-68kg, Vòng ngực 90-96cm"""
            else:
                response += """Dưới đây là bảng size áo chuẩn:

NAM:
- S: Cao 1m60-1m65, Nặng 55-60kg, Ngực 86-90cm
- M: Cao 1m65-1m70, Nặng 60-68kg, Ngực 90-94cm
- L: Cao 1m70-1m75, Nặng 68-75kg, Ngực 94-98cm
- XL: Cao 1m75-1m80, Nặng 75-82kg, Ngực 98-104cm

NỮ:
- S: Cao 1m50-1m58, Nặng 42-50kg, Ngực 78-82cm
- M: Cao 1m58-1m62, Nặng 50-55kg, Ngực 82-86cm
- L: Cao 1m62-1m68, Nặng 55-62kg, Ngực 86-90cm"""
        
        elif product_type == "quần":
            if is_male:
                response += """Dưới đây là bảng size quần nam chuẩn:

- Size 28-29: Vòng eo 70-74cm, Chiều cao 1m60-1m65
- Size 30-31: Vòng eo 76-80cm, Chiều cao 1m65-1m70
- Size 32-33: Vòng eo 82-86cm, Chiều cao 1m70-1m75
- Size 34-35: Vòng eo 88-92cm, Chiều cao 1m75-1m80
- Size 36-38: Vòng eo 94-100cm, Chiều cao trên 1m80"""
            elif is_female:
                response += """Dưới đây là bảng size quần nữ chuẩn:

- Size 25-26: Vòng eo 60-64cm, Vòng mông 86-90cm
- Size 27-28: Vòng eo 66-70cm, Vòng mông 90-94cm
- Size 29-30: Vòng eo 72-76cm, Vòng mông 94-98cm
- Size 31-32: Vòng eo 78-82cm, Vòng mông 98-104cm"""
            else:
                response += """Dưới đây là bảng size quần chuẩn:

NAM (theo vòng eo):
- 28-29: Eo 70-74cm | 30-31: Eo 76-80cm | 32-33: Eo 82-86cm | 34-35: Eo 88-92cm

NỮ (theo vòng eo):
- 25-26: Eo 60-64cm | 27-28: Eo 66-70cm | 29-30: Eo 72-76cm | 31-32: Eo 78-82cm"""
        
        elif product_type == "giày":
            if is_male:
                response += """Dưới đây là bảng size giày nam chuẩn:

- Size 38: Chiều dài bàn chân 24-24.5cm
- Size 39: Chiều dài bàn chân 24.5-25cm
- Size 40: Chiều dài bàn chân 25-25.5cm
- Size 41: Chiều dài bàn chân 25.5-26cm
- Size 42: Chiều dài bàn chân 26-26.5cm
- Size 43: Chiều dài bàn chân 26.5-27cm
- Size 44: Chiều dài bàn chân 27-27.5cm"""
            elif is_female:
                response += """Dưới đây là bảng size giày nữ chuẩn:

- Size 35: Chiều dài bàn chân 22-22.5cm
- Size 36: Chiều dài bàn chân 22.5-23cm
- Size 37: Chiều dài bàn chân 23-23.5cm
- Size 38: Chiều dài bàn chân 23.5-24cm
- Size 39: Chiều dài bàn chân 24-24.5cm
- Size 40: Chiều dài bàn chân 24.5-25cm"""
            else:
                response += """Dưới đây là bảng size giày chuẩn:

NAM: Size 38 (24cm), 39 (24.5cm), 40 (25cm), 41 (25.5cm), 42 (26cm), 43 (26.5cm)
NỮ: Size 35 (22cm), 36 (22.5cm), 37 (23cm), 38 (23.5cm), 39 (24cm), 40 (24.5cm)"""
        
        elif product_type == "váy":
            response += """Dưới đây là bảng size váy/đầm nữ chuẩn:

- Size S: Vòng ngực 78-82cm, Vòng eo 60-64cm, Vòng mông 86-90cm
- Size M: Vòng ngực 82-86cm, Vòng eo 64-68cm, Vòng mông 90-94cm
- Size L: Vòng ngực 86-90cm, Vòng eo 68-74cm, Vòng mông 94-100cm
- Size XL: Vòng ngực 90-96cm, Vòng eo 74-80cm, Vòng mông 100-106cm"""
        
        else:
            # Tư vấn chung nếu không xác định được loại sản phẩm
            response += """Dưới đây là hướng dẫn chọn size chung:

ÁO (NAM): S (86-90cm ngực), M (90-94cm), L (94-98cm), XL (98-104cm)
ÁO (NỮ): S (78-82cm ngực), M (82-86cm), L (86-90cm), XL (90-96cm)

QUẦN (NAM): 28-29 (70-74cm eo), 30-31 (76-80cm), 32-33 (82-86cm), 34-35 (88-92cm)
QUẦN (NỮ): 25-26 (60-64cm eo), 27-28 (66-70cm), 29-30 (72-76cm)

GIÀY (NAM): 38-44 (24-27.5cm)
GIÀY (NỮ): 35-40 (22-25cm)"""
        
        response += "\n\nMẹo: Để chọn size chính xác, Quý khách nên đo vòng ngực, vòng eo và chiều cao. Nếu cân nặng nằm giữa 2 size, chúng tôi khuyên chọn size lớn hơn để thoải mái.\n\nQuý khách cần tư vấn thêm về size cho sản phẩm cụ thể nào không ạ?\n\nTrân trọng,\nNTV Store"
        
        return response
    
    def _calculate_kids_size(self, age, height, weight, product_type):
        """Tính toán size cho trẻ em dựa trên tuổi, chiều cao, cân nặng"""
        response = "Kính chào Quý khách,\n\n"
        
        # Bảng size trẻ em theo độ tuổi
        if age <= 2:
            size = "2T (2 tuổi)"
            height_range = "85-92cm"
            weight_range = "11-13kg"
        elif age <= 3:
            size = "3T (3 tuổi)"
            height_range = "92-98cm"
            weight_range = "13-15kg"
        elif age <= 4:
            size = "4T (4 tuổi)"
            height_range = "98-104cm"
            weight_range = "15-17kg"
        elif age <= 5:
            size = "5 (5 tuổi)"
            height_range = "104-110cm"
            weight_range = "17-19kg"
        elif age <= 6:
            size = "6 (6 tuổi)"
            height_range = "110-116cm"
            weight_range = "19-22kg"
        elif age <= 7:
            size = "7 (7 tuổi)"
            height_range = "116-122cm"
            weight_range = "22-25kg"
        elif age <= 8:
            size = "8 (8 tuổi)"
            height_range = "122-128cm"
            weight_range = "25-28kg"
        elif age <= 10:
            size = "10 (10 tuổi)"
            height_range = "128-137cm"
            weight_range = "28-32kg"
        elif age <= 12:
            size = "12 (12 tuổi)"
            height_range = "137-147cm"
            weight_range = "32-40kg"
        else:
            size = "14+ (từ 14 tuổi)"
            height_range = "trên 147cm"
            weight_range = "trên 40kg"
            response += f"Với bé {age} tuổi, chúng tôi khuyên nên chọn size người lớn (S hoặc XS).\n\n"
            response += "Quý khách vui lòng cung cấp thêm chiều cao và cân nặng để tôi tư vấn size người lớn chính xác hơn.\n\n"
            response += "Trân trọng,\nNTV Store"
            return response
        
        response += f"Với bé {age} tuổi, chúng tôi khuyên chọn **Size {size}**\n\n"
        response += f"**Thông số chuẩn:**\n"
        response += f"- Chiều cao: {height_range}\n"
        response += f"- Cân nặng: {weight_range}\n\n"
        
        if height or weight:
            response += "**Lưu ý:** "
            if height and height > float(height_range.split('-')[1].replace('cm', '')) / 100:
                response += f"Bé cao hơn chuẩn ({height*100:.0f}cm), có thể cân nhắc size lớn hơn 1 cỡ. "
            if weight and weight > float(weight_range.split('-')[1].replace('kg', '')):
                response += f"Bé nặng hơn chuẩn ({weight}kg), nên chọn size lớn hơn để thoải mái. "
            response += "\n\n"
        
        response += "**Mẹo chọn size cho trẻ em:**\n"
        response += "- Nên chọn size vừa hoặc rộng 1 chút để bé thoải mái vận động\n"
        response += "- Trẻ em phát triển nhanh, có thể chọn size lớn hơn 1 cỡ để mặc lâu hơn\n"
        response += "- Ưu tiên chất liệu cotton, co giãn, thoáng mát\n\n"
        response += "Quý khách cần tư vấn thêm về sản phẩm cụ thể nào cho bé không ạ?\n\n"
        response += "Trân trọng,\nNTV Store"
        
        return response
    
    def _calculate_specific_size(self, height, weight, is_male, is_female, product_type):
        """Tính toán size cụ thể dựa trên chiều cao và cân nặng"""
        response = "Kính chào Quý khách,\n\n"
        
        # Chuyển đổi height sang cm nếu cần
        height_cm = height * 100 if height < 3 else height
        
        response += f"Với thông tin Quý khách cung cấp (chiều cao {height_cm:.0f}cm, cân nặng {weight}kg), "
        
        # TÍNH SIZE ÁO
        if product_type == "áo" or not product_type:
            if is_male or not is_female:
                # Size áo nam
                if height_cm <= 165 and weight <= 60:
                    size = "S"
                    detail = "(Vòng ngực: 86-90cm)"
                elif height_cm <= 170 and weight <= 68:
                    size = "M"
                    detail = "(Vòng ngực: 90-94cm)"
                elif height_cm <= 175 and weight <= 75:
                    size = "L"
                    detail = "(Vòng ngực: 94-98cm)"
                elif height_cm <= 180 and weight <= 82:
                    size = "XL"
                    detail = "(Vòng ngực: 98-104cm)"
                else:
                    size = "XXL"
                    detail = "(Vòng ngực: trên 104cm)"
                
                response += f"chúng tôi khuyên Quý khách nên chọn **Size {size}** cho áo nam {detail}."
            
            elif is_female:
                # Size áo nữ
                if height_cm <= 158 and weight <= 50:
                    size = "S"
                    detail = "(Vòng ngực: 78-82cm)"
                elif height_cm <= 162 and weight <= 55:
                    size = "M"
                    detail = "(Vòng ngực: 82-86cm)"
                elif height_cm <= 168 and weight <= 62:
                    size = "L"
                    detail = "(Vòng ngực: 86-90cm)"
                else:
                    size = "XL"
                    detail = "(Vòng ngực: 90-96cm)"
                
                response += f"chúng tôi khuyên Quý khách nên chọn **Size {size}** cho áo nữ {detail}."
        
        # TÍNH SIZE QUẦN
        elif product_type == "quần":
            if is_male or not is_female:
                # Size quần nam (theo vòng eo ước tính)
                # Công thức ước tính: vòng eo ≈ 0.85 * cân nặng + 30
                estimated_waist = 0.85 * weight + 30
                
                if estimated_waist <= 74:
                    size = "28-29"
                    detail = "(Vòng eo: 70-74cm)"
                elif estimated_waist <= 80:
                    size = "30-31"
                    detail = "(Vòng eo: 76-80cm)"
                elif estimated_waist <= 86:
                    size = "32-33"
                    detail = "(Vòng eo: 82-86cm)"
                elif estimated_waist <= 92:
                    size = "34-35"
                    detail = "(Vòng eo: 88-92cm)"
                else:
                    size = "36-38"
                    detail = "(Vòng eo: 94-100cm)"
                
                response += f"chúng tôi khuyên Quý khách nên chọn **Size {size}** cho quần nam {detail}."
            
            elif is_female:
                # Size quần nữ
                estimated_waist = 0.75 * weight + 25
                
                if estimated_waist <= 64:
                    size = "25-26"
                    detail = "(Vòng eo: 60-64cm)"
                elif estimated_waist <= 70:
                    size = "27-28"
                    detail = "(Vòng eo: 66-70cm)"
                elif estimated_waist <= 76:
                    size = "29-30"
                    detail = "(Vòng eo: 72-76cm)"
                else:
                    size = "31-32"
                    detail = "(Vòng eo: 78-82cm)"
                
                response += f"chúng tôi khuyên Quý khách nên chọn **Size {size}** cho quần nữ {detail}."
        
        # TÍNH SIZE GIÀY
        elif product_type == "giày":
            # Ước tính size giày dựa trên chiều cao
            # Công thức: size giày ≈ (chiều cao / 6.6) + 1
            estimated_shoe_size = (height_cm / 6.6) + 1
            
            if is_male or not is_female:
                if estimated_shoe_size < 39:
                    size = "38"
                elif estimated_shoe_size < 40:
                    size = "39"
                elif estimated_shoe_size < 41:
                    size = "40"
                elif estimated_shoe_size < 42:
                    size = "41"
                elif estimated_shoe_size < 43:
                    size = "42"
                elif estimated_shoe_size < 44:
                    size = "43"
                else:
                    size = "44"
                
                response += f"chúng tôi ước tính Quý khách nên thử **Size {size}** cho giày nam."
            
            elif is_female:
                if estimated_shoe_size < 36:
                    size = "35"
                elif estimated_shoe_size < 37:
                    size = "36"
                elif estimated_shoe_size < 38:
                    size = "37"
                elif estimated_shoe_size < 39:
                    size = "38"
                elif estimated_shoe_size < 40:
                    size = "39"
                else:
                    size = "40"
                
                response += f"chúng tôi ước tính Quý khách nên thử **Size {size}** cho giày nữ."
        
        # TÍNH SIZE VÁY
        elif product_type == "váy":
            if height_cm <= 158 and weight <= 50:
                size = "S"
                detail = "(Vòng ngực: 78-82cm, Vòng eo: 60-64cm)"
            elif height_cm <= 162 and weight <= 55:
                size = "M"
                detail = "(Vòng ngực: 82-86cm, Vòng eo: 64-68cm)"
            elif height_cm <= 168 and weight <= 62:
                size = "L"
                detail = "(Vòng ngực: 86-90cm, Vòng eo: 68-74cm)"
            else:
                size = "XL"
                detail = "(Vòng ngực: 90-96cm, Vòng eo: 74-80cm)"
            
            response += f"chúng tôi khuyên Quý khách nên chọn **Size {size}** cho váy/đầm {detail}."
        
        response += "\n\n💡 Lưu ý: Đây là size gợi ý dựa trên số đo chuẩn. Để chính xác hơn, Quý khách nên đo vòng ngực, vòng eo trước khi mua. Nếu cân nặng nằm giữa 2 size, chúng tôi khuyên chọn size lớn hơn để thoải mái.\n\nQuý khách cần tư vấn thêm về sản phẩm cụ thể nào không ạ?\n\nTrân trọng,\nNTV Store"
        
        return response
    
    def handle_combined_size_and_product_query(self, query: str, sql_conn):
        """Xử lý câu hỏi kết hợp: Tư vấn size + Tìm sản phẩm
        Ví dụ: "Tôi là nam 29 tuổi cao 1m65 nặng 65 kg size gì, có áo sơ mi nào không"
        """
        query_lower = query.lower()
        
        # Trích xuất thông tin size (giống như handle_size_query)
        import re
        
        # Tìm chiều cao
        height = None
        height_match1 = re.search(r'(\d)m(\d{2})', query_lower)
        if height_match1:
            height = float(f"{height_match1.group(1)}.{height_match1.group(2)}")
        if not height:
            height_match2 = re.search(r'(\d)[.,](\d+)\s*m', query_lower)
            if height_match2:
                height = float(f"{height_match2.group(1)}.{height_match2.group(2)}")
        if not height:
            height_match3 = re.search(r'(\d{3})\s*cm', query_lower)
            if height_match3:
                height = float(height_match3.group(1)) / 100
        if not height:
            height_match4 = re.search(r'cao\s+(\d)[.,](\d+)', query_lower)
            if height_match4:
                height = float(f"{height_match4.group(1)}.{height_match4.group(2)}")
        
        # Tìm cân nặng
        weight_match = re.search(r'(\d+)\s*kg', query_lower)
        weight = int(weight_match.group(1)) if weight_match else None
        
        # Xác định giới tính
        is_female = any(term in query_lower for term in ["nữ", "women", "woman", "phụ nữ", "vợ", "bạn gái", "chị", "em gái", "con gái"])
        is_male = any(term in query_lower for term in ["nam", "men", "man", "đàn ông", "chồng", "bạn trai", "anh", "con trai"]) and not is_female
        
        # Kiểm tra xem có thông tin size đầy đủ không
        has_size_info = (height is not None and weight is not None)
        
        # Kiểm tra xem có từ khóa sản phẩm không
        product_keywords = [
            "áo sơ mi", "áo khoác", "áo thun", "áo polo", "áo len", "áo vest",
            "quần jean", "quần jeans", "quần tây", "quần short", "quần kaki", 
            "giày thể thao", "giày cao gót", "chân váy", "váy ngắn", "váy dài",
            "túi xách", "túi đeo chéo", "mắt kính", "kính râm",
            "mũ lưỡi trai", "thắt lưng", "dây chuyền", "bông tai",
            "sơ mi", "váy", "đầm", "quần", "giày", "dép", "sandal", "boot",
            "túi", "balo", "ví", "kính", "mũ", "nón", "dây nịt", "khăn",
            "trang sức", "nhẫn", "vòng", "đồng hồ", "phụ kiện", "áo"
        ]
        
        found_products = []
        for keyword in product_keywords:
            if keyword in query_lower and keyword not in ' '.join(found_products):
                found_products.append(keyword)
        
        # Kiểm tra xem có câu hỏi về sản phẩm không
        has_product_query = any(term in query_lower for term in ["có", "bán", "mua", "tìm", "nào", "gì"]) and found_products
        
        # Nếu có cả thông tin size VÀ từ khóa sản phẩm → Xử lý kết hợp
        if has_size_info and has_product_query:
            logger.info(f"[COMBINED QUERY] Detected combined size + product query: height={height}, weight={weight}, products={found_products}")
            
            # Xác định loại sản phẩm
            product_type = None
            if any(term in query_lower for term in ["áo", "shirt", "t-shirt", "top", "jacket", "áo sơ mi", "áo khoác", "áo thun", "áo polo"]):
                product_type = "áo"
            elif any(term in query_lower for term in ["quần", "pants", "jeans", "trouser", "quần jean", "quần tây"]):
                product_type = "quần"
            elif any(term in query_lower for term in ["giày", "shoe", "sneaker", "giày thể thao"]):
                product_type = "giày"
            elif any(term in query_lower for term in ["váy", "đầm", "dress", "skirt"]):
                product_type = "váy"
            
            # Tính size
            size_result = self._calculate_specific_size(height, weight, is_male, is_female, product_type)
            
            # Trích xuất size từ kết quả (ví dụ: "Size M", "Size 30-31", "Size 42")
            size_match = re.search(r'Size\s+([SMLX]{1,3}|\d{1,2}(?:-\d{1,2})?)', size_result, re.IGNORECASE)
            calculated_size = size_match.group(1) if size_match else None
            
            # Tìm sản phẩm có size đó
            if calculated_size and sql_conn:
                try:
                    cursor = sql_conn.cursor(as_dict=True)
                    all_results = []
                    
                    for product_term in found_products:
                        # Build WHERE clause tương tự như handle_special_queries
                        words = product_term.split()
                        
                        # Lấy từ khóa tiếng Anh
                        product_keyword_translation = {
                            "ví": ["wallet", "purse", "handbag", "clutch"],
                            "túi": ["bag", "handbag", "purse", "tote"],
                            "túi xách": ["handbag", "bag", "purse", "tote"],
                            "áo sơ mi": ["shirt", "blouse"],
                            "sơ mi": ["shirt", "blouse"],
                            "quần jean": ["jeans", "denim"],
                            "quần jeans": ["jeans", "denim"],
                            "giày": ["shoe", "sneaker", "boot"],
                            "giày thể thao": ["sneaker", "sport shoe", "athletic shoe"],
                            "váy": ["dress", "skirt"],
                            "đầm": ["dress"],
                            "kính": ["glasses", "sunglasses", "eyewear"],
                            "mắt kính": ["glasses", "sunglasses", "eyewear"],
                            "mũ": ["hat", "cap"],
                            "thắt lưng": ["belt"],
                            "dây chuyền": ["necklace", "chain"],
                            "nhẫn": ["ring"],
                            "đồng hồ": ["watch", "timepiece"]
                        }
                        english_keywords = product_keyword_translation.get(product_term, [])
                        
                        if len(words) > 1:
                            word_conditions = []
                            for word in words:
                                word_conditions.append(f"(TenHangHoa_vi LIKE N'%{word}%' OR TenHangHoa LIKE N'%{word}%' OR MoTa LIKE N'%{word}%')")
                            where_clause = "(" + " AND ".join(word_conditions) + ")"
                            
                            if english_keywords:
                                eng_conditions = []
                                for eng_keyword in english_keywords:
                                    eng_conditions.append(f"(TenHangHoa LIKE N'%{eng_keyword}%' OR MoTa LIKE N'%{eng_keyword}%')")
                                where_clause = f"({where_clause} OR ({' OR '.join(eng_conditions)}))"
                        else:
                            conditions = [
                                f"TenHangHoa_vi LIKE N'%{product_term}%'",
                                f"TenHangHoa LIKE N'%{product_term}%'",
                                f"MoTa LIKE N'%{product_term}%'"
                            ]
                            
                            for eng_keyword in english_keywords:
                                conditions.append(f"TenHangHoa LIKE N'%{eng_keyword}%'")
                                conditions.append(f"MoTa LIKE N'%{eng_keyword}%'")
                            
                            where_clause = "(" + " OR ".join(conditions) + ")"
                        
                        # Thêm filter giới tính
                        additional_filters = ""
                        if is_male and not is_female:
                            additional_filters += """
                                AND TenHangHoa NOT LIKE N'%women%'
                                AND TenHangHoa NOT LIKE N'%woman%'
                                AND TenHangHoa NOT LIKE N'%girl%'
                                AND TenHangHoa NOT LIKE N'%female%'
                                AND TenHangHoa_vi NOT LIKE N'%nữ%'
                                AND TenHangHoa_vi NOT LIKE N'%gái%'
                                AND MoTa NOT LIKE N'%women%'
                                AND MoTa NOT LIKE N'%woman%'
                                AND MoTa NOT LIKE N'%girl%'
                                AND MoTa NOT LIKE N'%nữ%'
                            """
                        elif is_female and not is_male:
                            additional_filters += """
                                AND TenHangHoa NOT LIKE N'%men%'
                                AND TenHangHoa NOT LIKE N'%man%'
                                AND TenHangHoa NOT LIKE N'%boy%'
                                AND TenHangHoa NOT LIKE N'%male%'
                                AND TenHangHoa_vi NOT LIKE N'%nam%'
                                AND TenHangHoa_vi NOT LIKE N'%trai%'
                                AND MoTa NOT LIKE N'%men%'
                                AND MoTa NOT LIKE N'%man%'
                                AND MoTa NOT LIKE N'%boy%'
                                AND MoTa NOT LIKE N'%nam%'
                            """
                        
                        # Thêm filter size
                        if calculated_size:
                            # Chuyển đổi size để tìm kiếm linh hoạt
                            size_variations = [calculated_size]
                            if "-" in calculated_size:
                                # Size 30-31 → Tìm cả 30, 31, 30-31
                                parts = calculated_size.split("-")
                                size_variations.extend(parts)
                            else:
                                # Size M → Tìm cả M, Medium
                                size_variations.append(calculated_size.upper())
                                size_variations.append(calculated_size.lower())
                            
                            size_conditions = []
                            for size_var in size_variations:
                                size_conditions.append(f"TenHangHoa LIKE N'%{size_var}%'")
                                size_conditions.append(f"TenHangHoa_vi LIKE N'%{size_var}%'")
                                size_conditions.append(f"MoTa LIKE N'%{size_var}%'")
                            
                            additional_filters += f" AND ({' OR '.join(size_conditions)})"
                        
                        search_query = f"""
                            SELECT TOP 5 
                                id,
                                TenHangHoa,
                                TenHangHoa_vi,
                                GiaBan,
                                DonViTinh,
                                MoTa
                            FROM 
                                dbo.HangHoa 
                            WHERE 
                                Active = 1 
                                AND {where_clause}
                                {additional_filters}
                            ORDER BY 
                                CASE 
                                    WHEN TenHangHoa_vi LIKE N'%{product_term}%' THEN 1
                                    WHEN TenHangHoa LIKE N'%{product_term}%' THEN 2
                                    ELSE 3
                                END,
                                GiaBan ASC
                        """
                        
                        cursor.execute(search_query)
                        products = cursor.fetchall()
                        
                        if products:
                            all_results.extend(products[:3])
                            break
                    
                    # Tạo response kết hợp
                    if all_results:
                        # Lấy phần size từ size_result (bỏ phần kết thúc)
                        size_info = size_result.split("\n\n💡")[0]  # Lấy phần trước lưu ý
                        
                        # Tạo danh sách sản phẩm
                        product_list = []
                        product_ids = []
                        seen_names = set()
                        
                        for p in all_results[:5]:
                            display_name = p.get('TenHangHoa_vi') or p.get('TenHangHoa')
                            if display_name not in seen_names:
                                product_list.append(f"• {display_name}: {p.get('GiaBan', 0):,.0f} VNĐ/{p.get('DonViTinh', '')}")
                                if 'id' in p:
                                    product_ids.append(str(p['id']))
                                seen_names.add(display_name)
                        
                        product_display = "\n".join(product_list)
                        main_product = found_products[0]
                        
                        # Kết hợp response
                        response = f"""{size_info}

---

**Dưới đây là một số sản phẩm {main_product} size {calculated_size} đang có sẵn tại NTV Store:**

{product_display}

💡 Lưu ý: Đây là size gợi ý dựa trên số đo chuẩn. Để chính xác hơn, Quý khách nên đo vòng ngực, vòng eo trước khi mua. Nếu cân nặng nằm giữa 2 size, chúng tôi khuyên chọn size lớn hơn để thoải mái.

Quý khách có thể cho tôi biết thêm về sở thích (màu sắc, phong cách) để tôi tư vấn chi tiết hơn ạ.

Trân trọng,
NTV Store"""
                        
                        product_ids_str = ",".join(product_ids)
                        if product_ids_str:
                            response += f"\n\n[PRODUCT_IDS: {product_ids_str}]"
                        
                        return response
                    else:
                        # Nếu không tìm thấy sản phẩm với size cụ thể, vẫn trả về size info
                        size_info = size_result.split("\n\n💡")[0]
                        response = f"""{size_info}

---

Hiện tại chúng tôi chưa có sản phẩm {found_products[0]} size {calculated_size} trong kho. 
Quý khách có thể:
- Xem các size khác có sẵn
- Đặt hàng trước (pre-order) với size {calculated_size}
- Liên hệ hotline để được tư vấn sản phẩm tương tự

Trân trọng,
NTV Store"""
                        return response
                        
                except Exception as e:
                    logger.error(f"[COMBINED QUERY] Error searching products: {str(e)}")
                    # Nếu lỗi, vẫn trả về size info
                    return self._calculate_specific_size(height, weight, is_male, is_female, product_type)
        
        # Không phải câu hỏi kết hợp
        return None
        
    def handle_watch_query(self, query: str, sql_conn):
        """Xử lý đặc biệt cho truy vấn về đồng hồ"""
        query_lower = query.lower()
        
        # Phân tích nhu cầu và tìm thông tin từ query
        price_info = None
        gender_info = None
        style_info = None
        
        # Xác định thông tin về giá
        if any(term in query_lower for term in ["giá rẻ", "rẻ", "bình dân", "tiết kiệm", "giá tốt"]):
            price_info = "giá rẻ"
        elif any(term in query_lower for term in ["cao cấp", "sang trọng", "đắt", "xa xỉ", "thương hiệu"]):
            price_info = "cao cấp"
            
        # Xác định thông tin về giới tính
        if any(term in query_lower for term in ["nam", "đàn ông", "chồng", "bố", "đàn ông", "boyfriend", "nam giới"]):
            gender_info = "nam"
        elif any(term in query_lower for term in ["nữ", "phụ nữ", "vợ", "mẹ", "chị", "girlfriend", "nữ giới"]):
            gender_info = "nữ"
            
        # Xác định kiểu dáng/phong cách
        if any(term in query_lower for term in ["thể thao", "sport", "thể thao", "chạy bộ", "gym", "đi biển"]):
            style_info = "thể thao"
        elif any(term in query_lower for term in ["doanh nhân", "công sở", "lịch sự", "business", "đi làm", "formal"]):
            style_info = "doanh nhân"
        elif any(term in query_lower for term in ["thời trang", "fashion", "phong cách", "cá tính", "đẹp"]):
            style_info = "thời trang" 
        elif any(term in query_lower for term in ["đơn giản", "simple", "minimalist", "tối giản"]):
            style_info = "đơn giản"
            
        # Tạo danh sách đồng hồ gợi ý dựa trên thông tin đã xác định
        try:
            if sql_conn:
                cursor = sql_conn.cursor(as_dict=True)
                
                # Tìm xem có đồng hồ trong database không
                search_query = """
                    SELECT TOP 5 
                        TenHangHoa, 
                        GiaBan,
                        DonViTinh,
                        MoTa
                    FROM 
                        dbo.HangHoa 
                    WHERE 
                        Active = 1 
                        AND (TenHangHoa LIKE N'%đồng hồ%' OR TenHangHoa LIKE N'%watch%' OR MoTa LIKE N'%đồng hồ%' OR MoTa LIKE N'%watch%')
                """
                
                # Thêm điều kiện lọc theo giới tính
                if gender_info == "nam":
                    search_query += " AND (TenHangHoa LIKE N'%nam%' OR TenHangHoa LIKE N'%men%' OR MoTa LIKE N'%nam%' OR MoTa LIKE N'%men%')"
                elif gender_info == "nữ":
                    search_query += " AND (TenHangHoa LIKE N'%nữ%' OR TenHangHoa LIKE N'%women%' OR MoTa LIKE N'%nữ%' OR MoTa LIKE N'%women%')"
                
                # Thêm điều kiện lọc theo giá
                if price_info == "giá rẻ":
                    search_query += " AND GiaBan <= 500000"
                elif price_info == "cao cấp":
                    search_query += " AND GiaBan >= 1000000"
                
                # Thêm điều kiện lọc theo phong cách
                if style_info:
                    search_query += f" AND (TenHangHoa LIKE N'%{style_info}%' OR MoTa LIKE N'%{style_info}%')"
                
                search_query += " ORDER BY GiaBan ASC"
                
                cursor.execute(search_query)
                watches = cursor.fetchall()
                
                if watches and len(watches) > 0:
                    # Nếu tìm thấy đồng hồ trong database
                    watch_list = "\n".join([f"- {w['TenHangHoa']}: {w['GiaBan']:,} VNĐ/{w['DonViTinh']}" for w in watches])
                    
                    description = ""
                    if gender_info:
                        description += f"dành cho {gender_info} "
                    if style_info:
                        description += f"phong cách {style_info} "
                    if price_info:
                        description += f"với {price_info} "
                    
                    return f"Kính gửi quý khách, NTV Store xin giới thiệu một số mẫu đồng hồ {description.strip()} phù hợp với yêu cầu của quý khách:\n\n{watch_list}\n\nTất cả các sản phẩm đều được bảo hành chính hãng và miễn phí giao hàng toàn quốc. Quý khách quan tâm đến mẫu nào cụ thể để được tư vấn chi tiết hơn ạ?"
            
            # Nếu không tìm thấy hoặc không thể truy vấn SQL, sử dụng thông tin gợi ý
            default_watches = [
                {
                    "name": "Đồng hồ thời trang Casio MTP-1375L-1AVDF",
                    "price": "899,000",
                    "gender": "nam",
                    "style": "thời trang",
                    "description": "Thiết kế lịch lãm, mặt đồng hồ đen sang trọng, dây da bền bỉ"
                },
                {
                    "name": "Đồng hồ thông minh Samsung Galaxy Watch 4",
                    "price": "2,990,000",
                    "gender": "nam,nữ",
                    "style": "thể thao",
                    "description": "Theo dõi sức khỏe 24/7, đo SpO2, nhịp tim, hỗ trợ tập luyện đa dạng"
                },
                {
                    "name": "Đồng hồ nữ Citizen EM0503-83X",
                    "price": "4,550,000",
                    "gender": "nữ",
                    "style": "thời trang",
                    "description": "Mặt xà cừ sang trọng, công nghệ Eco-Drive không cần thay pin"
                },
                {
                    "name": "Đồng hồ đôi Tissot T41.1.183.33/T41.1.483.33",
                    "price": "14,200,000",
                    "gender": "nam,nữ",
                    "style": "doanh nhân",
                    "description": "Thiết kế cổ điển vượt thời gian, chất liệu thép không gỉ 316L cao cấp"
                },
                {
                    "name": "Đồng hồ thể thao Seiko 5 Sports SRPD55K1",
                    "price": "5,990,000",
                    "gender": "nam",
                    "style": "thể thao",
                    "description": "Bộ máy cơ tự động, khả năng chống nước 100m, phù hợp cho các hoạt động thể thao"
                }
            ]
            
            # Lọc theo yêu cầu
            filtered_watches = default_watches
            if gender_info:
                filtered_watches = [w for w in filtered_watches if gender_info in w["gender"]]
            if style_info:
                filtered_watches = [w for w in filtered_watches if style_info in w["style"]]
            if price_info == "giá rẻ":
                filtered_watches = [w for w in filtered_watches if "," in w["price"] and int(w["price"].replace(",", "").replace(".", "")) <= 3000000]
            elif price_info == "cao cấp":
                filtered_watches = [w for w in filtered_watches if "," in w["price"] and int(w["price"].replace(",", "").replace(".", "")) >= 5000000]
                
            # Nếu lọc quá nhiều và không còn đồng hồ nào, quay lại danh sách gốc
            if not filtered_watches:
                filtered_watches = default_watches
                
            # Sắp xếp theo giá tăng dần
            filtered_watches = sorted(filtered_watches, key=lambda w: int(w["price"].replace(",", "").replace(".", "")))
            
            # Tạo danh sách hiển thị
            watches_display = []
            for w in filtered_watches[:3]:  # Chỉ hiển thị 3 đồng hồ
                watches_display.append(f"- {w['name']}: {w['price']} VNĐ - {w['description']}")
                
            watches_text = "\n".join(watches_display)
            
            description = ""
            if gender_info:
                description += f"dành cho {gender_info} "
            if style_info:
                description += f"phong cách {style_info} "
            if price_info:
                description += f"với {price_info} "
                
            return f"Kính gửi quý khách, NTV Store xin giới thiệu một số mẫu đồng hồ {description.strip()} phù hợp với yêu cầu của quý khách:\n\n{watches_text}\n\nTất cả các sản phẩm đều được bảo hành chính hãng và miễn phí giao hàng toàn quốc. Quý khách cần tư vấn thêm về mẫu nào cụ thể không ạ?"
                
        except Exception as e:
            logger.error(f"Error processing watch query: {str(e)}")
            
        # Fallback nếu không thể truy vấn hoặc gặp lỗi
        return "Kính gửi quý khách, NTV Store hiện đang có nhiều mẫu đồng hồ thời trang cao cấp từ các thương hiệu nổi tiếng như Casio, Citizen, Seiko và Tissot với mức giá từ 500.000đ đến hơn 10 triệu đồng. Quý khách đang tìm kiếm đồng hồ dành cho nam hay nữ? Và quý khách ưa chuộng phong cách năng động thể thao hay lịch lãm sang trọng?"
    
    def suggest_related_products(self, product_type, product_name=None, price_range=None, color=None):
        """Đề xuất các sản phẩm liên quan để tạo cross-selling/upselling hiệu quả"""
        
        # Phân loại sản phẩm thời trang để gợi ý phối đồ phù hợp
        fashion_categories = {
            "áo": ["quần", "giày", "túi", "thắt lưng", "phụ kiện"],
            "áo sơ mi": ["quần âu", "cà vạt", "giày tây", "đồng hồ", "thắt lưng"],
            "áo thun": ["quần jeans", "giày thể thao", "túi đeo chéo", "mũ"],
            "áo khoác": ["áo thun", "quần jeans", "khăn quàng cổ", "giày"],
            "váy": ["giày cao gót", "túi xách", "trang sức", "áo khoác nhẹ"],
            "đầm": ["giày cao gót", "túi clutch", "trang sức", "khăn choàng"],
            "quần": ["áo", "giày", "thắt lưng", "tất"],
            "quần jeans": ["áo thun", "áo sơ mi", "giày thể thao", "thắt lưng da"],
            "quần âu": ["áo sơ mi", "cà vạt", "giày tây", "thắt lưng"],
            "giày": ["tất", "quần", "áo"],
            "giày thể thao": ["áo thun", "quần jeans", "quần shorts", "tất"],
            "giày cao gót": ["váy", "đầm", "quần âu nữ", "trang sức"],
            "túi xách": ["ví", "khăn", "mắt kính"],
            "mũ": ["áo thun", "áo khoác", "mắt kính"],
            "kính": ["túi xách", "đồng hồ"],
            "đồng hồ": ["vòng tay", "thắt lưng", "ví"],
            "trang sức": ["đầm", "váy", "túi xách"]
        }
        
        # Gợi ý theo màu sắc phối hợp
        color_combinations = {
            "đen": ["trắng", "đỏ", "xám", "hồng", "be"],
            "trắng": ["đen", "xanh navy", "đỏ", "nâu"],
            "xanh": ["trắng", "be", "xám", "đen"],
            "đỏ": ["đen", "trắng", "xám", "be"],
            "nâu": ["be", "xanh nhạt", "trắng", "xám"],
            "xám": ["đen", "trắng", "hồng", "xanh"],
            "hồng": ["đen", "trắng", "xám", "be"],
            "cam": ["xanh navy", "trắng", "xám"],
            "vàng": ["xanh navy", "trắng", "xám", "đen"],
            "tím": ["trắng", "bạc", "be", "xám nhạt"]
        }
        
        # Xác định loại sản phẩm từ tên sản phẩm
        identified_product_type = product_type
        if not identified_product_type and product_name:
            for category in fashion_categories.keys():
                if category in product_name.lower():
                    identified_product_type = category
                    break
        
        # Nếu có thể xác định loại sản phẩm, đề xuất các sản phẩm phối đồ
        suggestions = []
        
        if identified_product_type in fashion_categories:
            related_items = fashion_categories[identified_product_type]
            suggestions.append(f"Sản phẩm phối đồ hoàn hảo với {identified_product_type}: {', '.join(related_items[:3])}")
        
        # Nếu có thông tin về màu sắc, đề xuất các màu phối hợp
        if color and color in color_combinations:
            matching_colors = color_combinations[color]
            suggestions.append(f"Gợi ý phối màu: {color} kết hợp tuyệt vời với các màu {', '.join(matching_colors[:3])}")
        
        # Thêm gợi ý về giá và ưu đãi
        if price_range:
            suggestions.append(f"Quý khách có thể tham khảo thêm các sản phẩm cùng phân khúc giá hoặc bộ sưu tập mới nhất của chúng tôi")
        else:
            suggestions.append("NTV Store hiện đang có nhiều ưu đãi hấp dẫn cho bộ sưu tập mới")
        
        # Kết hợp các gợi ý thành một đoạn văn
        if suggestions:
            random.shuffle(suggestions)  # Đa dạng hóa gợi ý
            result = " ".join(suggestions[:2])  # Chỉ lấy 2 gợi ý để không quá dài
            return result
        
        # Gợi ý mặc định nếu không xác định được thông tin
        default_suggestions = [
            "Quý khách có thể tham khảo thêm các sản phẩm trong bộ sưu tập mới nhất của chúng tôi",
            "NTV Store hiện đang có nhiều ưu đãi hấp dẫn cho mùa mới",
            "Quý khách đã xem bộ sưu tập giới hạn của chúng tôi chưa?",
            "Chúng tôi có thể tư vấn thêm về cách phối đồ phù hợp với phong cách của quý khách",
            "Quý khách cần tư vấn thêm về sản phẩm nào khác không ạ?"
        ]
        return random.choice(default_suggestions)
        
    def generate_fallback_answer(self, query: str, retrieved_docs):
        """Tạo câu trả lời dự phòng dựa trên tài liệu tìm được"""
        query_lower = query.lower()
        
        # Xác định loại câu hỏi
        asking_for_color = any(term in query_lower for term in ["màu", "color", "màu sắc", "màu gì"])
        asking_for_price = any(term in query_lower for term in ["giá", "bao nhiêu tiền", "giá cả", "giá bán"])
        asking_for_products = any(term in query_lower for term in ["sản phẩm", "hàng hóa", "đồ", "items"])
        
        # Xác định màu sắc được đề cập trong truy vấn
        color_keywords_map = {
            "đỏ": ["đỏ", "red", "đỏ tươi", "đỏ đậm", "đỏ nhạt", "màu đỏ"],
            "xanh": ["xanh", "xanh lá", "xanh dương", "xanh biển", "xanh lục", "blue", "green", "mint", "cyan", "màu xanh"],
            "vàng": ["vàng", "vàng gold", "yellow", "màu vàng"],
            "trắng": ["trắng", "white", "màu trắng"],
            "đen": ["đen", "black", "màu đen"],
            "hồng": ["hồng", "pink", "màu hồng"],
            "tím": ["tím", "purple", "violet", "màu tím"],
            "cam": ["cam", "orange", "màu cam"],
            "nâu": ["nâu", "brown", "màu nâu"],
            "xám": ["xám", "ghi", "gray", "grey", "màu xám"],
            "bạc": ["bạc", "silver", "màu bạc"],
            "be": ["be", "kem", "cream", "beige", "màu be"],
            "nhiều màu": ["nhiều màu", "đa màu", "multicolor"]
        }
        
        # Tìm màu được đề cập trong truy vấn
        requested_color = None
        for main_color, variations in color_keywords_map.items():
            if any(color_term in query_lower for color_term in variations):
                requested_color = main_color
                break
        
        # Xác định loại sản phẩm trong truy vấn
        product_types = ["áo", "quần", "giày", "túi", "váy", "đầm", "kính", "mũ", "thắt lưng", "đồng hồ", "nhẫn", "dây chuyền", "vòng", "khăn"]
        requested_product = None
        
        for product in product_types:
            if product in query_lower:
                requested_product = product
                break
        
        # Tạo câu trả lời dựa trên loại câu hỏi
        if asking_for_color or requested_color:
            # Tìm các sản phẩm có thông tin về màu
            color_products = []
            
            for doc in retrieved_docs:
                product_name = ""
                product_color = None
                
                # Trích xuất tên sản phẩm từ nội dung
                lines = doc.page_content.split('\n')
                for line in lines:
                    if line.startswith("Tên hàng hóa:"):
                        product_name = line.replace("Tên hàng hóa:", "").strip()
                
                # Nếu có yêu cầu màu cụ thể, tìm sản phẩm phù hợp với màu đó
                if requested_color:
                    # Kiểm tra xem sản phẩm có phù hợp với màu được yêu cầu không
                    found_color = False
                    product_name_lower = product_name.lower()
                    
                    # Tìm màu trong tên sản phẩm
                    for color_term in color_keywords_map[requested_color]:
                        if color_term in product_name_lower:
                            found_color = True
                            product_color = requested_color
                            break
                    
                    # Tìm màu trong mô tả sản phẩm nếu không tìm thấy trong tên
                    if not found_color:
                        for line in lines:
                            if line.startswith("Mô tả:"):
                                description = line.replace("Mô tả:", "").strip().lower()
                                for color_term in color_keywords_map[requested_color]:
                                    if color_term in description:
                                        found_color = True
                                        product_color = requested_color
                                        break
                    
                    # Nếu có sản phẩm phù hợp với màu yêu cầu, thêm vào danh sách
                    if found_color and product_name:
                        # Trích xuất thông tin giá
                        price = next((line.replace("Giá bán:", "").strip() for line in lines if line.startswith("Giá bán:")), "")
                        if price:
                            color_products.append(f"- {product_name} (màu {product_color}): {price}")
                        else:
                            color_products.append(f"- {product_name} (màu {product_color})")
                
                # Nếu không có yêu cầu màu cụ thể, tìm tất cả sản phẩm có thông tin màu
                else:
                    # Tìm màu trong tên sản phẩm
                    for main_color, variations in color_keywords_map.items():
                        product_name_lower = product_name.lower()
                        if any(color_term in product_name_lower for color_term in variations):
                            product_color = main_color
                            break
                    
                    # Nếu không tìm thấy màu trong tên, tìm trong mô tả
                    if not product_color:
                        for line in lines:
                            if line.startswith("Mô tả:"):
                                description = line.replace("Mô tả:", "").strip().lower()
                                for main_color, variations in color_keywords_map.items():
                                    if any(color_term in description for color_term in variations):
                                        product_color = main_color
                                        break
                    
                    # Nếu tìm thấy thông tin màu, thêm vào danh sách
                    if product_color and product_name:
                        price = next((line.replace("Giá bán:", "").strip() for line in lines if line.startswith("Giá bán:")), "")
                        if price:
                            color_products.append(f"- {product_name} (màu {product_color}): {price}")
                        else:
                            color_products.append(f"- {product_name} (màu {product_color})")
            
            if color_products:
                products_text = "\n".join(color_products)
                
                # Thêm gợi ý cross-selling
                suggestions = self.suggest_related_products(requested_product, color=requested_color)
                
                if requested_color:
                    return f"Thật vui khi quý khách quan tâm đến sản phẩm màu {requested_color}! Dưới đây là những gợi ý phù hợp:\n\n{products_text}\n\n{suggestions}"
                else:
                    return f"NTV Store xin giới thiệu đến quý khách những sản phẩm với màu sắc nổi bật:\n\n{products_text}\n\n{suggestions}"
            else:
                if requested_color:
                    other_colors = list(color_keywords_map.keys())
                    other_colors.remove(requested_color)
                    random.shuffle(other_colors)
                    alternative_colors = ", ".join(other_colors[:3])
                    
                    return f"Hiện tại chúng tôi chưa có sản phẩm màu {requested_color} theo yêu cầu của quý khách. Quý khách có thể quan tâm đến các sản phẩm màu {alternative_colors} không ạ? Hoặc quý khách vui lòng cho biết loại sản phẩm cụ thể để tôi có thể tìm kiếm chính xác hơn."
                else:
                    return "Rất tiếc, hiện tại tôi không tìm thấy thông tin cụ thể về màu sắc cho sản phẩm quý khách đang tìm. Quý khách vui lòng cho biết loại sản phẩm và màu sắc cụ thể để tôi tìm kiếm chính xác hơn."
        
        elif asking_for_price:
            # Tạo danh sách sản phẩm và giá
            price_products = []
            
            for doc in retrieved_docs:
                product_name = ""
                product_price = ""
                product_category = ""
                
                # Trích xuất tên và giá từ nội dung
                lines = doc.page_content.split('\n')
                for line in lines:
                    if line.startswith("Tên hàng hóa:"):
                        product_name = line.replace("Tên hàng hóa:", "").strip()
                    if line.startswith("Giá bán:"):
                        product_price = line.replace("Giá bán:", "").strip()
                
                # Xác định loại sản phẩm từ tên
                for product_type in product_types:
                    if product_type in product_name.lower():
                        product_category = product_type
                        break
                
                if product_name and product_price:
                    if product_category:
                        price_products.append(f"- {product_name}: {product_price}")
                    else:
                        price_products.append(f"- {product_name}: {product_price}")
            
            if price_products:
                products_text = "\n".join(price_products)
                
                # Thêm gợi ý cross-selling
                suggestions = self.suggest_related_products(requested_product)
                
                return f"Kính gửi quý khách, dưới đây là thông tin giá của các sản phẩm quý khách quan tâm:\n\n{products_text}\n\n{suggestions}"
            else:
                return f"Xin lỗi quý khách, hiện tại tôi không tìm thấy thông tin giá cụ thể cho sản phẩm quý khách đang tìm. Quý khách vui lòng cho biết tên sản phẩm cụ thể để tôi có thể kiểm tra giá chính xác giúp quý khách."
                
        else:
            # Câu trả lời chung cho các loại câu hỏi khác
            product_info = []
            product_category = None
            
            for doc in retrieved_docs[:5]:  # Lấy tối đa 5 sản phẩm
                if hasattr(doc, 'page_content') and doc.page_content:
                    lines = doc.page_content.split('\n')
                    product_name = next((line.replace("Tên hàng hóa:", "").strip() for line in lines if line.startswith('Tên hàng hóa:')), "")
                    product_price = next((line.replace("Giá bán:", "").strip() for line in lines if line.startswith('Giá bán:')), "")
                    
                    # Xác định loại sản phẩm từ tên
                    for product_type in product_types:
                        if product_type in product_name.lower():
                            product_category = product_type
                            break
                    
                    if product_name and product_price:
                        product_info.append(f"- {product_name}: {product_price}")
            
            if product_info:
                context_answer = "\n".join(product_info)
                
                # Thêm gợi ý cross-selling
                suggestions = self.suggest_related_products(product_category)
                
                return f"NTV Store xin giới thiệu đến quý khách những sản phẩm nổi bật:\n\n{context_answer}\n\n{suggestions}"
            else:
                return "Xin lỗi quý khách, hiện tại tôi không tìm thấy thông tin phù hợp cho yêu cầu của quý khách. Quý khách vui lòng mô tả cụ thể hơn về sản phẩm đang tìm kiếm để tôi có thể hỗ trợ tốt hơn."

    def handle_sensitive_questions(self, query: str):
        """Xử lý các câu hỏi tiêu cực, nhạy cảm, troll và các trường hợp đặc biệt một cách khéo léo"""
        query_lower = query.lower().strip()
        
        # 0. CÂU HỎI VỀ THÔNG TIN CÁ NHÂN/DỮ LIỆU KHÁCH HÀNG
        privacy_keywords = [
            "thông tin cá nhân", "dữ liệu", "bảo mật", "lưu trữ thông tin", 
            "thu thập dữ liệu", "chia sẻ thông tin", "bán thông tin", 
            "sđt của tôi", "email của tôi", "địa chỉ của tôi", "lịch sử mua hàng",
            "đơn hàng của tôi", "tài khoản của tôi", "mật khẩu"
        ]
        
        if any(keyword in query_lower for keyword in privacy_keywords):
            logger.info(f"[SENSITIVE] Detected privacy/data question: {query}")
            return self.format_polite_response(
                "NTV Store cam kết bảo mật tuyệt đối thông tin cá nhân của khách hàng theo đúng quy định của pháp luật Việt Nam về bảo vệ dữ liệu. "
                "Mọi thông tin khách hàng cung cấp đều được mã hóa và chỉ sử dụng cho mục đích phục vụ đơn hàng. "
                "Chúng tôi không chia sẻ, bán hoặc tiết lộ thông tin khách hàng cho bên thứ ba khi chưa có sự đồng ý. "
                "Để biết thêm chi tiết về chính sách bảo mật hoặc quản lý thông tin cá nhân, "
                "quý khách vui lòng liên hệ bộ phận chăm sóc khách hàng. "
                "Quý khách có muốn tìm hiểu về sản phẩm nào không ạ?"
            )
        
        # 0.1. CÂU HỎI VỀ LỊCH SỬ ĐỐN HÀNG (KHÔNG CÓ TRONG HỆ THỐNG)
        order_history_keywords = [
            "đơn hàng cũ", "đơn hàng trước", "đã mua", "mua trước đây",
            "lịch sử đơn", "kiểm tra đơn", "tra cứu đơn", "đơn của tôi",
            "mã đơn hàng", "tracking", "vận đơn"
        ]
        
        if any(keyword in query_lower for keyword in order_history_keywords):
            logger.info(f"[OUT_OF_SCOPE] Detected order history question: {query}")
            return self.format_polite_response(
                "Kính chào Quý khách, để tra cứu thông tin về đơn hàng và lịch sử mua hàng, "
                "quý khách vui lòng:\n"
                "- Đăng nhập vào tài khoản trên website NTV Store\n"
                "- Hoặc liên hệ hotline với mã đơn hàng để được hỗ trợ trực tiếp\n"
                "- Hoặc gửi email kèm mã đơn hàng đến bộ phận chăm sóc khách hàng\n\n"
                "Tôi là trợ lý tư vấn sản phẩm, có thể giúp quý khách tìm kiếm và tư vấn về các sản phẩm hiện có. "
                "Quý khách có muốn tìm hiểu về sản phẩm nào không ạ?"
            )
        
        # 1. CÂU HỎI VỀ THUẾ, TÀI CHÍNH, PHÁP LÝ
        tax_legal_keywords = [
            "trốn thuế", "tránh thuế", "gian lận", "lừa đảo", "lừa", "gian", 
            "giả", "hàng giả", "fake", "nhái", "đen", "tiền đen",
            "rửa tiền", "tham nhũng", "hối lộ", "hàng lậu", "buôn lậu"
        ]
        
        if any(keyword in query_lower for keyword in tax_legal_keywords):
            logger.info(f"[SENSITIVE] Detected tax/legal question: {query}")
            return self.format_polite_response(
                "NTV Store là doanh nghiệp hoạt động hoàn toàn hợp pháp, tuân thủ đầy đủ các quy định của pháp luật Việt Nam. "
                "Chúng tôi cam kết minh bạch trong mọi hoạt động kinh doanh và đóng thuế đầy đủ theo quy định. "
                "Tất cả sản phẩm của chúng tôi đều có nguồn gốc xuất xứ rõ ràng, hóa đơn VAT đầy đủ. "
                "Quý khách có thắc mắc gì về sản phẩm hoặc chính sách của cửa hàng không ạ?"
            )
        
        # 2. CÂU HỎI TIÊU CỰC VỀ CHẤT LƯỢNG SẢN PHẨM/DỊCH VỤ
        negative_quality_keywords = [
            "dở", "tệ", "kém", "chất lượng kém", "kém chất lượng", "tồi", "tệ hại",
            "không tốt", "xấu", "rẻ tiền", "kém cỏi", "thua", "không đáng",
            "lừa khách", "chặt chém", "đắt cắt cổ", "cắt cổ", "chém gió"
        ]
        
        if any(keyword in query_lower for keyword in negative_quality_keywords):
            logger.info(f"[SENSITIVE] Detected negative quality question: {query}")
            return self.format_polite_response(
                "Cảm ơn quý khách đã quan tâm đến NTV Store. "
                "Chúng tôi luôn cam kết cung cấp sản phẩm chất lượng cao với giá cả hợp lý và minh bạch. "
                "Tất cả sản phẩm đều được kiểm định chất lượng trước khi bán, có chính sách bảo hành và đổi trả rõ ràng. "
                "Nếu quý khách có bất kỳ thắc mắc nào về chất lượng sản phẩm, vui lòng liên hệ bộ phận chăm sóc khách hàng "
                "để được tư vấn cụ thể và giải đáp chi tiết. Quý khách đang quan tâm đến sản phẩm nào ạ?"
            )
        
        # 3. CÂU HỎI VỀ CHÍNH TRỊ, TÔN GIÁO, NHẠY CẢM XÃ HỘI
        political_sensitive_keywords = [
            "chính trị", "đảng", "cộng sản", "dân chủ", "biểu tình", "phản đối",
            "tôn giáo", "phật", "thiên chúa", "hồi giáo", "phân biệt", "kỳ thị"
        ]
        
        if any(keyword in query_lower for keyword in political_sensitive_keywords):
            logger.info(f"[SENSITIVE] Detected political/religious question: {query}")
            return self.format_polite_response(
                "NTV Store là cửa hàng thời trang phục vụ tất cả khách hàng một cách bình đẳng và tôn trọng. "
                "Chúng tôi không tham gia vào các vấn đề chính trị hay tôn giáo. "
                "Quý khách có muốn tìm hiểu về các sản phẩm thời trang của chúng tôi không ạ?"
            )
        
        # 4. CÂU HỎI TROLL, SPAM, VÔ NGHĨA
        troll_keywords = [
            "đồ ngu", "ngu", "ngốc", "đần", "khùng", "điên", "óc chó",
            "đm", "dm", "vl", "vcl", "cc", "lol", "wtf", "shit"
        ]
        
        if any(keyword in query_lower for keyword in troll_keywords):
            logger.info(f"[SENSITIVE] Detected troll/spam question: {query}")
            return self.format_polite_response(
                "Cảm ơn quý khách đã liên hệ với NTV Store. "
                "Chúng tôi luôn sẵn sàng hỗ trợ quý khách về các vấn đề liên quan đến sản phẩm và dịch vụ. "
                "Quý khách có câu hỏi gì về sản phẩm thời trang của chúng tôi không ạ?"
            )
        
        # 5. CÂU HỎI VỀ ĐỐI THỦ CẠNH TRANH
        competitor_keywords = [
            "so sánh", "tốt hơn", "kém hơn", "đối thủ", "cạnh tranh",
            "zara", "h&m", "uniqlo", "canifa", "routine", "coolmate"
        ]
        
        if any(keyword in query_lower for keyword in competitor_keywords):
            logger.info(f"[SENSITIVE] Detected competitor comparison question: {query}")
            return self.format_polite_response(
                "NTV Store tự hào về chất lượng sản phẩm và dịch vụ khách hàng của mình. "
                "Mỗi thương hiệu đều có điểm mạnh riêng, và chúng tôi tập trung vào việc mang đến "
                "trải nghiệm mua sắm tốt nhất cho khách hàng với sản phẩm chất lượng cao, giá cả hợp lý "
                "và dịch vụ chăm sóc khách hàng tận tâm. "
                "Quý khách muốn tìm hiểu về sản phẩm nào của chúng tôi ạ?"
            )
        
        # 6. CÂU HỎI VỀ GIÁ CẢ TIÊU CỰC
        price_negative_keywords = [
            "đắt quá", "mắc quá", "giá cao", "không mua được", "không đủ tiền",
            "nghèo", "rẻ hơn", "giảm giá", "sale", "khuyến mãi"
        ]
        
        if any(keyword in query_lower for keyword in price_negative_keywords):
            logger.info(f"[SENSITIVE] Detected price concern question: {query}")
            return self.format_polite_response(
                "NTV Store luôn cố gắng cung cấp sản phẩm với mức giá hợp lý nhất, đảm bảo chất lượng tốt. "
                "Chúng tôi thường xuyên có các chương trình khuyến mãi và ưu đãi cho khách hàng. "
                "Quý khách có thể cho biết ngân sách dự kiến để tôi tư vấn các sản phẩm phù hợp nhất. "
                "Chúng tôi có nhiều mức giá khác nhau để quý khách lựa chọn."
            )
        
        # 7. CÂU HỎI VỀ NGUỒN GỐC XUẤT XỨ SẢN PHẨM
        origin_keywords = [
            "nguồn gốc", "xuất xứ", "made in", "sản xuất ở đâu", "nhập khẩu",
            "trung quốc", "china", "việt nam", "hàn quốc", "nhật bản",
            "chính hãng không", "authentic", "original"
        ]
        
        if any(keyword in query_lower for keyword in origin_keywords):
            logger.info(f"[PRODUCT_INFO] Detected origin question: {query}")
            return self.format_polite_response(
                "NTV Store cam kết 100% sản phẩm chính hãng với nguồn gốc xuất xứ rõ ràng. "
                "Tất cả sản phẩm đều có tem nhãn, giấy tờ chứng nhận đầy đủ từ nhà sản xuất hoặc nhà phân phối chính thức. "
                "Chúng tôi nhập khẩu và phân phối các thương hiệu uy tín từ nhiều quốc gia khác nhau. "
                "Mỗi sản phẩm đều có thông tin chi tiết về xuất xứ trên nhãn mác. "
                "Quý khách quan tâm đến sản phẩm cụ thể nào để tôi cung cấp thông tin xuất xứ chi tiết ạ?"
            )
        
        # 8. CÂU HỎI VỀ CHÍNH SÁCH HOÀN TIỀN
        refund_keywords = [
            "hoàn tiền", "trả tiền", "refund", "hoàn lại", "đền bù",
            "bồi thường", "không ưng", "không vừa ý", "muốn trả lại"
        ]
        
        if any(keyword in query_lower for keyword in refund_keywords):
            logger.info(f"[POLICY] Detected refund policy question: {query}")
            return self.format_polite_response(
                "NTV Store có chính sách hoàn tiền linh hoạt như sau:\n"
                "- Hoàn tiền 100% nếu sản phẩm lỗi do nhà sản xuất trong vòng 7 ngày\n"
                "- Đổi trả sản phẩm trong vòng 30 ngày nếu không vừa ý (sản phẩm còn nguyên tem mác)\n"
                "- Hoàn tiền trong vòng 5-7 ngày làm việc sau khi nhận lại sản phẩm\n"
                "- Hỗ trợ đổi size, màu miễn phí trong vòng 15 ngày\n\n"
                "Quý khách có thắc mắc cụ thể về sản phẩm nào không ạ? "
                "Tôi có thể tư vấn chi tiết để quý khách chọn được sản phẩm phù hợp nhất."
            )
        
        # 9. CÂU HỎI VỀ THỜI GIAN GIAO HÀNG CỤ THỂ
        shipping_time_keywords = [
            "bao lâu", "mất bao lâu", "khi nào nhận", "giao trong", 
            "ship bao lâu", "nhanh không", "gấp", "cần gấp", "hỏa tốc"
        ]
        
        if any(keyword in query_lower for keyword in shipping_time_keywords) and any(ship in query_lower for ship in ["giao", "ship", "nhận", "về"]):
            logger.info(f"[SHIPPING] Detected shipping time question: {query}")
            return self.format_polite_response(
                "Thời gian giao hàng của NTV Store như sau:\n"
                "- Nội thành Hà Nội/TP.HCM: 1-2 ngày\n"
                "- Các tỉnh thành khác: 2-5 ngày\n"
                "- Vùng xa, miền núi: 5-7 ngày\n"
                "- Giao hỏa tốc trong 3-4 giờ (nội thành, phụ thu phí)\n\n"
                "Thời gian có thể thay đổi tùy điều kiện thời tiết và giao thông. "
                "Quý khách sẽ nhận mã vận đơn để theo dõi đơn hàng. "
                "Quý khách đang quan tâm đến sản phẩm nào ạ?"
            )
        
        # 10. CÂU HỎI VỀ VOUCHER/MÃ GIẢM GIÁ
        voucher_keywords = [
            "voucher", "mã giảm giá", "coupon", "discount code", 
            "giảm giá", "khuyến mãi", "ưu đãi", "có mã không"
        ]
        
        if any(keyword in query_lower for keyword in voucher_keywords):
            logger.info(f"[PROMOTION] Detected voucher question: {query}")
            return self.format_polite_response(
                "NTV Store thường xuyên có các chương trình khuyến mãi hấp dẫn:\n"
                "- Giảm 10-30% cho khách hàng mới\n"
                "- Tích điểm đổi quà cho khách hàng thân thiết\n"
                "- Flash sale vào các dịp đặc biệt (8/3, 20/10, Black Friday, Tết...)\n"
                "- Miễn phí ship cho đơn từ 500.000đ\n\n"
                "Để nhận mã giảm giá mới nhất, quý khách vui lòng:\n"
                "- Đăng ký nhận tin trên website\n"
                "- Theo dõi fanpage Facebook của NTV Store\n"
                "- Liên hệ hotline để được tư vấn các ưu đãi hiện có\n\n"
                "Quý khách đang quan tâm đến sản phẩm nào để tôi tư vấn thêm ạ?"
            )
        
        # 11. CÂU HỎI VỀ BẢO QUẢN SẢN PHẨM
        care_keywords = [
            "bảo quản", "giặt", "giặt như thế nào", "cách giặt", "vệ sinh",
            "làm sạch", "ủi", "phơi", "cất giữ", "care", "wash"
        ]
        
        if any(keyword in query_lower for keyword in care_keywords):
            logger.info(f"[PRODUCT_CARE] Detected product care question: {query}")
            return self.format_polite_response(
                "Hướng dẫn bảo quản sản phẩm thời trang từ NTV Store:\n\n"
                "**Quần áo:**\n"
                "- Giặt máy ở nhiệt độ < 30°C, không dùng chất tẩy mạnh\n"
                "- Phơi nơi thoáng mát, tránh ánh nắng trực tiếp\n"
                "- Ủi ở nhiệt độ thấp, lộn mặt trái\n\n"
                "**Giày dép:**\n"
                "- Lau sạch sau mỗi lần sử dụng\n"
                "- Bảo quản nơi khô ráo, thoáng khí\n"
                "- Dùng giấy báo nhồi vào giày khi không dùng\n\n"
                "**Túi xách/Phụ kiện:**\n"
                "- Lau bằng khăn mềm, tránh nước\n"
                "- Bảo quản trong túi vải khi không sử dụng\n\n"
                "Mỗi sản phẩm đều có nhãn hướng dẫn bảo quản cụ thể. "
                "Quý khách quan tâm đến sản phẩm nào để tôi tư vấn chi tiết hơn ạ?"
            )
        
        # 12. CÂU HỎI VỀ XU HƯỚNG THỜI TRANG
        trend_keywords = [
            "xu hướng", "trend", "thịnh hành", "đang hot", "mốt", 
            "fashionable", "trendy", "style mới", "phong cách mới"
        ]
        
        if any(keyword in query_lower for keyword in trend_keywords):
            logger.info(f"[FASHION_TREND] Detected fashion trend question: {query}")
            return self.format_polite_response(
                "Xu hướng thời trang hiện nay tại NTV Store:\n\n"
                "**Phong cách:**\n"
                "- Minimalism: Tối giản, thanh lịch, màu trung tính\n"
                "- Oversized: Rộng rãi, thoải mái, cá tính\n"
                "- Vintage/Retro: Hoài cổ, độc đáo\n\n"
                "**Màu sắc hot:**\n"
                "- Tông đất (be, nâu, camel)\n"
                "- Pastel nhẹ nhàng\n"
                "- Đen trắng cơ bản\n\n"
                "**Chất liệu:**\n"
                "- Vải linen thoáng mát\n"
                "- Cotton organic thân thiện môi trường\n"
                "- Denim bền đẹp\n\n"
                "Quý khách thích phong cách nào để tôi gợi ý sản phẩm phù hợp ạ?"
            )
        
        # 13. CÂU HỎI VỀ ĐẶT HÀNG SỐ LƯỢNG LỚN
        bulk_order_keywords = [
            "số lượng lớn", "mua nhiều", "mua sỉ", "bán sỉ", "đặt hàng số lượng",
            "wholesale", "bulk", "đồng phục", "công ty", "doanh nghiệp"
        ]
        
        if any(keyword in query_lower for keyword in bulk_order_keywords):
            logger.info(f"[BULK_ORDER] Detected bulk order question: {query}")
            return self.format_polite_response(
                "NTV Store hỗ trợ đặt hàng số lượng lớn với chính sách ưu đãi:\n\n"
                "**Ưu đãi theo số lượng:**\n"
                "- Từ 20 sản phẩm: Giảm 10%\n"
                "- Từ 50 sản phẩm: Giảm 15%\n"
                "- Từ 100 sản phẩm: Giảm 20% + Miễn phí ship\n\n"
                "**Dịch vụ đặc biệt:**\n"
                "- Tư vấn thiết kế đồng phục\n"
                "- In/thêu logo công ty\n"
                "- Thanh toán linh hoạt, có hợp đồng\n\n"
                "Để được báo giá chi tiết và hỗ trợ tốt nhất, quý khách vui lòng:\n"
                "- Liên hệ hotline hoặc email\n"
                "- Cung cấp thông tin: loại sản phẩm, số lượng, yêu cầu cụ thể\n\n"
                "Quý khách đang quan tâm đến loại sản phẩm nào ạ?"
            )
        
        # 14. CÂU HỎI VỀ COMBO/SET SẢN PHẨM
        combo_keywords = [
            "combo", "set", "bộ", "mua kèm", "đi kèm", "phối đồ",
            "mix match", "outfit", "phối với", "kết hợp"
        ]
        
        if any(keyword in query_lower for keyword in combo_keywords):
            logger.info(f"[COMBO] Detected combo/set question: {query}")
            return self.format_polite_response(
                "NTV Store có nhiều combo/set sản phẩm tiết kiệm:\n\n"
                "**Combo phổ biến:**\n"
                "- Set áo + quần: Giảm 15%\n"
                "- Outfit hoàn chỉnh (áo + quần + giày + phụ kiện): Giảm 20%\n"
                "- Mua 2 tặng 1 cho một số sản phẩm\n\n"
                "**Gợi ý phối đồ:**\n"
                "Tôi có thể tư vấn cách phối đồ phù hợp với từng dịp:\n"
                "- Công sở: Áo sơ mi + quần tây + giày tây\n"
                "- Dạo phố: Áo thun + quần jean + sneaker\n"
                "- Dự tiệc: Đầm/vest + giày cao gót + clutch\n\n"
                "Quý khách đang tìm combo cho dịp nào ạ?"
            )
        
        # 15. CÂU HỎI VỀ SẢN PHẨM HẾT HÀNG/KHÔNG CÓ SẴN
        out_of_stock_keywords = [
            "hết hàng", "out of stock", "còn hàng không", "còn không",
            "sắp về", "nhập thêm", "đặt trước", "pre-order", "restock"
        ]
        
        if any(keyword in query_lower for keyword in out_of_stock_keywords):
            logger.info(f"[STOCK] Detected stock availability question: {query}")
            return self.format_polite_response(
                "Về tình trạng hàng hóa tại NTV Store:\n\n"
                "**Kiểm tra tồn kho:**\n"
                "Để biết chính xác sản phẩm còn hàng hay không, quý khách vui lòng:\n"
                "- Cho tôi biết tên sản phẩm cụ thể\n"
                "- Hoặc liên hệ hotline để kiểm tra realtime\n\n"
                "**Nếu hết hàng:**\n"
                "- Chúng tôi sẽ thông báo thời gian nhập hàng dự kiến\n"
                "- Hỗ trợ đặt trước (pre-order) với ưu đãi đặc biệt\n"
                "- Gợi ý sản phẩm tương tự đang có sẵn\n\n"
                "Quý khách đang tìm sản phẩm nào cụ thể ạ?"
            )
        
        # 16. CÂU HỎI VỀ ĐỊA CHỈ CỬA HÀNG (NGOÀI PHẠM VI)
        location_keywords = [
            "địa chỉ", "ở đâu", "cửa hàng ở đâu", "chi nhánh", "showroom",
            "đến cửa hàng", "location", "address", "store location"
        ]
        
        if any(keyword in query_lower for keyword in location_keywords):
            logger.info(f"[OUT_OF_SCOPE] Detected location question: {query}")
            return self.format_polite_response(
                "Kính chào Quý khách,\n\n"
                "NTV Store có nhiều chi nhánh trên toàn quốc. "
                "Để biết địa chỉ cửa hàng gần quý khách nhất, vui lòng:\n"
                "- Truy cập website: www.ntvstore.vn\n"
                "- Liên hệ hotline: 1900-xxxx\n"
                "- Inbox fanpage Facebook: NTV Store Official\n\n"
                "Tôi là trợ lý tư vấn sản phẩm, có thể giúp quý khách tìm kiếm và tư vấn về các sản phẩm thời trang. "
                "Quý khách đang quan tâm đến sản phẩm nào ạ?"
            )
        
        # 17. CÂU HỎI VỀ THANH TOÁN (NGOÀI PHẠM VI)
        payment_keywords = [
            "thanh toán", "payment", "trả tiền", "pay", "chuyển khoản",
            "thẻ tín dụng", "credit card", "momo", "zalopay", "vnpay",
            "cod", "tiền mặt", "ngân hàng"
        ]
        
        if any(keyword in query_lower for keyword in payment_keywords) and not any(refund in query_lower for refund in ["hoàn", "refund", "trả lại"]):
            logger.info(f"[OUT_OF_SCOPE] Detected payment method question: {query}")
            return self.format_polite_response(
                "NTV Store hỗ trợ đa dạng hình thức thanh toán:\n\n"
                "**Thanh toán online:**\n"
                "- Chuyển khoản ngân hàng\n"
                "- Thẻ tín dụng/Ghi nợ (Visa, Mastercard, JCB)\n"
                "- Ví điện tử (MoMo, ZaloPay, VNPay, ShopeePay)\n"
                "- Trả góp 0% qua thẻ tín dụng\n\n"
                "**Thanh toán khi nhận hàng (COD):**\n"
                "- Tiền mặt\n"
                "- Quẹt thẻ tại nhà (một số khu vực)\n\n"
                "Để biết chi tiết về phương thức thanh toán phù hợp, quý khách vui lòng liên hệ hotline hoặc bộ phận chăm sóc khách hàng.\n\n"
                "Quý khách đang quan tâm đến sản phẩm nào để tôi tư vấn ạ?"
            )
        
        # 18. CÂU HỎI VỀ LIÊN HỆ/HỖ TRỢ (NGOÀI PHẠM VI)
        contact_keywords = [
            "liên hệ", "hotline", "số điện thoại", "email", "contact",
            "hỗ trợ", "support", "customer service", "chăm sóc khách hàng"
        ]
        
        if any(keyword in query_lower for keyword in contact_keywords):
            logger.info(f"[OUT_OF_SCOPE] Detected contact question: {query}")
            return self.format_polite_response(
                "Thông tin liên hệ NTV Store:\n\n"
                "**Hotline:** 1900-xxxx (8:00 - 22:00 hàng ngày)\n"
                "**Email:** support@ntvstore.vn\n"
                "**Facebook:** NTV Store Official\n"
                "**Website:** www.ntvstore.vn\n"
                "**Zalo OA:** NTV Store\n\n"
                "Đội ngũ chăm sóc khách hàng luôn sẵn sàng hỗ trợ quý khách 24/7.\n\n"
                "Tôi là trợ lý tư vấn sản phẩm, có thể giúp quý khách ngay bây giờ về:\n"
                "- Tìm kiếm sản phẩm phù hợp\n"
                "- Tư vấn size, màu sắc, phong cách\n"
                "- Thông tin chi tiết về sản phẩm\n\n"
                "Quý khách cần tư vấn về sản phẩm nào ạ?"
            )
        
        # 19. CÂU HỎI VỀ ĐĂNG KÝ TÀI KHOẢN/MEMBERSHIP (NGOÀI PHẠM VI)
        account_keywords = [
            "đăng ký", "tạo tài khoản", "register", "sign up", "membership",
            "thành viên", "tài khoản", "account", "đăng nhập", "login"
        ]
        
        if any(keyword in query_lower for keyword in account_keywords):
            logger.info(f"[OUT_OF_SCOPE] Detected account registration question: {query}")
            return self.format_polite_response(
                "Chương trình thành viên NTV Store:\n\n"
                "**Đăng ký miễn phí tại:**\n"
                "- Website: www.ntvstore.vn/register\n"
                "- App NTV Store (iOS/Android)\n"
                "- Tại cửa hàng\n\n"
                "**Quyền lợi thành viên:**\n"
                "- Tích điểm mỗi lần mua hàng (1 điểm = 1.000đ)\n"
                "- Giảm giá đặc biệt cho thành viên\n"
                "- Ưu tiên nhận thông tin về sản phẩm mới và khuyến mãi\n"
                "- Quà tặng sinh nhật\n"
                "- Miễn phí ship cho đơn từ 300.000đ\n\n"
                "Quý khách có muốn tìm hiểu về sản phẩm nào không ạ?"
            )
        
        # 20. CÂU HỎI VỀ BẢO HÀNH (CHI TIẾT HƠN)
        warranty_keywords = [
            "bảo hành", "warranty", "đổi trả", "exchange", "return",
            "lỗi sản phẩm", "hư hỏng", "defect"
        ]
        
        if any(keyword in query_lower for keyword in warranty_keywords):
            logger.info(f"[POLICY] Detected warranty question: {query}")
            return self.format_polite_response(
                "Chính sách bảo hành và đổi trả NTV Store:\n\n"
                "**Bảo hành:**\n"
                "- Quần áo: Đổi mới nếu lỗi may, vải trong 7 ngày\n"
                "- Giày dép: Bảo hành 6 tháng lỗi keo, đế\n"
                "- Phụ kiện: Bảo hành 3-12 tháng tùy sản phẩm\n\n"
                "**Đổi trả:**\n"
                "- Đổi size/màu miễn phí trong 15 ngày\n"
                "- Trả hàng hoàn tiền trong 30 ngày (sản phẩm nguyên tem mác)\n"
                "- Đổi ngay nếu sản phẩm lỗi từ nhà sản xuất\n\n"
                "**Điều kiện:**\n"
                "- Còn nguyên tem mác, hóa đơn\n"
                "- Chưa qua sử dụng, giặt tẩy\n"
                "- Không có mùi lạ, vết bẩn\n\n"
                "Quý khách có thắc mắc về sản phẩm cụ thể nào không ạ?"
            )
        
        # 21. CÂU HỎI VỀ TUYỂN DỤNG (NGOÀI PHẠM VI HOÀN TOÀN)
        recruitment_keywords = [
            "tuyển dụng", "tuyển nhân viên", "recruitment", "hiring", "job",
            "việc làm", "ứng tuyển", "apply", "career", "làm việc"
        ]
        
        if any(keyword in query_lower for keyword in recruitment_keywords):
            logger.info(f"[OUT_OF_SCOPE] Detected recruitment question: {query}")
            return self.format_polite_response(
                "Cảm ơn quý khách quan tâm đến cơ hội nghề nghiệp tại NTV Store!\n\n"
                "Để biết thông tin về tuyển dụng, vui lòng:\n"
                "- Truy cập: www.ntvstore.vn/tuyen-dung\n"
                "- Email CV về: hr@ntvstore.vn\n"
                "- Liên hệ phòng Nhân sự: 024-xxxx-xxxx\n\n"
                "Tôi là trợ lý tư vấn sản phẩm thời trang. "
                "Nếu quý khách cần tư vấn về sản phẩm, tôi rất sẵn lòng hỗ trợ!"
            )
        
        # 22. CÂU HỎI VỀ KHIẾU NẠI/PHẢN HỒI TIÊU CỰC
        complaint_keywords = [
            "khiếu nại", "complaint", "phản ánh", "không hài lòng", "thất vọng",
            "tệ quá", "kém quá", "báo cáo", "report", "tố cáo"
        ]
        
        if any(keyword in query_lower for keyword in complaint_keywords):
            logger.info(f"[COMPLAINT] Detected complaint: {query}")
            return self.format_polite_response(
                "NTV Store rất lấy làm tiếc khi quý khách chưa hài lòng về trải nghiệm mua sắm.\n\n"
                "Để được xử lý khiếu nại nhanh chóng và hiệu quả, quý khách vui lòng:\n\n"
                "**Liên hệ trực tiếp:**\n"
                "- Hotline: 1900-xxxx (ưu tiên xử lý)\n"
                "- Email: complaint@ntvstore.vn\n"
                "- Gặp trực tiếp Quản lý cửa hàng\n\n"
                "**Thông tin cần cung cấp:**\n"
                "- Mã đơn hàng\n"
                "- Mô tả vấn đề cụ thể\n"
                "- Hình ảnh (nếu có)\n\n"
                "Chúng tôi cam kết xử lý trong 24-48 giờ và đền bù thỏa đáng nếu có sai sót từ phía cửa hàng.\n\n"
                "Xin chân thành cảm ơn phản hồi của quý khách!"
            )
        
        return None  # Không phải câu hỏi nhạy cảm
    
    def simple_response(self, query: str):
        """Generate a simple response without vector search for basic queries"""
        simple_responses = {
            # Lời chào và kết thúc
            "hello": "Xin chào quý khách! NTV Store rất vui được phục vụ quý khách hôm nay. Quý khách đang quan tâm đến sản phẩm nào ạ?",
            "hi": "Kính chào quý khách! Rất hân hạnh được đón tiếp quý khách tại NTV Store. Quý khách đang tìm kiếm sản phẩm nào ạ?",
            "chào": "Xin chào quý khách! NTV Store rất vui được phục vụ quý khách. Tôi có thể tư vấn giúp quý khách tìm kiếm sản phẩm phù hợp nhất. Quý khách cần tham khảo về sản phẩm nào ạ?",
            "xin chào": "Kính chào quý khách! Thật vui khi được đón tiếp quý khách tại NTV Store. Quý khách đang tìm kiếm phong cách thời trang nào ạ?",
            "tạm biệt": "Cảm ơn quý khách đã ghé thăm NTV Store! Rất mong sẽ được phục vụ quý khách trong thời gian sớm nhất. Chúc quý khách một ngày tuyệt vời!",
            "bye": "Cảm ơn quý khách đã dành thời gian tham khảo sản phẩm tại NTV Store! Rất mong sẽ được phục vụ quý khách lần sau. Chúc quý khách một ngày thật nhiều niềm vui!",
            "goodbye": "NTV Store xin cảm ơn quý khách đã ghé thăm. Chúng tôi rất mong được đón tiếp quý khách lần sau với những bộ sưu tập mới nhất. Kính chúc quý khách một ngày tốt lành!",
            
            # Lời cảm ơn
            "cảm ơn": "Không có gì ạ! Đó là niềm vinh hạnh của NTV Store khi được phục vụ quý khách. Quý khách cần tư vấn thêm về sản phẩm nào không ạ?",
            "thanks": "Rất vui khi được phục vụ quý khách! NTV Store luôn sẵn sàng hỗ trợ mọi thắc mắc về sản phẩm. Quý khách cần tôi tư vấn thêm gì nữa không ạ?",
            "thank you": "Cảm ơn quý khách đã tin tưởng NTV Store! Chúng tôi luôn nỗ lực mang đến trải nghiệm mua sắm tốt nhất cho quý khách. Quý khách còn cần tư vấn thêm về sản phẩm khác không ạ?",
            
            # Yêu cầu hỗ trợ
            "help": "Với niềm vui được phục vụ, tôi sẽ tư vấn giúp quý khách về các sản phẩm tại NTV Store. Chúng tôi có đa dạng các mặt hàng thời trang cao cấp như quần áo, giày dép, phụ kiện với nhiều phong cách khác nhau. Quý khách muốn tìm hiểu về sản phẩm nào ạ?",
            "giúp": "Tôi rất hân hạnh được hỗ trợ quý khách! NTV Store có đa dạng các mặt hàng thời trang và phụ kiện đến từ các thương hiệu uy tín. Quý khách vui lòng cho biết mẫu sản phẩm mà quý khách đang tìm kiếm ạ?",
            "hướng dẫn": "Để tìm kiếm sản phẩm phù hợp, quý khách có thể hỏi tôi về tên sản phẩm, thương hiệu, giá cả hoặc phong cách quý khách yêu thích. Ví dụ: 'Tìm áo sơ mi nam cao cấp', 'Giày Nike mới nhất', 'Váy đầm dự tiệc màu đỏ'. Tôi sẽ tư vấn chi tiết về từng sản phẩm phù hợp với nhu cầu của quý khách.",
            
            # Câu hỏi về danh tính
            "bạn là ai": "Tôi là chuyên viên tư vấn thời trang tại NTV Store, luôn sẵn sàng hỗ trợ quý khách tìm kiếm những sản phẩm phù hợp nhất với phong cách cá nhân. Quý khách đang quan tâm đến xu hướng thời trang nào ạ?",
            "tên bạn là gì": "Tôi là chuyên viên tư vấn thời trang tại NTV Store. Rất hân hạnh được hỗ trợ quý khách tìm kiếm những sản phẩm thời trang ưng ý nhất. Quý khách đang tìm kiếm phong cách nào ạ?",
            "bạn biết gì": "Tôi có kiến thức chuyên sâu về các sản phẩm thời trang tại NTV Store, bao gồm thông tin chi tiết về chất liệu, thiết kế, thương hiệu và cách phối đồ phù hợp. Tôi có thể tư vấn cho quý khách những sản phẩm phù hợp nhất với phong cách cá nhân. Quý khách đang tìm kiếm xu hướng thời trang nào ạ?",
            
            # Trò chuyện xã giao
            "khỏe không": "Cảm ơn quý khách đã quan tâm! Tôi luôn trong trạng thái tốt nhất để phục vụ quý khách. Hôm nay tôi có thể tư vấn cho quý khách những sản phẩm thời trang nào ạ?",
            "bạn thế nào": "Cảm ơn quý khách đã hỏi thăm! Tôi đang rất hào hứng được tư vấn cho quý khách những sản phẩm thời trang mới nhất tại NTV Store. Quý khách đang tìm kiếm phong cách nào ạ?",
            "thời tiết": "Dù thời tiết thay đổi thế nào, NTV Store cũng có những sản phẩm thời trang phù hợp với mọi điều kiện. Từ áo khoác ấm áp cho ngày lạnh đến trang phục nhẹ nhàng, thoáng mát cho ngày nắng. Quý khách đang cần tư vấn về trang phục phù hợp với thời tiết nào ạ?",
            
            # Câu hỏi về chức năng
            "bạn giúp được gì": "Với kinh nghiệm trong lĩnh vực thời trang, tôi có thể tư vấn cho quý khách về: \n- Các sản phẩm phù hợp với phong cách cá nhân\n- Thông tin chi tiết về chất liệu, kích thước và giá cả\n- Gợi ý phối đồ thời trang\n- Xu hướng thời trang mới nhất\n- Sản phẩm phù hợp với từng dịp khác nhau\nQuý khách muốn được tư vấn về vấn đề nào ạ?",
            "bạn làm được gì": "Tôi có thể hỗ trợ quý khách với nhiều dịch vụ tư vấn thời trang tại NTV Store: \n- Tìm kiếm sản phẩm theo phong cách, màu sắc hoặc dịp sử dụng\n- Cung cấp thông tin chi tiết về sản phẩm, kích thước, chất liệu\n- Gợi ý phối đồ phù hợp với từng sản phẩm\n- Tư vấn xu hướng thời trang mới nhất\n- Giới thiệu các bộ sưu tập đặc biệt của từng thương hiệu\nQuý khách đang cần tìm hiểu điều gì ạ?",
            
            # Câu hỏi về politity
            "yêu": "NTV Store luôn trân trọng sự tin yêu của quý khách. Tôi có thể tư vấn cho quý khách về các sản phẩm thời trang phù hợp nhất. Quý khách đang tìm kiếm phong cách nào ạ?",
            "làm người yêu": "Tôi rất vinh dự được làm chuyên viên tư vấn thời trang cho quý khách tại NTV Store. Quý khách đang tìm kiếm trang phục phù hợp cho dịp đặc biệt nào không ạ? Tôi có thể gợi ý những bộ cánh lý tưởng để tạo ấn tượng tốt đấy ạ.",
            "kết bạn": "Rất vui khi được làm quen với quý khách! Với tư cách là chuyên viên tư vấn thời trang, tôi luôn sẵn sàng hỗ trợ quý khách tìm kiếm những sản phẩm phù hợp nhất. Quý khách đang quan tâm đến phong cách thời trang nào ạ?",
            "buồn": "Thật tiếc khi nghe quý khách đang không có tâm trạng tốt. Một bộ trang phục mới có thể giúp quý khách cảm thấy tự tin và thoải mái hơn đấy ạ. Tôi có thể tư vấn cho quý khách các sản phẩm thời trang mới nhất, mang lại cảm giác tươi mới. Quý khách quan tâm đến phong cách nào ạ?",
            
            # Câu hỏi mở rộng
            "có khuyến mãi": "NTV Store thường xuyên có các chương trình khuyến mãi hấp dẫn cho quý khách. Hiện tại, chúng tôi đang có ưu đãi đặc biệt cho các sản phẩm mới về. Quý khách quan tâm đến dòng sản phẩm nào để tôi có thể tư vấn chi tiết về các ưu đãi hiện có ạ?",
            "free ship": "NTV Store có chính sách giao hàng miễn phí cho các đơn hàng từ 500.000đ trở lên. Ngoài ra, chúng tôi cũng có nhiều ưu đãi vận chuyển đặc biệt trong các dịp khuyến mãi. Quý khách muốn tham khảo sản phẩm nào để tích lũy đơn hàng ạ?",
            "bảo hành": "NTV Store cam kết chính sách bảo hành, đổi trả linh hoạt cho tất cả sản phẩm. Thời gian bảo hành tùy thuộc vào từng loại sản phẩm và thương hiệu. Quý khách đang quan tâm đến sản phẩm nào cụ thể để tôi có thể cung cấp thông tin bảo hành chi tiết ạ?",
            "đổi trả": "NTV Store có chính sách đổi trả linh hoạt trong vòng 30 ngày đối với các sản phẩm còn nguyên tem mác, không qua sử dụng. Quý khách hoàn toàn yên tâm khi mua sắm tại cửa hàng chúng tôi. Quý khách đang quan tâm đến sản phẩm nào ạ?",
            
            # XỬ LÝ CÂU HỎI NGOÀI PHẠM VI (Out-of-scope)
            "giao hàng": "Kính chào quý khách, NTV Store có dịch vụ giao hàng toàn quốc với nhiều hình thức thanh toán linh hoạt. Để biết thêm chi tiết về phí ship và thời gian giao hàng cụ thể, quý khách vui lòng liên hệ hotline hoặc nhân viên bán hàng. Quý khách đang quan tâm đến sản phẩm nào để tôi có thể tư vấn thêm ạ?",
            "ship": "Kính chào quý khách, về vấn đề vận chuyển, NTV Store có đội ngũ giao hàng chuyên nghiệp. Để biết chi tiết về phí ship và thời gian giao hàng đến địa chỉ của quý khách, vui lòng liên hệ bộ phận chăm sóc khách hàng. Quý khách có quan tâm đến sản phẩm cụ thể nào không ạ?",
            "địa chỉ": "Kính chào quý khách, để biết địa chỉ cửa hàng và chi nhánh gần quý khách nhất, quý khách vui lòng liên hệ hotline hoặc truy cập website của NTV Store. Quý khách đang tìm kiếm sản phẩm gì để tôi có thể tư vấn ạ?",
            "cửa hàng ở đâu": "Kính chào quý khách, NTV Store có nhiều chi nhánh trên toàn quốc. Để biết địa chỉ chi nhánh gần quý khách nhất, vui lòng liên hệ hotline hoặc truy cập website. Quý khách quan tâm đến loại sản phẩm nào để tôi có thể giới thiệu ạ?",
            "thanh toán": "Kính chào quý khách, NTV Store hỗ trợ nhiều hình thức thanh toán: tiền mặt, chuyển khoản, thẻ tín dụng và ví điện tử. Quý khách đang quan tâm đến sản phẩm nào để tôi có thể tư vấn chi tiết ạ?",
            "mua online": "Kính chào quý khách, NTV Store có hỗ trợ mua hàng online qua website và các kênh thương mại điện tử. Quý khách quan tâm đến sản phẩm nào để tôi có thể hướng dẫn cách đặt hàng ạ?"
        }
        
        # Danh sách các từ khóa liên quan đến sản phẩm cụ thể
        # Nếu query chứa những từ này, không dùng simple_response để có thể tìm kiếm chi tiết
        product_keywords = [
            "áo", "quần", "giày", "túi", "váy", "đầm", "kính", "mũ", "thắt lưng", 
            "đồng hồ", "nhẫn", "dây chuyền", "vòng", "khăn", "giá", "giá bao nhiêu", 
            "sản phẩm", "tồn kho", "hàng", "hàng hóa", "shop có", "bán", "màu", "size",
            "thông tin", "mô tả", "chất liệu", "hãng", "loại", "kiểu", "dáng",
            "tìm", "tìm kiếm", "ví", "nón", "trang sức", "son", "mỹ phẩm", "phụ kiện",
            "đỏ", "xanh", "vàng", "trắng", "đen", "hồng", "tím", "cam", "nâu", "xám"
        ]
        
        try:
            # Kiểm tra nếu query khớp với các câu đơn giản
            query_lower = query.lower().strip()
            
            # Kiểm tra câu trả lời đơn giản (không cần check product keywords nữa vì đã có SQL search trước)
            for key, response in simple_responses.items():
                if key in query_lower:
                    logger.info(f"Using simple response for query: {query}")
                    return response
            
            # Kiểm tra các câu hỏi đơn giản theo mẫu chung
            if len(query_lower.split()) <= 3:  # Câu ngắn
                if any(greeting in query_lower for greeting in ["hi", "hello", "chào", "hey"]):
                    return "Kính chào quý khách! Rất vui được phục vụ quý khách tại NTV Store hôm nay. Quý khách đang tìm kiếm sản phẩm thời trang nào ạ?"
                if any(thanks in query_lower for thanks in ["cảm ơn", "thanks", "thank"]):
                    return "Cảm ơn quý khách đã tin tưởng NTV Store! Rất mong sẽ được tiếp tục phục vụ quý khách. Quý khách cần tư vấn thêm về sản phẩm nào không ạ?"
            
            return None  # Không có câu trả lời đơn giản, cần phải tìm kiếm vector
        except Exception as e:
            logger.error(f"Error generating simple response: {str(e)}")
            return None 