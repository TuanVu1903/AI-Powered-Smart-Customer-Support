from pydantic import BaseModel
from typing import List, Optional, Dict, Any

class RAGDocument(BaseModel):
    """Document with embeddings for RAG system"""
    id: str
    content: str
    metadata: Dict[str, Any] = {}
    embedding: Optional[List[float]] = None

class Product(BaseModel):
    """Model hàng hóa từ bảng HangHoa trong FASHIONTMDT"""
    id: str
    ma_hang_hoa: str  # MaHangHoa
    ten_hang_hoa: str  # TenHangHoa
    mo_ta: str  # MoTa
    gia_ban: float  # GiaBan
    don_vi_tinh: str  # DonViTinh
    hinh_anh: str  # URLHinhAnhChinh
    danh_gia: str  # DanhGia
    id_nhom_hang: str  # idNhomHang
    attributes: Dict[str, Any] = {}
    
    def to_rag_document(self) -> RAGDocument:
        """Chuyển hàng hóa thành RAG document để embedding"""
        content = f"""Tên hàng hóa: {self.ten_hang_hoa}
Mô tả: {self.mo_ta}
Giá bán: {self.gia_ban} VNĐ
Đơn vị tính: {self.don_vi_tinh}
Mã hàng hóa: {self.ma_hang_hoa}
Đánh giá: {self.danh_gia}"""

        # Thêm các thuộc tính khác nếu có
        for key, value in self.attributes.items():
            content += f"\n{key}: {value}"
        
        return RAGDocument(
            id=self.id,
            content=content,
            metadata={
                "product_id": self.id,
                "product_code": self.ma_hang_hoa,
                "product_name": self.ten_hang_hoa,
                "category_id": self.id_nhom_hang,
                "price": self.gia_ban,
                "image_url": self.hinh_anh
            }
        )

class ChatRequest(BaseModel):
    """Chat request from user"""
    query: str

class ChatResponse(BaseModel):
    """Chat response to user"""
    answer: str

class AdminAuth(BaseModel):
    """Admin authentication data"""
    username: str
    password: str

class BodyMeasurements(BaseModel):
    """Thông tin số đo cơ thể để thử đồ chính xác"""
    height: Optional[float] = None  # Chiều cao (cm)
    weight: Optional[float] = None  # Cân nặng (kg)
    gender: Optional[str] = None  # Giới tính: "male", "female", "other"
    chest: Optional[float] = None  # Vòng ngực (cm)
    waist: Optional[float] = None  # Vòng eo (cm)
    hips: Optional[float] = None  # Vòng mông (cm)
    shoulder_width: Optional[float] = None  # Rộng vai (cm)
    arm_length: Optional[float] = None  # Dài tay (cm)
    leg_length: Optional[float] = None  # Dài chân (cm)
    
    def to_description(self) -> str:
        """Chuyển thông tin số đo thành mô tả cho AI"""
        parts = []
        
        if self.gender:
            gender_map = {"male": "Nam", "female": "Nữ", "other": "Khác"}
            parts.append(f"Giới tính: {gender_map.get(self.gender, self.gender)}")
        
        if self.height:
            parts.append(f"Chiều cao: {self.height}cm")
        
        if self.weight:
            parts.append(f"Cân nặng: {self.weight}kg")
        
        if self.chest:
            parts.append(f"Vòng ngực: {self.chest}cm")
        
        if self.waist:
            parts.append(f"Vòng eo: {self.waist}cm")
        
        if self.hips:
            parts.append(f"Vòng mông: {self.hips}cm")
        
        if self.shoulder_width:
            parts.append(f"Rộng vai: {self.shoulder_width}cm")
        
        if self.arm_length:
            parts.append(f"Dài tay: {self.arm_length}cm")
        
        if self.leg_length:
            parts.append(f"Dài chân: {self.leg_length}cm")
        
        return " | ".join(parts) if parts else "Không có thông tin số đo" 