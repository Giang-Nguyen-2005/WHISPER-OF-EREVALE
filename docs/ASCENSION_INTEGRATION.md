# Tiến hóa Giáo, Tuyết và Lửa

> Mốc mới nhất đã dùng giáo 20 frame, impact f6 và Thiên Thương 32 frame, impact f15. Thông số animation trong báo cáo này là baseline trước đó; xem [thay visual v2](VISUAL_V2_REPLACEMENT.md).

Áp dụng vào **SampleScene_GroundCleanA**. Nhập 15 hiệu ứng Core/Glow/JSON từ `stylized-vfx-lab/public/erevale-skills-v1` vào `Assets/_Game/Art/PixelFX/Ascension`. Thư viện VFX có 26 hiệu ứng tính cả 11 hiệu ứng trước đó. Chưa có bộ sét mới, nên Storm/Chain Lightning giữ nguyên.

## Khác biệt so với bản trước

| Nhánh | Trước | Sau |
|---|---|---|
| Giáo | Đòn ngắn, không có cây nâng cấp riêng | Mở sẵn tầm 3, damage 60; thêm thẻ Echo Lance có 5 cấp |
| Tuyết | Quạt gió tầm ngắn, cấp 5 chỉ phá băng bằng giáo | Quạt mở rộng theo cấp, Snow Queen và bão tuyết ở cấp 5 |
| Lửa | Thêm số quả cầu; cháy và nổ khi chết | Cấp 5 đổi Solar Orb, thu Ember Seed, tích Solar Burst và để lại đất cháy |
| Kết hợp | Súng đánh dấu → giáo kích nổ; giáo phá băng | Giữ hai combo; thêm Gravity + Flame cấp 3 tạo vùng hút đang cháy |

## Giáo: Echo Lance

| Cấp thẻ | Damage trực tiếp | Tầm mũi chính | Hành vi |
|---|---:|---:|---|
| 0 (mở sẵn) | 60 | 3 | Một mũi Long thu nhỏ đồng đều |
| 1 | 80 | 3 | Tăng lực đâm |
| 2 | 90 | 4,5 | Long đúng kích thước xuất |
| 3 | 100 | 4,5 | Ba mũi: giữa và hai bên ±15° |
| 4 | 110 | 6 | Grand, hitbox rộng hơn |
| 5 | 120 | 6 | Sau 3 lần đâm trúng gọi Thiên Thương |

Hai mũi phụ dài 85% mũi giữa. Mỗi địch nhận damage trực tiếp một lần mỗi lần đâm, dù nằm trong nhiều mũi. Damage cộng thêm từ nâng cấp chung được cộng một lần vào mỗi hit. Đâm hụt không tích nội tại; đâm trúng nhiều địch vẫn chỉ tích một lần.

Thiên Thương đánh vào tâm nhóm vừa trúng, gây **(140 + bonusDamage) × (1 + % sát thương của thẻ Sức Mạnh)**, trong ellipse bán kính **2,2 × 1,4**. Fall và Ground phát cùng lúc; chỉ Fall gây damage ở **f10/30**, Ground chỉ là hình ảnh. Nội tại tiếp tục sau khi người chơi đổi về súng.

Giáo thường chạm ở **f5/30**, dài **16 frame/30 FPS = 0,533 giây**. Cooldown vẫn 3 giây; tự trở về súng sau 0,533 giây. Animation nhân vật dùng override được retime cùng nhịp. Các clip gốc được giữ nguyên.

## Tuyết: Snow Queen

| Cấp | Tầm / góc mỗi quạt | Damage gió | Nâng cấp |
|---|---|---:|---|
| 1 | 3 / 60° | 12 | 25% đóng băng 0,8s; còn lại slow 30% trong 2s. CD 6s |
| 2 | 4,5 / 90° | 16 | Wide Wind; CD 5s |
| 3 | 4,5 / 90° | 20 | Hai quạt ±15°, chung danh sách mục tiêu đã trúng |
| 4 | 6 / 120° | 24 | Ascended Wind; freeze 35%, kéo dài 1,2s |
| 5 | 6 / 120° | 28 | Queen Idle/Cast; mỗi 3 lần phát gió gọi Blizzard |

Blizzard Arrival gây **(35 + bonusDamage) × (1 + % sát thương của thẻ Sức Mạnh)** tại f6/30, sau đó Field tồn tại 2,5s, gây 8 damage mỗi 0,5s. Ellipse bán kính **3,5 × 2,25**, lấy từ JSON. Mỗi đời enemy chỉ bị đóng băng một lần bởi cùng trận bão; các tick sau làm chậm. Enemy mới bước vào vùng cũng được xử lý. Boss vẫn chịu giới hạn freeze/slow riêng. Nội tại giáo phá băng cấp 5 vẫn giữ.

