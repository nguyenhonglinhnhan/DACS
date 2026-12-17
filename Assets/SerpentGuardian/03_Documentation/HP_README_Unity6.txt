XÀ VỆ – SERPENT GUARDIAN | HEALTH BAR UI

6 PNG RGBA, 1282 × 307 px, chung canvas và pivot (0.5, 0.5).
Frame: khung đồng cổ, vảy và ổ ngọc. Background: lòng thanh máu cạn.
Fill: xà khí xanh ngọc từ ảnh mẫu. Damage: xà khí đổi sang đồng vàng trầm để phân biệt sát thương trễ.
Gem: viên ngọc rời. Full: ảnh tham chiếu đầy máu, đã bỏ nền, dùng xem trước, không xếp chồng với 5 lớp động.
Ảnh nguồn phẳng WebP nên Background, Damage và ổ ngọc bên dưới được tái dựng; viền tách thủ công kết hợp mặt nạ pixel, có thể còn sai khác nhỏ ở rìa. Không có dữ liệu lớp gốc để phục hồi chính xác. Không tăng kích thước nguồn.

UNITY 6 (uGUI)
1. Copy thư mục vào Assets. Bảo đảm có Unity UI (uGUI).
2. Chọn 6 PNG: Texture Type Sprite (2D and UI), Sprite Mode Single, Mesh Type Full Rect, Pivot Center, Max Size 2048, Non Power of 2 None (nếu có), Compression None, Alpha Source Input Texture Alpha, Alpha Is Transparency bật, Mip Maps tắt, Filter Mode Bilinear. Apply.
3. Tạo Canvas World Space và một RectTransform con tên HPBar, kích thước 1282 x 307, pivot giữa. Scale cả parent để phù hợp kích thước nhân vật; không scale từng lớp. Ví dụ dùng width 2.5 world units với scale 2.5/1282. Tắt Raycast Target trên toàn bộ Image.
4. Tạo 5 Image con cùng kích thước 1282 x 307, anchoredPosition (0,0), anchors Center, pivot Center. Thứ tự từ dưới lên: Background, Damage, Fill, Frame, Gem. Gán PNG tương ứng; không dùng Full trong stack này. Màu Image trắng, không đặt material additive. Dùng Full riêng khi cần UI tĩnh.
5. Gắn SerpentGuardianHealthBar.cs lên HPBar, kéo Fill, Damage, Gem vào Inspector. Fill và Damage dùng Image Type Filled, Horizontal, Left. Script tự bù khoảng đệm trong PNG: biên thực 161..1167 trên 1282 px, nên 50% HP tương ứng nửa lòng thanh, không phải nửa toàn ảnh. Không trim/slice PNG.
6. Từ script máu của quái gọi healthBar.SetHealth(currentHP, maxHP) khi thay đổi. Khi spawn/pool gọi healthBar.ResetHealth(currentHP, maxHP). Script ẩn HPBar sau khi damage trail cạn (có thể tắt Hide On Death). Nếu dùng UI khi HP = 0, bỏ tùy chọn này.
7. Kiểm tra trên Play Mode ở 100%, 60%, 0% và khi hồi máu. Preview.png mô phỏng 3 trạng thái. Script C# chưa được biên dịch/chạy trực tiếp trong Unity ở đây.
