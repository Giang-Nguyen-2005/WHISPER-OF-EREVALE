# Rà assets và tích hợp đạn cùng cộng hưởng

> Cập nhật sau đợt ammo: Spear Suite v2, Octopath v2 và bộ boss mire-warden đã được tích hợp; trạng thái “chưa thay” trong bảng dưới là kết quả ở mốc rà ban đầu. Xem [bản thay visual mới](VISUAL_V2_REPLACEMENT.md).

Ngày 02/12/2026. Đã nhập gói `stylized-vfx-lab/public/erevale-skills-v1/ammo-synergy-v1` và nối gameplay vào **SampleScene_GroundCleanA**. Thư viện tăng từ 26 lên **44 effect**, thêm **7 icon** và projectile pool riêng. Các số dưới đây là baseline để người dùng tự chơi thử/cân bằng.

## Kết quả rà thư mục lab

| Gói | Kết quả và cách xử lý |
|---|---|
| ammo-synergy-v1 | Đủ 18 animation Core/Glow/JSON và 7 icon. Kích thước ảnh khớp metadata, có alpha. Đã nhập và nối gameplay. |
| spear-suite-v2 | Có 6 effect. Đòn thường đổi sang 20 frame, impact f6; Thiên Thương 32 frame, impact f15. Bản hiện tại đang dùng 16/f5 và 24/f10. Lv3 đã chứa ba mũi trong một ảnh, trong khi code hiện phát ba effect riêng. Chưa thay để tránh lệch hit hoặc thành chín mũi. |
| octopath-v2 | Có 5 effect thay thế, trùng tên FrostWind/Gravity/SolarBurst/SpearThrust_Long đang dùng. Metadata đã được đối chiếu; chưa tự ghi đè art hiện tại. Giữ tách biệt với bản octopath-vfx-study từng được góp ý. |
| erevale-bosses/mire-warden | Có 9 clip/VFX và bốn hướng South/North/East/West. Schema dùng directions, khác importer VFX một chuỗi frame. Một số sheet rộng 3072px, cần giới hạn texture ít nhất 4096 để không bị Unity thu nhỏ. Cần importer/visual driver riêng và đồng bộ phase boss trước khi thay prefab. |
| erevale-bosses/mire-warden-idle | Bộ thử một hướng, Idle 8 FPS và pivot khác bộ bốn hướng; có JSON không khai báo PPU. Chưa trộn vào bộ boss đang dùng. |
| ancient-guardian-anim | Cell 48×48, PPU 16, bốn animation trong manifest riêng. Khác scale và cấu trúc state với Mire Warden hiện tại; vẫn là ứng viên riêng. |

Đợt này chỉ đưa **ammo-synergy-v1** vào game. Các thư mục lab được đọc, không bị sửa. Bộ nền GroundCleanA, giáo/skill cũ và boss hiện tại được giữ.

## Điều khiển và ba loại đạn

Từ 22/12/2026 không còn phím Q: súng bắt đầu với Ricochet, thẻ **Đạn Ghim** hoặc **Đạn Hồi** đổi sang loại đó ở cả hai chế độ ngắm, và thẻ lấy sau cùng được dùng. F chỉ dùng khi ngắm chuột; chế độ tự ngắm tự nạp. Mỗi loại giữ số đạn riêng khi đổi; đổi đạn không nạp đầy băng. **F** nạp chủ động; giữ chuột trái vẫn tự nạp khi hết đạn. Space lướt giáo và R Awakening dùng được với mọi loại đạn. Không đổi loại đạn trong lúc quick thrust hoặc Awakening.

| Loại | Băng | Hành vi |
|---|---:|---|
| Ricochet | 12 | Trúng tối đa ba đời enemy khác nhau, tìm mục tiêu kế trong bán kính 3; mỗi lần nảy còn 80% damage lần trước. |
| Pin | 8 | Hit trực tiếp 65% damage súng; ghim tối đa ba kim mỗi enemy. Khi bắt đầu nạp băng Pin, kích các kim còn sống: mỗi kim thêm 60% damage súng tại thời điểm bắn. Kim hết hạn sau 8s. |
| Return | 6 | Xuyên địch khi bay ra, đổi chiều sau 4,5 đơn vị rồi quay về vị trí hiện tại của player. Mỗi đời enemy nhận tối đa một hit mỗi lượt đi/về. |

Các hit chính của ba loại đạn vẫn đặt dấu Vọng Âm lên enemy sống sót. Damage và tốc độ đầu vào lấy từ GunData/nâng cấp hiện có. Mảnh băng và damage cộng hưởng không tự đặt dấu.

Đạn dùng swept circle cast để giảm bỏ sót mục tiêu khi bay nhanh. Hit VFX không sở hữu damage va chạm, nên peak của hình không tạo thêm một hit thứ hai.

## Bốn cộng hưởng

