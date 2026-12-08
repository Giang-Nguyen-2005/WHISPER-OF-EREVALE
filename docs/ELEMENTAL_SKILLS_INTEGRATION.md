# Bộ skill nguyên tố trong GroundCleanA

> Đây là mốc trước tiến hóa. Bản 02/12 bổ sung Snow Queen/Blizzard, Solar Ascension, Echo Lance và vùng hút cháy; [thông số và luồng code mới](ASCENSION_INTEGRATION.md).

Ngày 01/12/2026. Scene: `Assets/_Game/Scenes/SampleScene_GroundCleanA.unity`. Điều khiển vẫn là giữ chuột trái bắn súng, nhấn chuột phải đâm giáo. Skill tự động mở và nâng cấp qua thẻ trong lượt chơi.

## Khác biệt chính

| Nhánh | Trước | Hiện tại |
|---|---|---|
| Băng | Asset Nova chưa tích hợp | Tinh Linh Tuyết v2: Idle/Cast, gió tuyết có hướng, làm chậm/đóng băng và giáo phá băng |
| Trọng lực | Asset ngoài Unity | Gravity v2: hút địch trong vùng elip trên mặt đất, nối Well sang Collapse và gây damage tại frame impact |
| Sét | Smite đơn, nhánh chain còn TODO và thẻ cuối thiếu dữ liệu | Sét dùng ChainBolt/ShockHit, nối mục tiêu, khử collider trùng và có thẻ Chain Lightning hợp lệ |
| Lửa | Thêm cầu lửa quanh người | Orbit cấp 3 gây cháy, cấp 5 cho địch đang cháy nổ khi chết |
| Trúng đạn | Không có GunHit mới | Đạn súng thường phát GunHit khi chạm mục tiêu |

Đã import 11 effect từ lab; PNG/JSON nguồn được giữ nguyên. FrostNova và Gravity v1 không được dùng trong scene này. Clip nhiều hàng, pivot lệch tâm, alpha và Core/Glow đều lấy theo metadata; Core Point, Glow Bilinear/additive. Gravity nằm dưới actor; tinh linh và các đòn phép nằm trên actor.

## Nâng cấp để chơi thử

**Snow Spirit** có 5 cấp:

1. Tự thổi gió vào mục tiêu gần, ưu tiên địch mang dấu. Cooldown 6s; damage 12; 25% đóng băng 0,8s, nếu không thì chậm 30% trong 2s.
2. Cooldown 5s, damage 16.
3. Hai nhánh gió, damage 20. Một địch chỉ chịu một lần từ cùng đợt thi triển.
4. Damage 24, xác suất đóng băng 35%, thời gian 1,2s.
5. Damage 28. Giáo phá trạng thái đóng băng và tạo IceShatter gây 25 damage lan trong bán kính 1 unit.

Damage chính cộng bonus damage hiện có. Gió dài 3 unit, góc 60 độ mỗi nhánh; hai nhánh cấp 3 lệch ±15 độ. Emit của tinh linh là f5/30 FPS; gió chạm tại f5/30 FPS sau khi phát. Cast kết thúc trở về Idle bằng callback, không làm tinh linh biến mất.

**Gravity Well** có 5 cấp:

1. Cooldown 10s; hút 2s với tốc độ 1,5; Collapse gây 25 damage.
2. Cooldown 8s.
3. Thời gian hút 3s.
4. Tốc độ hút 2,3.
5. Collapse gây 65 damage và thêm một nhịp kéo vào tâm.

Vùng hút là elip bán kính 2,5 × 1,5625 unit, khớp hình mặt đất. Well dài đúng các chu kỳ 1s để chuyển về Collapse tại biên loop; damage Collapse ở f10/30 FPS. Địch bị đóng băng hoặc đang chịu đẩy lùi vẫn ưu tiên trạng thái đó.

