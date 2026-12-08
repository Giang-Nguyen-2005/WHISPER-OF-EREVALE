# Vọng Âm trong GroundCleanA

> Phần dưới ghi thông số mốc Vọng Âm đầu tiên. Giáo hiện tại đã được nâng lên Arcane Lance, tầm 2 unit và impact f4/30 FPS; xem [báo cáo cập nhật](ARCANE_LANCE_INTEGRATION.md).

Bản tích hợp ngày 30/11/2026 nối bộ PNG/JSON PixelFX vào gameplay trên `Assets/_Game/Scenes/SampleScene_GroundCleanA.unity`. Combo được mở sẵn để chơi thử: **súng thường đánh dấu → giáo tiêu thụ dấu ấn → nổ lan → nhận hộ thân**.

## Cách thử

1. Mở GroundCleanA, Play, Begin Run và chọn thẻ đầu tiên. Tốc chạy/tốc bắn giúp quan sát combo rõ hơn trong lần thử đầu, vì các phép tự động có thể hạ mục tiêu trước khi giáo tới.
2. Giữ chuột trái bắn bằng súng vào một địch chưa chết. Dấu ấn xanh hiện trên đầu trong 4 giây; bắn tiếp một mục tiêu còn sống sẽ làm mới thời hạn.
3. Nhấn chuột phải đâm giáo vào mục tiêu đó. Giáo tiêu thụ dấu ấn, gây damage trực tiếp và đẩy lùi địch còn sống.
4. Burst nổ tại vị trí được ghi lại lúc đâm. Frame impact gây damage lan và cấp hộ thân nếu đã hết cooldown.
5. Hộ thân chặn một đòn trong cửa sổ ngắn; trúng đòn sẽ phát GuardBreak. HUD góc trên trái báo số địch mang dấu và trạng thái/cooldown hộ thân.

Đạn Awakening, đạn địch, Fireball và Smite không đặt dấu ấn trong bản thử này. Một địch chỉ có một dấu ấn, không cộng stack. Các thẻ nâng cấp mới và wave theo đợt vẫn là phần thiết kế tiếp theo.

## Trước và sau

| Phần | Trước | Sau |
|---|---|---|
| Bộ VFX | PNG/JSON và preview ngoài Unity | 4 texture sliced, 4 AnimationClip, 4 controller, 4 prefab và material unlit |
| Súng thường | Gây damage đơn mục tiêu | Địch còn sống sau phát bắn nhận dấu ấn 4 giây |
| Giáo | Hitbox nhỏ; damage trực tiếp | Tầm trước khoảng 1,5 world unit, đẩy lùi, vệt đâm cyan và khả năng kích nổ |
| Dấu ấn | Chưa có trạng thái gameplay | Một trạng thái trên mỗi enemy; refresh, timeout và cleanup theo vòng đời enemy |
| Nổ lan | Chưa có | Damage tại frame 2/24 FPS, mỗi enemy chỉ nhận một lần từ một vụ nổ |
| Phòng thủ cận chiến | Dựa vào di chuyển và invulnerability sau khi bị thương | Combo thành công cấp một lần chắn damage, cooldown dùng chung trên player |
| Pause/kết thúc | Chưa có các trạng thái Vọng Âm | Thời hạn/cooldown dừng khi pause; impact đang chờ được xử lý sau resume hoặc hủy khi kết thúc |

## Thông số bản đầu

