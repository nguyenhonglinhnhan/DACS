# XÀ VỆ – SERPENT GUARDIAN | Unity 6

## 1. Cài đặt
- Sao lưu project. Mở Unity 6 (2D), cài 2D Sprite và Unity UI (uGUI) qua Window > Package Manager nếu chưa có.
- Giải nén ZIP đầy đủ, chép thư mục Assets/SerpentGuardian vào thư mục Assets của project. Nếu đã có bộ sprite cũ, merge đúng đường dẫn, không tạo Assets/Assets. Xóa/move ra ngoài Assets bản sao SerpentGuardianImporter.cs hoặc SerpentGuardianHealthBar.cs cũ nếu đặt ở thư mục khác (tránh trùng class). Nếu dùng ZIP code-only, cần có sẵn 01_Animations, 02_VFX và sao chép 6 PNG HP vào 04_UI.
- Tạo layer Ground và Enemy trong Tags and Layers. Đặt nền/platform vào Ground, thêm Collider2D. Ground mask chỉ chứa nền/tường, không chứa Player/Enemy.
- Đợi Unity compile không có lỗi; chọn Tools > Serpent Guardian > Build Complete Prefab và xác nhận. Tool chạy importer, kiểm tra 196 tên sprite, tạo 21 AnimationClip, 16 state nhân vật, 5 mảng VFX, settings asset, prefab và UI tự động. Không cần kéo thủ công từng frame. Tạo lại prefab sẽ ghi đè chỉnh sửa prefab; lưu variant riêng nếu đã chỉnh sửa. CombatSettings được giữ.
- Kéo Assets/SerpentGuardian/Generated/SerpentGuardian.prefab vào Scene. Đặt chân quái trên nền. Trong Inspector, chọn Ground Mask đúng layer nếu chưa tự gán. Collider mặc định cao 2.25 và rộng 1.45 world unit, cần căn theo hình thật. VFX và HP UI có offset/scale mặc định có thể tinh chỉnh. Kiểm tra camera, sorting layer và ánh sáng dự án (URP 2D nếu cần chỉnh material).
- Prefab không được dựng sẵn dưới dạng YAML trong ZIP; công cụ Editor tạo nó trên Unity để dùng đúng GUID dự án.

## 2. Thử độc lập trước khi nối Player
1. Tạo GameObject TestPlayer, đặt cách Xà Vệ 2–3 world unit trên cùng mặt đất, gắn SGPlayerBridge và SGTestPlayer. Có thể dùng sprite vuông để nhìn thấy; đặt pivot chân cùng độ cao quái. Không cần Player controller thật cho bài thử.
2. Play. Bảng nút test ở góc trên trái: melee, ranged, heavy knockback, block, dodge, report jump, move, reset HP và lưu/reset AI. Bảng chỉ dành cho thử nghiệm. Khi Player demo chết, bấm reset để thử tiếp.
3. Inspector của SerpentGuardianAI có context menu Test / Take 50 Damage, Knockback, Kill. Quan sát HP, trạng thái và VFX.
4. Khi dùng Player thật, xóa SGTestPlayer; tắt Use Demo Health trong SGPlayerBridge, nối sự kiện On Damage (float) với hàm trừ máu Player, đồng thời gọi SetAlive(false) khi Player chết, SetAlive(true) khi hồi sinh. SGPlayerBridge không thay thế movement/health của Player. Chỉ có một Player active; nếu nhiều target cần mở rộng target selection.

## 3. Tích hợp combat Player thật
```csharp
using SG;
// Gọi đúng một lần khi thực hiện hành động, không gọi mỗi Update.
bridge.SetAttackWindup(true);   // bắt đầu báo hiệu tấn công
bridge.ReportMelee();          // lúc tung đòn; tự tắt windup
// hoặc bridge.ReportRanged();
// nếu hủy đòn: bridge.SetAttackWindup(false);
bridge.ReportJump();
bridge.SetDodging(true);       // đúng cửa sổ bất tử của Player
bridge.SetDodging(false);
bridge.SetBlocking(true);
bridge.SetBlocking(false);
// Khi hitbox hoặc projectile Player xác nhận chạm mục tiêu, mỗi đòn 1 lần:
var guardian = hitCollider.GetComponentInParent<SerpentGuardianAI>();
if (guardian != null) {
    HitResult result = guardian.ReceiveHit(new CombatHit(35, transform.position, 0, false, false));
    // damage, origin, knockback, unblockable, ranged
}
```
Player melee/ranged cần tự đảm bảo không trừ máu nhiều lần vì nhiều collider. Cờ ranged=true cho projectile và origin là vị trí nguồn va chạm thích hợp. Khi dùng projectile thật, bảo đảm chỉ ReportRanged ở thời điểm bắn, không ở mỗi lần va chạm. Player vẫn phải có collider/movement riêng. Damage từ Xà Vệ dùng kiểm tra khoảng cách ngang, chênh cao, hướng, đường nhìn; không phụ thuộc số collider. Đòn skill hiện là hit tức thời theo tầm, VFX minh họa luồng đâm; chưa phải projectile vật lý bay có tốc độ. Có thể thay Strike bằng projectile nếu cần.

## 4. FSM, frame timing và combat
Frame tính từ 1, theo hàng trên trái sang phải. Animator dùng Play trực tiếp; timing do elapsed * fps từ một bảng SGAnimation, không dùng AnimationEvent, không cần thêm trigger. Root motion tắt, Rigidbody2D xử lý vận tốc ngang, không sửa transform scale để đổi hướng. Frame đầu là khởi đầu; callback chỉ thực hiện một lần khi vượt qua frame, kể cả bỏ qua frame vì FPS thấp. Idle/Move loop; các action khác không loop. Die giữ frame cuối. Defense là một lần phòng thủ 8 frame, cửa sổ 3–6; không giữ phòng thủ vô hạn. Parry 3–5 chỉ phản đòn cận chiến từ trước; Dodge 3–6 tránh sát thương. Counter chỉ khả dụng trong thời gian sau khi block/parry và còn ở tầm.

