# Thay giáo v2, Octopath v2 và Mire Warden

Ngày 02/12/2026. Áp dụng vào **SampleScene_GroundCleanA** theo ba gói được chỉ định trong stylized-vfx-lab. Thư viện combat VFX tăng từ 44 lên **48 effect**; boss có thư viện riêng với tám clip thân và một SlamVFX, mỗi clip bốn hướng.

## Khác biệt trước và sau

| Phần | Trước | Sau |
|---|---|---|
| Giáo thường | 16 frame/30 FPS, chạm f5, tự về súng sau 0,533s | 20 frame/30 FPS, chạm f6, tự về súng sau 0,667s; animation nhân vật retime cùng nhịp |
| Giáo cấp 0–1 | Long thu nhỏ | SpearLv1_Thrust phóng đồng đều ×1,2, giữ tầm gameplay 3 |
| Giáo cấp 2 | Long cũ | SpearLv2_Long, tầm 4,5 |
| Giáo cấp 3 | Ba effect riêng | Một SpearLv3_Triple đã vẽ sẵn ba mũi; hitbox vẫn ba nhánh và dedup một hit/enemy |
| Giáo cấp 4–5 | Ba Grand cũ | Ba SpearLv4_Grand riêng ở 0/±15°, mũi phụ ×0,85; giữ tầm chính 6 |
| Thiên Thương | 24 frame, impact f10/30 | Fall/Ground 32 frame, impact f15/30; chỉ Fall sở hữu callback damage |
| Effect nguyên tố | Các bản cũ | FrostWind, GravityWell, GravityCollapse, SolarBurst của octopath-v2 |
| Boss | Sprite slime phóng lớn | Mire Warden mới, bốn hướng và overlay Enraged dưới 50% HP |
| Dậm đất | Damage ngay khi hết windup, impact phase 0,16s | Đợi f3/30 = 0,1s trong SlamImpact; thân và SlamVFX cùng frame, toàn clip 16/30s |
| Boss chết | Kết quả thắng hiện ngay | Chặn gameplay, phát Death 24/30 = 0,8s rồi mới mở kết quả thắng |

Damage/cooldown giáo, điều kiện ba lần đâm trúng để gọi Thiên Thương, HP boss, thời điểm boss xuất hiện, hệ đạn/cộng hưởng và các nâng cấp hiện tại được giữ. Giáo thường có thời gian giữ vũ khí dài hơn để khớp animation mới.

## Các effect Octopath được nhập

- `FrostWind`: thay gió cơ bản cấp 1. Wide/Ascended của cấp cao tiếp tục dùng các assets đã có vì gói này không có bản thay tương ứng.
- `GravityWell` và `GravityCollapse`: dùng vòng/phễu mới, giữ duration, ellipse hút và mốc collapse f10/30. Cộng hưởng tích đạn vẫn phát cùng nhịp Collapse.
- `SolarBurst`: thay hình Burst, giữ mốc f7/30 và radius gameplay 4.
- `SpearThrust_Long`: nhập phiên bản Octopath vào thư viện để làm fallback; nhánh giáo chính ưu tiên bốn effect SpearSuiteV2 theo cấp, tránh dùng lẫn timing 16 frame và 20 frame.

Các bản PNG/JSON cũ vẫn nằm trong thư mục art baseline; nguồn ở lab không bị chỉnh sửa. Chỉ clip/controller/prefab và entry thư viện đang dùng được cập nhật theo bản mới.

## Boss và đồng bộ animation

`BossAnimationLibrary` lưu Sprite theo clip, hướng, FPS, loop và impactFrame. `BossVisualDriver` phát sprite trực tiếp từ dữ liệu đó theo phase của `BossEnemy`; không dùng Animation Event của clip slime cũ để gây damage.