| Thông số | Giá trị |
|---|---|
| Dấu ấn | 1 dấu/địch, tồn tại 4 giây Playing |
| Giáo | Damage 30, cooldown 0,5 giây; hitbox 1,3 × 0,65, tâm cách player 0,85 |
| Tầm trước của hitbox | 0,85 + 1,3/2 = 1,5 world unit, chưa tính phần collider của địch chạm vùng |
| Đẩy lùi | Khoảng 0,45 world unit trong 0,18 giây; AI/contact attack tạm nhường cho trạng thái đẩy |
| Burst | Bán kính 1,25; damage 35 + bonus damage hiện có |
| Impact | Frame index 2 ở 24 FPS = 0,083333 giây sau khi phát Burst |
| Hộ thân | Chặn 1 lần damage, tồn tại tối đa 0,75 giây |
| Cooldown hộ thân | 3 giây tính từ lúc nhận; đổi vũ khí không reset |
| Sau khi đỡ đòn | Dùng invulnerability 0,5 giây hiện có để tránh nhiều callback contact gây damage ngay cùng nhịp |

Với súng gốc 50 damage và một enemy 100 HP: bắn một phát, đâm 30, rồi Burst 35 đủ hạ mục tiêu. Damage lan và khoảng bảo vệ là phần thưởng cho việc áp sát đúng lúc. Những con số này vẫn cần được đánh giá qua chơi thật.

## Đọc code theo luồng

Các đường dẫn bên dưới tương đối với `Assets/_Game`.

### Súng đặt dấu

`Scripts/Combat/GunWeapon.cs` truyền `VongAmCombat` của người bắn vào `Bullet.Init` qua tham số tùy chọn `markSource`. Các bên bắn đạn khác tiếp tục dùng giá trị mặc định null.

`Bullet` gây damage trước. Nếu địch còn sống và có người đặt dấu hợp lệ, bullet gọi `VongAmCombat.ApplyMark`. `Bullet.OnSpawn` luôn xóa owner của lần sử dụng trước; đạn tái sử dụng không được giữ khả năng đánh dấu của người bắn cũ.

`ResonanceMark` được thêm một lần trên instance enemy khi cần, sau đó tồn tại cùng instance trong pool. Nó giữ owner, thời hạn và tham chiếu VFX. VFX đi theo enemy và được đặt cao hơn phần thân để không che sprite. Refresh làm mới thời gian, không tạo thêm dấu hoặc VFX thứ hai.

Enemy chết, bị tắt hoặc reset sẽ xóa dấu, trả VFX và gỡ tham chiếu khỏi danh sách của player.

### Giáo kích nổ

`SpearWeapon.Attack` đánh dấu một đòn đang chờ rồi kích hoạt animation nhân vật. Event `AttackAnimationTrigger` hiện có gọi `OnAnimationAttackEvent`.

Mỗi đòn chỉ nhận một event gây damage. Khi query collider trong hitbox, giáo dùng một tập hợp để mỗi mục tiêu chỉ bị xử lý một lần, kể cả khi enemy có nhiều collider.

Giáo gọi `TryDetonate` **trước** damage trực tiếp: một địch mang dấu có thể chết ngay vì mũi giáo, nhưng combo vẫn phải được ghi nhận. Vị trí nổ được chụp lại ngay lúc đó. Burst không chạy theo địch bị đẩy hoặc theo instance được tái sử dụng.

Enemy còn sống nhận vận tốc đẩy trong một khoảng ngắn. Cả MeleeEnemy và RangedEnemy nhường FixedUpdate cho trạng thái này; AI không được ghi đè vận tốc ngay frame tiếp theo. Một vệt đâm ngắn bằng sprite native hiển thị tầm mới, giữ nguyên artwork nhân vật.

### Impact và hộ thân

`VongAmEffect.Impact` được gọi bởi Animation Event do importer đặt từ JSON. Callback có guard để chỉ chạy một lần. Burst query vùng tròn, lọc layer địch và deduplicate theo `EnemyBase`, sau đó thử cấp hộ thân.

`PlayerHealth.TakeDamage` kiểm tra hộ thân sau các điều kiện game đang Playing, còn sống và chưa invincible. Một đòn bị chắn không trừ HP và không phát hit flash đỏ; GuardLoop được trả về pool, GuardBreak được phát và invulnerability thông thường bắt đầu.

