# Arcane Lance v1 trong GroundCleanA

> Mốc v1 được giữ để tham khảo. Bản đang dùng là Spear Suite v2: tầm 3–6, impact f6/30, duration 20/30 và Thiên Thương impact f15. Xem [báo cáo mới](VISUAL_V2_REPLACEMENT.md).

Ngày 30/11/2026. Scene dùng thử: `Assets/_Game/Scenes/SampleScene_GroundCleanA.unity`. Điều khiển hiện tại: giữ chuột trái bắn súng, nhấn chuột phải đâm giáo; xem [báo cáo điều khiển](MOUSE_COMBAT.md). Combo súng đặt dấu → giáo kích nổ → hộ thân vẫn hoạt động.

## Khác biệt

| Phần | Trước | Sau |
|---|---|---|
| Hình giáo | Hai sprite trắng tô cyan, tồn tại 0,1 giây | Pha lê, rune và dư ảnh từ bộ Arcane Lance v1; 12 frame/30 FPS, 0,4 giây |
| Lớp hình | Một vệt đơn giản | Core Point/alpha và Glow Bilinear/additive, cùng pivot (48,48), PPU 32; Glow opacity 0,7 |
| Tầm trước | 1,5 unit | 2 unit, khớp mũi hình; hitbox 1,8 × 0,65, tâm cách player 1,1 |
| Thời điểm đâm | Callback của clip nhân vật cũ | Animation Event `Impact` của VFX tại frame index 4, tức 0,133333 giây |
| Animation nhân vật | Clip gốc có nhịp chạm riêng và loop | Override riêng tám hướng, không loop, dài 0,4 giây; pose chạm đòn được đưa về cùng thời điểm f4 |
| Hướng | Đọc hướng hiện tại lúc callback | Chốt hướng khi bắt đầu đâm; hình đi theo vị trí player, hitbox dùng cùng hướng |
| Pool đầy | Vệt đơn giản tạo tại runtime | VFX pool 2 instance, tối đa 4; thiếu hình vẫn gây damage sau đúng khoảng delay |

Ở mốc art v1, damage 30, cooldown 0,5 giây, đẩy lùi 0,45 unit/0,18 giây và các thông số Vọng Âm giữ nguyên. Tầm ghi trên là biên hitbox; collider địch giao với biên vẫn được tính trúng.

Ảnh từ camera Unity trong scene thật:

![Arcane Lance trong GroundCleanA](ArcaneLance/Unity-impact.png)

## Luồng code để ôn

1. `SpearWeapon.Attack()` kiểm tra trạng thái, vũ khí và cooldown; lưu `thrustDirection`, kích animation nhân vật rồi lấy `VongAmLance` từ pool.
2. `VongAmEffect.Play()` reset timeline, theo player và giữ rotation của lần đâm. Một Animator điều khiển sprite của cả Core và child Glow nên hai lớp không lệch frame.
3. Event f4 gọi `Impact()` một lần, chuyển tới `SpearWeapon.ResolveHit()`. Animation nhân vật không còn sở hữu callback gây damage trong chế độ này; các clip gốc vẫn dùng đường cũ.
4. `ResolveHit()` dựng overlap box theo hướng đã lưu, loại collider trùng, tiêu thụ dấu trước damage trực tiếp và đẩy địch còn sống. Burst Vọng Âm tiếp tục có event damage riêng tại f2/24 FPS, khoảng 0,0833 giây sau lúc giáo chạm.
5. Event kết thúc trả VFX về pool. Đổi vũ khí, disable hoặc kết thúc lượt hủy đòn đang chờ. Pause giữ nguyên timeline; fallback thiếu VFX cũng chờ theo thời gian gameplay.

## Asset và import

- PNG/JSON được chép nguyên từ `stylized-vfx-lab/public/vong-am-spear-v1` vào `Assets/_Game/Art/PixelFX/ArcaneLance`.
- `ArcaneLanceImporter.cs` đọc rect chữ nhật, pivot lệch tâm, giữ frame cuối trong suốt và tạo clip/controller/prefab/material.
- `ArcaneLanceGlow.shader` dùng URP 2D unlit với blend additive cho dữ liệu straight alpha.
- Animation và override nhân vật sinh vào `Assets/_Game/Animation/Vfx/ArcaneLance`; tám clip giáo gốc không bị sửa.
- Muốn tạo lại: mở GroundCleanA, chọn **Tools > PixelFX > Import Arcane Lance into GroundCleanA**. Menu Vọng Âm cũ đã được chỉnh để không ghi đè tầm giáo mới.

## Kiểm tra

Unity PlayMode đạt **29/29**, ghi tại `Logs/ArcaneLance-playmode-final-results.xml`. Bộ kiểm tra bao phủ frame impact và hai lớp, clip nhân vật, tám hướng, biên tầm, dedup, đẩy lùi, đổi hướng, đổi vũ khí, pause, pool đầy, kết thúc lượt và các luồng survival/Vọng Âm cũ. Ảnh render scene thật ở `Logs/ArcaneLance-Unity`; đã xem ảnh đâm giáo trên nền đất trong scene, Core/Glow không bị lỗi màu hoặc mất sprite.

Đối chiếu SHA-256 xác nhận scene gốc, map prefab và tám clip đâm giáo gốc giữ nguyên. Hai PNG cùng JSON mới khớp từng byte với bản xuất từ lab. Hai lỗi test `phase` trong lab vẫn thuộc bộ Vọng Âm ở dự án riêng đó; bản tích hợp này không sửa lab.

Build Windows thành công: 0 lỗi, 1 warning; kiểm tra scene và các prefab không có missing script. Executable ở `Builds/WhisperOfErevale/WhisperOfErevale.exe`, gói phát hành ở `Builds/WhisperOfErevale-Windows.zip`. Log build: `Logs/ArcaneLance-build-final.log`.

Kiểm tra tự động và ảnh chụp không thay thế việc chơi thử để đánh giá cảm giác lực, âm thanh và cân bằng súng/giáo. Mốc này tích hợp artwork v1, chưa thêm hit-stop hoặc âm thanh mới. Điều khiển chuột phải và cooldown giáo 3 giây được ghi trong [báo cáo tiếp theo](MOUSE_COMBAT.md).