**Flame Orbit:** cấp 3 trở lên gây cháy 2s, mỗi 0,5s gây 5 damage. Cấp 5, địch đang cháy chết tạo FlameExplosion gây 35 damage lan bán kính 1,5, tại f3/30 FPS. Đặt cháy trước đòn trực tiếp để cú đánh lửa kết liễu vẫn kích hoạt nổ.

**Storm Call:** giữ chuỗi thẻ hiện tại, thêm cấp cuối Chain Lightning sau Storm Power. Mỗi tia nối tối đa hai địch tiếp theo trong 2,5 unit. Mỗi địch chỉ nhận một lần trong một lần cast, kể cả có nhiều collider hoặc nhiều tia ban đầu. Damage tại f1/30 FPS; ShockHit chỉ là hình chạm.

## Luồng code để ôn

- `ElementalSkills`: cooldown, chọn địch, tinh linh Idle/Cast, gió, sét nối, Gravity và các phản ứng nổ. `SkillVfxLibrary` giữ prefab, pool tag, duration, delay và điểm phát lấy từ JSON.
- `EnemyElementalState`: đóng băng, làm chậm, cháy và hút. Trạng thái được thêm một lần lên enemy pooled, xóa khi chết/disable/reset/kết thúc lượt.
- `EnemyBase` và `RangedEnemy`: nhường di chuyển/đòn đánh cho khống chế; giảm tốc độ AI khi chậm. `SpawnVersion` ngăn tia sét đang chờ đánh nhầm instance đã tái sử dụng.
- `SpearWeapon`: tiêu thụ dấu Vọng Âm, kích phá băng rồi gây damage trực tiếp. IceShatter có thời điểm damage riêng từ animation.
- `SmiteController` chuyển sang renderer/logic sét mới khi scene có ElementalSkills; scene cũ giữ đường xử lý cũ. `FireballDamage` đặt cháy trước damage trực tiếp.
- `VongAmEffect.PlayThen`: thêm callback hoàn tất để nối Cast về Idle. Chữ ký Play cũ giữ nguyên cho combo và các test trước.
- `ElementalSkillsImporter`: tạo clip/controller/prefab, VFX library, pool và thẻ nâng cấp; menu **Tools > PixelFX > Import Elemental Skills into GroundCleanA**.

Pause giữ cooldown, burn và animation. Kết thúc lượt hủy coroutine/callback đang chờ. Thiếu VFX do pool đầy vẫn có đường timer xử lý damage; các truy vấn mục tiêu khử collider trùng. Súng và giáo vẫn giữ quy tắc chuột trái/phải đã có.

## Kiểm tra và giới hạn

Unity PlayMode đạt **41/41**, gồm 33 kiểm tra cũ và 8 kiểm tra mới: metadata/clip/thẻ thực tế, Snow emit và hit trùng, khống chế và reset, Gravity/AI/biên elip, burn và death explosion, giáo phá băng, sét khi pool đầy, pause/kết thúc/restart. Thẻ Chain Lightning đã được kiểm tra cả điều kiện mở sau `smite_4` và thao tác chọn thẻ thực tế. Kết quả: `Logs/ElementalSkills-playmode-final-results.xml`.

Build Windows thành công, 0 lỗi; scene và prefab không có missing script. Log: `Logs/ElementalSkills-build-final.log`. Đối chiếu hash xác nhận 31 file PNG/JSON nguồn nguyên byte; scene gốc, map prefab và tám clip giáo gốc được giữ nguyên. Ảnh bên dưới được render từ camera Unity trong scene, không phải preview lab.

Chưa có lượt chơi cân bằng bằng input thật hoặc số đo Profiler. Thông số trên là bản đầu để chơi thử; đợt này tập trung skill/VFX/nâng cấp, chưa đổi nhịp wave, thêm boss hoặc sảnh/shop.

![Tinh linh và gió tuyết](ElementalSkills/snow-spirit-wind.png)

![Gravity Well trong scene](ElementalSkills/gravity-well.png)