Cooldown ở `VongAmCombat` trên player, tách khỏi `Setup` vũ khí. Kích nổ nhiều địch trong một đòn không tạo thêm lớp chắn trong lúc cooldown còn chạy.

## Importer và asset sinh ra

`Editor/VongAmImporter.cs` có hai menu:

- **Tools > PixelFX > Import Vong Am Assets**: đọc PNG/JSON, cấu hình import, slice và tạo clip/controller/prefab.
- **Tools > PixelFX > Configure Open GroundCleanA for Vong Am**: gắn component, pool và cấu hình giáo vào đúng scene đang mở. Menu yêu cầu GroundCleanA để tránh ghi nhầm scene.

| Asset | Vị trí |
|---|---|
| PNG/JSON gốc và material unlit | `Art/PixelFX/VongAm` |
| Clip và AnimatorController | `Animation/Vfx/VongAm` |
| Prefab | `Prefabs/VongAm` |

PPU 32, Point, không mipmap, không compression, không NPOT rescale, Full Rect và pivot giữa frame. SpriteRect được tạo tường minh nên frame cuối trong suốt vẫn có sprite riêng. Khi import lại, importer giữ Sprite ID theo tên, thay animation curve/event và cập nhật pool theo tag, tránh nhân đôi cấu hình.

**Chi tiết thời lượng cần nhớ:** Unity tính sprite clip theo các sample. Với bộ này, key cuối ở `(frameCount − 1) / FPS`; clip đã đủ `frameCount / FPS`. Thêm một key giữ ở `frameCount / FPS` làm clip dư một frame. Importer hiện giữ đúng 8/12, 8/24, 8/12 và 6/24 giây. Impact ở 2/24; event Complete đặt sát cuối thời lượng.

Animator của các VFX dùng Always Animate để Burst ngoài camera vẫn xử lý event đúng. Material unlit giữ màu hiệu ứng rõ trong scene 2D; Burst nằm trên nền và dưới actor, còn Mark/Guard nằm trên actor. PNG và JSON gốc không được sửa.

## Pool và các trường hợp biên

| Tag | Prewarm | Giới hạn |
|---|---:|---:|
| VongAmMark | 32 | 128 |
| VongAmBurst | 12 | 64 |
| VongAmGuard | 1 | 1 |
| VongAmGuardBreak | 2 | 8 |

Các VFX dùng ObjectPooler hiện có, không tái cấp object đang active. Component effect xóa callback, target theo dõi và các cờ chờ khi được dùng lại.

Nếu pool Burst đầy, gameplay vẫn chờ đúng impact delay rồi xử lý damage và hộ thân qua coroutine. Hình ảnh thiếu chỗ không được làm mất phần thưởng gameplay.

Ready, pause và chọn thẻ không tiêu tốn thời hạn dấu/hộ thân/cooldown. Nếu một Animation Event tới đúng frame đổi sang pause, impact được giữ lại tới khi resume. Nếu lượt kết thúc, mọi callback đang chờ và VFX được hủy; chúng không gây damage hoặc cấp hộ thân muộn trên màn kết quả.

## Kiểm tra

Unity **6000.3.10f1** đã chạy **25/25 ca Play Mode pass**, không skip: 12 ca hồi quy demo và 13 ca Vọng Âm. Sau đó build **Windows x86_64, BuildOptions.None** thành công, **0 lỗi, 1 cảnh báo**, 140.515.338 byte theo BuildReport. Cảnh báo CS0414 vẫn thuộc biến `isSpawning` chưa đọc của WaveSpawner đang tắt trong scene.