| State | Frames / FPS | Frame tác dụng |
|---|---|---|
| Idle | 8 / 8 | loop |
| Move | 8 / 10 | loop |
| Attack | 8 / 12 | 5 |
| SweepAttack | 8 / 12 | 5 |
| HeavyAttack | 12 / 12 | 8, cảnh báo trước đòn, xuyên block |
| ComboAttack | 16 / 14 | 5,8,13 |
| Defense | 8 / 10 | 3–6 |
| Parry | 8 / 14 | 3–5 |
| CounterAttack | 12 / 14 | 6,9 |
| Dodge | 8 / 14 | 3–6 |
| Hurt | 4 / 12 | giật lùi hình ảnh |
| Knockback | 8 / 12 | vận tốc lùi tới frame 6 |
| Die | 12 / 10 | giữ frame cuối |
| Spawn | 8 / 10 | thức tỉnh |
| Skill | 12 / 12 | 9 |
| SpecialAttack | 16 / 14 | 8,13, cảnh báo trước, đòn cuối xuyên block |

VFX 17 Sweep, 18 Thrust, 19 Defense, 20 Impact, 21 Warning đều dùng mảng sprite 8 frame, SGVfxPlayback tự hủy. Warning loop trong thời gian báo hiệu và bị hủy khi gián đoạn. Các clip VFX được tạo thêm để tiện tái sử dụng, runtime hiện phát bằng SGVfxPlayback. HP gồm Background > Damage > Fill > Frame > Gem; Full là ảnh hoàn chỉnh để tham chiếu, không chồng lên năm lớp động. HP mặc định 600, các damage/cooldown/range đều đề xuất và chỉnh trong CombatSettings.asset. Tất cả số liệu cân bằng chưa được kiểm chứng bằng playtest.

## 5. AI tổng học hành vi qua map
PlayerBehaviorMemory tự tạo một GameObject SharedEnemyLearning, DontDestroyOnLoad. SGPlayerBridge gửi 5 loại sự kiện: cận chiến, tầm xa, né, block, nhảy. Mỗi sự kiện làm decay trọng số cũ 0.94 và cộng 0.06 vào loại mới; giảm ảnh hưởng của dữ liệu ít hơn 20 sự kiện. Đây là tần suất tương đối của sự kiện, không phải xác suất đòn đánh trúng. Mỗi quái lựa chọn action khả dụng theo khoảng cách, threat, cooldown, HP, thói quen và reward. Có 2 context gần/xa và reward EMA theo action; reward + khi đánh trúng/phòng thủ thành công, giảm khi trượt/né hoặc bị gián đoạn. Bonus tối đa +/-0.65 sau đủ số lượt, exploration mặc định 15%, không tự động tăng sát thương hay đọc phím bí mật. Đây là adaptive heuristic + contextual bandit đơn giản, không phải deep learning hoặc tự huấn luyện neural network.

Dữ liệu lưu cục bộ vào Application.persistentDataPath/enemy_behavior_v1.json, tự lưu mỗi 10 giây nếu có thay đổi, khi unload scene, pause/quit. Reset profile khi bắt đầu lượt chơi mới nếu muốn. Hiện một hồ sơ dùng chung toàn game; chưa phân biệt nhiều người chơi/save slot. Khi chuyển map, script cùng namespace SG, cùng enum action có thể gọi `PlayerBehaviorMemory.Ensure().Habit(PlayerHabit.Melee)`, `LearnedBonus(action, far)` và `Record(action, far, reward)`. Quái khác có thể dùng các habit chung, chỉ chia sẻ reward action khi ý nghĩa tương đương. Không có backend hoặc telemetry.

## 6. Checklist kiểm thử trong Unity (chưa thực thi trong môi trường tạo file)
- Console không lỗi; đủ 196 sprites, 21 clips, 16 Animator states; kiểm tra pivot và sprite order.
- Spawn -> Idle, patrol, chase, mất target; kiểm tra tường và mép vực, ground mask.
- Attack/Sweep/Heavy/Combo/Skill/Special gây damage đúng frame và không đánh ngoài hướng/tầm; thử nhiều FPS.
- Defense giảm sát thương, Parry chặn cận chiến trước mặt, Dodge trong cửa sổ, đánh sau lưng bỏ guard; Counter khi còn tầm.
- Hurt/Knockback, ngắt warning khi bị đánh; HP bar giảm đúng, thanh damage trễ, viên ngọc tối; Die không gây thêm damage, giữ frame cuối; nếu muốn pool thì không bật autoDestroyCorpse và gọi Respawn khi object active.
- Thử reset và đổi scene: file JSON tồn tại, habit/reward tiếp tục; profile lỗi không crash; thử reset.
- Kiểm tra 35 frame bị cảnh báo sát biên ảnh nguồn trong QA_Report.csv. Không có phương pháp chuẩn hóa tự khôi phục chi tiết bị cắt. Kiểm tra alpha trên nền sáng/tối. Cần chạy Unity thực tế để xác nhận compile, API package, visual offset, physics và gameplay.

## 7. Tài liệu API tham khảo
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AnimationUtility.SetObjectReferenceCurve.html
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody2D-linearVelocity.html
