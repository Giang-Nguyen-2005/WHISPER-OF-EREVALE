# WHISPER OF EREVALE

## Bản demo GroundCleanA ngày 30/11/2026

Combo Vọng Âm đã được thêm vào scene này, dùng bốn VFX xuất bằng code. Xem [báo cáo Vọng Âm](VONG_AM_IMPLEMENTATION.md) cho luồng mới, tầm giáo và kết quả 25 ca kiểm tra.

Scene phát hành hiện là `Assets/_Game/Scenes/SampleScene_GroundCleanA.unity`, được bật trong EditorBuildSettings. Lượt chơi đi qua màn hướng dẫn, thẻ mở đầu, sinh tồn 180 giây, thắng/thua và chơi lại. ESC mở pause; thời gian nâng cấp/pause không tính vào lượt. Súng được trang bị khi khởi tạo player.

`GameManager` quản lý Ready, Playing, Upgrading, Paused, Ending và Ended. Các điểm vào gameplay dùng `AllowsGameplay`. `SurvivalRunUI` tạo giao diện bắt đầu/pause/kết quả riêng cho scene mới, còn HUD và thẻ nâng cấp có sẵn tiếp tục được dùng. `LevelUpManager` xử lý từng lượt chọn qua hàng đợi. Pool mở rộng có giới hạn và không tái cấp object đang sống. Dữ liệu cân bằng demo nằm trong `Assets/_Game/Data/Demo`.

Xem [báo cáo thay đổi và phần ôn code](PORTFOLIO_DEMO_CHANGES.md) để biết công thức, file cần đọc và kết quả kiểm tra. Tệp scene cũ và prefab nền mới giữ nguyên nội dung; các script dùng chung đã thay đổi.

## Snapshot prototype trước cập nhật

Phần dưới ghi nhận prototype trước bản demo GroundCleanA; scene, luồng kết thúc và các giới hạn kỹ thuật trong phần này là thông tin lịch sử.

## Một lượt chơi

Đây là prototype sinh tồn 2D nhìn từ trên xuống. Scene khởi đầu là `Assets/_Game/Scenes/SampleScene.unity`, scene duy nhất được bật trong EditorBuildSettings. Luồng dưới đây được dựng lại từ source và dữ liệu serialize. Kết quả chạy nằm trong [báo cáo kỹ thuật](TECHNICAL_AUDIT.md).

1. ExperienceManager phát sự kiện lên cấp ngay ở Start. LevelUpManager mở bảng chọn thẻ và dừng thời gian. Chọn thẻ áp dụng modifier rồi tiếp tục lượt chơi.
2. PlayerManager kết nối input, Rigidbody2D, chuyển động, chiến đấu và hoạt ảnh. Di chuyển bằng trục Horizontal/Vertical, Space lướt giáo (đứng yên thì theo hướng ngắm); không còn phím chạy. Trong các màn campaign, súng tự ngắm và tự bắn. Ở scene cũ SampleScene: phím 1 cất vũ khí, 2 cầm giáo, 3 cầm súng. Giữ chuột trái để tấn công. Scene khởi đầu với currentWeapon trống.
3. Scene bật EnemySpawner, cứ 2 giây game chọn ngẫu nhiên SlimeWind, Vampire hoặc SlimeMagma ở bán kính 10–12 đơn vị. WaveManager đang tắt. Nếu bật, WaveSpawner sinh từng nhóm ở khoảng cách 10–12 đơn vị quanh người chơi. Lịch phụ thuộc thời gian spawn, không đếm số địch còn sống. Wave 1 có 18 slime nước, wave 2 có 20 slime magma, wave 3 phối hợp 15 nước và 12 magma, wave 4 có 15 slime gió và 8 vampire.
4. EnemyBase nhận sát thương, chết và lấy ExpGem từ pool. Gem tiến về người chơi sau khi vào trigger, cộng XP và 5 mana. Khi đủ XP, người chơi chọn nâng sát thương đạn, tốc bắn, tốc chạy, cầu lửa quỹ đạo hoặc chuỗi Smite. Đầy mana cho phép kích hoạt ultimate bằng R.
5. PlayerHealth gọi GameManager khi hết máu. Spawner đang bật tiếp tục sinh theo thời gian. Trong chế độ wave đang tắt, hết lịch thì WaveSpawner dừng. Trạng thái chiến thắng và trải nghiệm chơi lại cần hoàn thiện.

## Bản đồ kiến trúc

| Khu vực trong Assets/_Game | Vai trò và điểm vào |
|---|---|
| Scenes, Settings | SampleScene chứa player, camera, manager, pool và UI. Settings chứa UniversalRP, Renderer2D và scene template. |
| Scripts/Core, Player, Combat | InputHandler đọc input cũ. PlayerCombat gọi WeaponBase. Giáo dùng animation event và OverlapBoxAll. Súng lấy Bullet từ pool. Bullet lọc layer rồi gọi IDamageable. |
| Scripts/Enemy, Manager, Utils | WaveData cung cấp tag và lịch sinh cho WaveSpawner. ObjectPooler cung cấp instance và gọi IPoolable.OnSpawn. EnemyBase đặt lại HP, collider và vận tốc. MeleeEnemy áp sát, RangedEnemy giữ khoảng cách và bắn. |
| Scripts/Item, Data, Upgrade, UI | PlayerEvents truyền HP, XP, cấp, mana và đổi vũ khí sang UI. UpgradeData chứa ID, cấp tối đa, điều kiện và StatModifier. LevelUpManager giữ cấp nâng theo ID trong lượt. |
| Prefabs, Data | Prefab slime, vampire, đạn, gem, Smite, fireball và MapChunk. ScriptableObject lưu dữ liệu nhân vật, súng, enemy, wave, nâng cấp và camera shake. Scene đăng ký 4 wave và 8 thẻ. |
| Tiles, Palette, RuleTiles, Scripts/Manager/MapController | Một prefab tilemap được lặp theo lưới. Manager giữ 3×3 chunk quanh player, khoảng cách tâm 32 đơn vị, đưa chunk ra ngoài vào queue. |
| Art, Animation, Audio | Sprite, clip và controller cho player, shadow, slime, vampire, UI và VFX. Clip có event AttackAnimationTrigger và TriggerAttack. PlayerHealth có hit flash, CameraShake nhận tín hiệu trúng đòn, AudioManager quản lý nhạc và SFX. |

## Nền tảng

ProjectVersion ghi Unity **6000.3.10f1** (e35f0c77bd8e). GraphicsSettings chọn UniversalRP, renderer mặc định là Renderer2D. Các mức Quality dùng pipeline mặc định. Manifest khai báo URP 17.3.0, 2D Feature 2.0.2, Cinemachine 2.10.7, Input System 1.18.0, uGUI 2.0.0, Timeline 1.8.10, Visual Scripting 1.9.9 và Test Framework 1.6.0. Công cụ gồm Rider 3.0.39, Visual Studio 2.0.26, Collab Proxy 2.11.3 và Multiplayer Center 1.0.1. Danh sách module engine và dependency bắc cầu nằm trong Packages/manifest.json và packages-lock.json. ProjectSettings bật cả hai backend input, gameplay hiện đọc UnityEngine.Input.