| Nhóm kiểm Vọng Âm | Kết quả |
|---|---|
| Đạn súng thật đặt dấu; phát gây chết không để lại dấu | Pass |
| Refresh/timeout dấu và trả visual về pool | Pass |
| Giáo trúng một lần ở cả bốn hướng, đẩy lùi không bị AI ghi đè ngay | Pass |
| Giáo gây chết vẫn kích nổ; damage lan đợi impact và không lặp khi gọi event lại | Pass |
| Hộ thân chặn một đòn, có khoảng invulnerability; đổi vũ khí không reset cooldown | Pass |
| Hộ thân tự hết hạn; Burst ngoài camera vẫn xử lý | Pass |
| Dùng hết 64 slot VFX Burst vẫn có damage và hộ thân qua fallback | Pass |
| Pause giữ thời hạn/cooldown; impact/complete đến khi pause được xử lý đúng sau resume | Pass |
| Enemy và projectile tái sử dụng không giữ dấu/owner cũ | Pass |
| Kết thúc trước impact, kể cả event đang chờ từ pause, hủy damage và dọn VFX | Pass |
| Restart giữa lúc có dấu và hộ thân reset trạng thái, cooldown và active effect | Pass |
| Clip đúng thời lượng/loop/impact; effect pool phát lại từ frame 0 | Pass |
| Render Mark, tầm giáo, Burst/Guard và GuardBreak trên scene thật ở 1280×720 và 960×540 | Pass và đã xem ảnh |

Phép quét Editor ghi nhận **0 Missing Script** ở scene mới và các prefab gameplay. Importer đã được chạy lặp, giữ đủ 8/8/8/6 sprite, đúng thời lượng clip và không thêm pool trùng tag. SHA-256 xác nhận scene cũ, prefab nền và tám file PNG/JSON do bạn cung cấp giữ nguyên. Source runtime, test, scene và asset sinh ra khớp bản sao đã kiểm thử/build.

Bằng chứng cục bộ, thư mục Logs được gitignore:

- `Logs/VongAm-import.log`
- `Logs/VongAm-playmode-final-results.xml`, `Logs/VongAm-playmode-final.log`
- `Logs/VongAm-build-final.log`
- `Logs/VongAm-Unity/vongam-mark.png`, `vongam-spear-reach.png`, `vongam-burst-guard.png`, `vongam-burst-guard-small.png`, `vongam-guard-break.png`
- `Logs/VongAm-verification.json`

Build hiện tại ở `Builds/WhisperOfErevale/WhisperOfErevale.exe`; gói Windows cập nhật ở `Builds/WhisperOfErevale-Windows.zip`. Các ảnh và ca kiểm dùng scene/gameplay thật, nhưng điều khiển test được đặt trong bộ nhớ và gọi callback; chưa thay thế chơi trọn lượt bằng chuột/phím vật lý ngoài Editor.

## Câu hỏi để ôn

1. Vì sao bullet gây damage trước khi đặt dấu, nhưng giáo tiêu thụ dấu trước khi gây damage?
2. Vì sao vị trí nổ phải lưu bằng Vector3 tại lúc đâm thay vì giữ Transform enemy?
3. Vì sao giáo cần cờ một đòn đang chờ và tập hợp deduplicate collider?
4. Nếu chỉ gán vận tốc đẩy một lần, FixedUpdate của AI sẽ gây vấn đề gì?
5. Vì sao cooldown hộ thân nằm trên player, còn dấu nằm trên enemy?
6. Dừng timeScale và hủy callback đang chờ khác nhau thế nào?
7. Vì sao reset callback/owner quan trọng với VFX và đạn được pool?
8. Vì sao thêm một key giữ sprite cuối có thể làm sai nhịp loop trong Unity?

## Phần cần chơi thử

Các phép kiểm xác nhận luồng và timing, chưa xác nhận cảm giác cân bằng. Cần dùng chuột/phím thật để đánh giá tốc độ đổi 2/3, tầm giáo, lực đẩy, cửa sổ hộ thân và độ rõ của nhiều dấu/nổ cùng lúc. Chưa có số đo Profiler cho bản Vọng Âm. Địch phải sống sau đạn mới nhận dấu: Power Shot cao hoặc phép tự động có thể hạ địch thường trước combo. HP địch/tank, damage và nhịp wave cần được cân cùng nhau ở bước gameplay tiếp theo.
