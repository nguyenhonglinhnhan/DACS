XÀ VỆ / SERPENT GUARDIAN — MAP 01: CỔ ĐIỆN ĐẰNG XÀ
Bộ tài nguyên mẫu 1, màu trầm | Unity 6

21 Sprite Sheet PNG RGBA: 16 hoạt ảnh (156 frame), 5 VFX (40 frame).
Tổng 196 frame, mỗi frame 1024 x 1024, 4 cột; 1/2/3/4 hàng theo số frame.
00_Concept: ảnh mẫu 1 gốc (bảng concept không phải sprite sheet).
01_Animations, 02_VFX: PNG đã chuẩn hóa.
03_Documentation: hướng dẫn Unity, cấu hình JSON, báo cáo QA, hình tổng quan.
Editor: script tùy chọn để nhập và slice 21 sheet trong Unity 6.

KẾT QUẢ KIỂM TRA
- Đọc lại 21 PNG thành công, đúng kích thước và RGBA.
- 196/196 ô có hình ảnh; mép 24 px mỗi ô đều Alpha = 0.
- Giữ alpha bán trong suốt của VFX; PNG nén lossless. Việc phóng ảnh nguồn là nội suy,
  không tạo thêm chi tiết gốc và không đồng nghĩa với giữ nguyên từng pixel nguồn.
- Căn tỷ lệ bằng tư thế tham chiếu và giữ tỷ lệ cố định trong mỗi sheet; không kéo giãn riêng từng frame.
- 35 frame thuộc 13 sheet có pixel nguồn alpha >100 chạm mép vùng tách (cảnh báo, không phải tất cả đều lỗi).
  Một số vũ khí/chi tiết vốn sát mép hoặc bị cắt từ ảnh gốc; không tái vẽ phần bị mất.
- Pivot là metadata Unity, không phải thuộc tính PNG. Cấu hình và script đặt Bottom Center
  cho nhân vật + Warning; Center cho VFX 17–20. Chân/đuôi có đệm khoảng 32 px để tránh cắt.
- Defense dùng biến thể trong suốt đầu tiên; Warning dùng biến thể đầu tiên màu trầm.
- Chưa chạy trong Unity Editor: cần kiểm tra chuyển động, va chạm, điểm neo, loop thực tế.

Xem 03_Documentation/Unity_Import_Guide.txt để nhập.