## Lửa: Solar Ascension

Cấp 1–4 giữ cây hiện tại. Từ cấp 3, cầu lửa gây burn và khi có Gravity, vùng hút có Scorch Patch với 6 damage mỗi 0,5s + burn. Phần này không cấp năng lượng Solar từ tick để tránh tự sạc vô hạn.

Ở cấp 5:

- Năm cầu lửa đổi hình thành Solar Orb; collider, quỹ đạo và nguồn damage tiếp tục do hệ cũ quản lý.
- Cầu lửa chạm địch cấp 1 năng lượng, giới hạn một lần mỗi 0,2s cho toàn bộ cầu.
- Địch đang cháy chết vẫn nổ như trước; thêm Ember Seed bay về trong 0,45s, cấp 3 năng lượng. Tối đa 16 seed đang bay.
- Từ 8/12 năng lượng hiện Solar Charge. Đủ 12 và có địch trong bán kính 4 thì phát Solar Burst, cách nhau tối thiểu 8s.
- Burst gây **(80 + bonusDamage) × (1 + % sát thương của thẻ Sức Mạnh)** ở f7/30, bán kính 4, rồi để đất cháy 2,5s: ellipse **2 × 1,25**, tick 8 damage/0,5s và burn.
- Năng lượng giữ tối đa 12 trong lúc chờ cooldown hoặc chưa có địch gần. Không tiêu năng lượng khi không có mục tiêu.

## Luồng code để ôn

1. `AscensionImporter.Configure`: slice PNG theo JSON → tạo clip/controller/prefab → nối thư viện/pool → thêm thẻ → retime giáo → lưu scene.
2. `ElementalSkillModifier` → `ElementalSkills.SetLevel`: cập nhật nhánh Tuyết/Gravity hoặc chuyển cấp sang `SpearWeapon`.
3. `SpearWeapon`: chụp cấp và hướng khi bấm Space lướt giáo → phát các mũi → Animation Event của mũi giữa gọi hitbox → tích `SkillAscension.OnSpearHit`.
4. `ElementalSkills`: chọn bộ gió/Idle/Cast theo cấp → emit đúng event → tại cấp 5 báo `OnSnowCast`.
5. `SkillAscension`: giữ bộ đếm Thiên Thương/Bão tuyết/Solar, xử lý vùng tồn tại theo thời gian, seed và combo Gravity + Flame.
6. `SolarOrbVisual`: thay phần hình của cầu lửa và dùng lại pool, không đổi trigger/damage cũ.
7. `SurvivalRunUI`: hiển thị cấp giáo, SKY/3, BLIZZARD/3 và SOLAR/12/cooldown.

Damage chậm có callback kiểm tra trạng thái lượt chơi. Nếu pool VFX đầy, damage theo mốc impact vẫn được gọi bằng timer dự phòng. Pause/nâng cấp dừng tiến trình; kết thúc lượt/disable hủy coroutine và thu hồi các loop đang sở hữu. Danh sách enemy được chụp trước các phản ứng chết lồng nhau.

## Xác nhận và tự chạy

Đợt này chỉ biên dịch/cấu hình/build Unity; không chạy PlayMode, automated test hoặc preview gameplay theo yêu cầu. Các thông số trên là baseline để bạn tự cân bằng.

Build Windows ngày 02/12/2026 thành công: **0 lỗi**, 1 cảnh báo cũ `CS0414` ở `WaveSpawner.isSpawning`. Scene và prefab không có missing script; 45 file PNG/JSON khớp nguồn, 10 file baseline (scene gốc/map/clip giáo gốc) giữ nguyên hash. Log cục bộ: `Logs/Ascension-import.log` và `Logs/Ascension-build.log`.

Khi chơi, ưu tiên kiểm tra: lấy thẻ Echo Lance đủ 5 cấp; ba mũi không nhân damage lên một địch; hụt giáo không tăng SKY; lần đâm trúng thứ ba có Fall/Ground đồng nhịp; Queen phát bão ở lần cast thứ ba; Solar tích từ contact/death và chờ cooldown đúng; pause/đổi súng/kết thúc lượt không để lại field hay seed. Bộ sét mới chưa tích hợp vì chưa được xuất.

Import lại bằng **Tools > PixelFX > Import Ascensions into GroundCleanA** khi đang mở scene mới. Nếu import lại bộ elemental cũ trước đó, chạy importer Ascensions sau cùng để phục hồi mô tả thẻ và timing giáo.