**Ricochet + Tuyết:** khi đạn nảy chạm enemy đang đóng băng, tách hai FrostShard ±32°, mỗi mảnh 45% damage tại điểm tách. Tối đa một lần tách cho mỗi đạn gốc; mảnh không nảy/tách tiếp và không đánh lại enemy vừa tạo ra chúng.

**Pin + Sét:** sét đánh một enemy đang ghim kim sẽ tìm enemy ghim khác trong bán kính 6. Mạch điện tồn tại 1,2s, theo hai đầu còn sống; đầu đã chết giữ tọa độ cuối, không bám nhầm enemy tái sử dụng. Mỗi 0,4s gây `8 + bonusDamage/2` cho địch cách đoạn nối tối đa 0,35. Tối đa bốn mạch; không tự gọi thêm sét.

**Gravity + đạn player:** giếng giữ tối đa 12 projectile trong ellipse hút, cho chúng quay quanh tâm. Collapse phát GravityAmmoRelease; tại **f10/30** phóng chúng theo các hướng tỏa ra với damage ×1,2. Mỗi viên chỉ bị giữ một lần. Không hút đạn địch hoặc đạn Awakening. Đạn phóng ra tiếp tục hành vi riêng của Ricochet/Pin/Return.

**Tuyết + Lửa:** burn từ Flame cấp 3 trở lên chạm enemy đang đóng băng sẽ tiêu freeze và tạo Steam khi còn lượt tạo vùng. Tối đa hai vùng, cách nhau ít nhất 1,5s; mỗi vùng tồn tại 3s, ellipse bán kính 2,5×1,5. Đạn địch bên trong còn **45% tốc độ**; ra ngoài trở lại bình thường. Steam không gây damage và không giảm tốc đạn player.

HUD thêm ba icon đạn và bốn icon cộng hưởng. Icon cộng hưởng mờ khi chưa có thành phần tương ứng; hiển thị số kim và số đạn đang được giếng giữ. Đây là khả năng đang mở, không phải khẳng định cộng hưởng đang kích hoạt tại mọi thời điểm.

## Luồng code để ôn

1. `AmmoSynergyImporter`: slice 18 effect, tạo controller/prefab, nhập icon, cập nhật thư viện/pool và gắn loadout/HUD vào player của scene mới.
2. `GunWeapon`: giữ nhịp bắn, ba băng đạn, nạp và đổi loại; chuyển việc tạo viên đạn sang `AmmoLoadout` khi component có mặt.
3. `ArcaneProjectile`: di chuyển, swept hit, nảy/quay về, giữ/phóng từ giếng. Theo dõi instance + SpawnVersion để nhận biết đúng đời enemy.
4. `AmmoLoadout`: kim ghim, mạch điện, Steam, vòng tích đạn và callback tại impact; thu hồi projectile/loop khi kết thúc lượt hoặc disable.
5. `ElementalSkills`: báo cho loadout khi sét chạm mục tiêu và khi giếng Collapse. `EnemyElementalState.ApplyBurn` nối phản ứng tan băng.
6. `Bullet`: chỉ đạn địch áp dụng hệ số tốc độ Steam. `AmmoRunUI`: đọc và hiển thị trạng thái.

Pool giới hạn 128 projectile hoạt động. Fallback timer giữ mốc kích hoạt nếu pool VFX đầy. Pause/chọn thẻ dừng tiến trình; ending/restart hủy coroutine và các loop đang sở hữu. Clip hit visual-only không có event damage; SteamFade cũng chỉ là hình ảnh.

## Xác nhận và tự thử

Đã biên dịch/import/build Unity; không chạy gameplay, PlayMode, automated test hoặc preview UI theo yêu cầu. Thông số gameplay và bố cục HUD cần người dùng xác nhận bằng chơi thật.

Build Windows thành công: **0 lỗi**, 1 cảnh báo cũ `CS0414` tại `WaveSpawner.isSpawning`; scene và prefab không có missing script. Preflight xác nhận đủ 44 effect, ba icon đạn và bốn icon cộng hưởng.

Ưu tiên thử thẻ đổi đạn, F kích kim sớm, Return khi player chạy ngang, Ricochet trên mục tiêu đóng băng, sét giữa hai nhóm kim, bắn vào giếng rồi Collapse, đạn địch đi vào/ra Steam, pause/nâng cấp và kết thúc lượt khi các hiệu ứng còn hoạt động.

Source audit và hash cục bộ: `Logs/Lab-assets-audit.json`, `Logs/Ammo-source-assets.json`. Bản trước của scene/code được giữ trong `Logs/Ammo-before`. Log build: `Logs/Ammo-build-final.log`.

Import lại bằng **Tools > PixelFX > Import Ammo and Synergies into GroundCleanA**. Các scene không có AmmoLoadout tiếp tục dùng đạn và băng gốc.