Hướng South/North/East/West dùng hình riêng, không mirror tay đá/tay rễ. Hướng được cập nhật khi đi/đứng và giữ trong các động tác tấn công. Animation windup/recovery được trải theo thời gian phase hiện có; Idle/Walk/Charge chạy loop theo FPS nguồn. Nếu bị freeze/push hoặc pause/chọn thẻ, pose và đồng hồ phase tương ứng dừng.

SlamImpact và SlamVFX cùng đọc tiến độ phase: **f3 là thời điểm damage duy nhất**, không có callback damage thứ hai từ lớp VFX. Có thể né đến trước mốc chạm đất. Recovery vẫn là cửa sổ EXPOSED nhận thêm damage như trước.

Death dùng thời gian thực khi game chuyển Ending. `GameManager` đợi hết 0,8s rồi mới kết thúc lượt và ghi thưởng thắng. Hủy lịch thu hồi boss sau 0,25s của EnemyBase để clip chết không bị cắt.

Prefab mới vẽ thân bằng SpriteRenderer trên root để hit flash/tint nguyên tố hiện có vẫn tác động lên thân mới. Renderer slime con được ẩn; Animator cũ chỉ còn phục vụ các lời gọi logic kế thừa, event tấn công cũ đã bị BossEnemy bỏ qua. Root scale trở về 1 để dùng đúng PPU32 và chiều cao khoảng ba lần nhân vật; circle collider điều chỉnh về radius 0,8, offset (0; 0,85) theo vị trí thân mới.

Các sheet boss rộng 3072px được nhập với max texture 4096, Point, không compression/mipmap, giữ nguyên pivot chân (64;108). Overlay Enraged dùng material Glow, SlamVFX đặt ở lớp mặt đất. Các hướng có cùng pivot để hạn chế trượt vị trí khi đổi pose.

## Luồng code để ôn

1. `VisualV2Importer.Configure`: nhập hai bộ effect, cập nhật pool/library, đặt flag giáo v2, retime tám attack override rồi tạo thư viện/bộ hình boss.
2. `SpearWeapon.SpawnAscendedLance`: chọn effect theo cấp; cấp 3 không phát thêm hai mũi phụ vì đã nằm trong sheet. Một callback của effect chính gọi ba hitbox có chung bộ dedup.
3. `ElementalSkillsImporter`: slice Core/Glow; SkyLanceGround là visual-only dù metadata nguồn chưa có flag này.
4. `BossEnemy`: làm chủ phase, thời gian và hit duy nhất; công bố state/progress/direction cho hình ảnh.
5. `BossVisualDriver`: chọn hướng/frame, overlay Enraged và frame SlamVFX. Boss chết dùng clock riêng để tiếp tục phát trong Ending.
6. `GameManager.NotifyBossDefeated`: chờ Death rồi thực hiện luồng thắng/thưởng cũ.

## Xác nhận và tự chạy

Build Windows thành công, **0 lỗi**, 1 cảnh báo cũ `CS0414` ở WaveSpawner. Preflight xác nhận 48 combat effect, đủ frame cho chín clip/bốn hướng boss và không có missing script trên scene/prefab. Không chạy gameplay, PlayMode, automated test hoặc preview UI.

Bạn ưu tiên thử: các cấp giáo, đặc biệt cấp 3 có đúng ba mũi và một hit/enemy; Thiên Thương chạm f15; boss đổi bốn hướng, chuyển Enraged, né dậm trước f3; pause lúc windup; giết boss giữa lúc có nhiều cộng hưởng và xem đủ Death trước kết quả. Cần tự xác nhận collider mới và phạm vi hình SlamVFX khi chơi thật.

Import lại bằng **Tools > PixelFX > Apply Spear Octopath and Mire Warden v2**. Chạy bước này sau cùng nếu import lại các bộ VFX/encounter cũ. Bản trước nằm ở `Logs/VisualV2-before`, hash raw assets ở `Logs/VisualV2-source-assets.json`, log build cuối ở `Logs/VisualV2-build-final.log`.
