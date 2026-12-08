# Tích hợp Vọng Âm ngày 30/11/2026

Bản GroundCleanA có combo súng đánh dấu → giáo kích nổ → hộ thân đã vượt 25/25 ca Play Mode và build Windows thành công (0 lỗi, 1 cảnh báo). Xem [báo cáo tích hợp Vọng Âm](VONG_AM_IMPLEMENTATION.md) cho trạng thái mới nhất và phần ôn code. Các mục dưới là các mốc trước khi thêm combo.

# Cập nhật demo GroundCleanA ngày 30/11/2026

Bản Windows phát hành từ scene GroundCleanA đã build thành công: 0 lỗi, 1 cảnh báo. Bộ kiểm hồi quy đạt 12/12 ca Play Mode. Xem [báo cáo trước/sau và bằng chứng kiểm tra](PORTFOLIO_DEMO_CHANGES.md) để đọc trạng thái hiện tại, giới hạn phép thử và phần ôn code. Phần dưới giữ lịch sử audit prototype ngày 10/11.

# Audit kỹ thuật · 10/11/2026

## P0 sau sửa · Windows x86_64 Development Build PASS

Unity 6000.3.10f1 compile được assembly Editor từ bản sao mới của Assets, Packages và ProjectSettings. BuildPipeline dùng scene được bật trong EditorBuildSettings, StandaloneWindows64 và BuildOptions.Development. Editor.log ghi `P0_EDITOR_COMPILED scenes=Assets/_Game/Scenes/SampleScene.unity` và `P0_BUILD Succeeded StandaloneWindows64 … Development errors=0 warnings=1`. Unity thoát mã 0.

| Tệp dưới Assets/_Game/Scripts | Thay đổi và nguyên nhân |
|---|---|
| Enemy/RangedEnemy.cs | Xóa import UnityEditor.Experimental.GraphView. Namespace thuộc Editor, thiếu khi compile Player (CS0234). Logic bắn đạn không dùng GraphView. |
| Manager/WaveSpawner.cs | Xóa import Mono.Cecil.Cil. Compiler Player không tìm thấy Mono (CS0246). Coroutine sinh địch không dùng API xử lý IL. |
| Utils/EnemyPooler.cs | Xóa import UnityEditor không dùng. |
| Enemy/EnemyBase.cs | Xóa import NUnit.Framework không dùng. |
| Manager/LevelUpManager.cs | Xóa import NUnit.Framework.Interfaces không dùng. |

Ba import cuối được phát hiện khi rà soát runtime. Hai lỗi compiler trong audit ban đầu chỉ trỏ tới RangedEnemy và WaveSpawner. Diff source gồm năm dòng xóa.

**Executable vào game thành công.** Chạy Erevale.exe ở 960×540. Sau khoảng 10 giây, cửa sổ Whisper of Erevale hiển thị bản đồ, HUD cấp 1, ba thẻ nâng cấp và nhãn Development Build. Đóng cửa sổ bình thường, tiến trình thoát mã 0. Hai lần thử cửa sổ ẩn trước đó chỉ xác nhận engine khởi động. Lần đầu công cụ dừng process, lần thứ hai đóng bằng thông điệp cửa sổ.

**Log Editor.** Còn CS0414 tại WaveSpawner.cs:16. Log import cũng ghi DirectoryNotFoundException với tệp UXML/USS SpriteAtlas của package com.unity.2d.tooling trong bản sao tạm và thông báo licensing thiếu access token. BuildReport vẫn trả về Succeeded.

**Log Player.** Direct3D 11, assembly và input khởi tạo được. Trong lần chạy có cửa sổ, chưa thấy exception runtime. Khi đóng game, log có thông báo GC thu hồi ComputeBuffer và thống kê MemoryLeaks. Phép thử chỉ kiểm tra khởi động và thoát. Chưa kiểm chứng combat, input trong lượt, chơi lại hay hiệu năng.

**Bằng chứng cục bộ.** Thư mục `%LOCALAPPDATA%/Temp/Erevale-P0-f48d90df-94b6-4f6d-9308-e23878207b35` chứa Build/Erevale.exe cùng dữ liệu đi kèm, Editor.log, Player.log (lần ẩn đầu), Player-window.log và game-window.png (lần có cửa sổ).

## Kết quả chạy Unity trước khi sửa P0

Dùng Unity 6000.3.10f1 trên Windows. Sao chép Assets, Packages và ProjectSettings sang thư mục tạm, import từ đầu với batchmode và nographics. Lần đầu chỉ import và compile. Những lần sau dùng một script Editor đo trên bản sao, mở SampleScene và gọi BuildPipeline.BuildPlayer cho StandaloneWindows64 Development.

| Phép kiểm | Quan sát |
|---|---|
| Import và compile assembly cho Editor | Unity thoát mã 0. Compiler báo CS0414 ở WaveSpawner.cs:17 vì isSpawning được gán nhưng không được đọc. |
| Khởi động Play Mode | Sau 4 giây thực, level = 1, timeScale = 0, số EnemyBase active = 0. Phù hợp với thẻ mở đầu và spawnTimer dùng deltaTime. Log cũng có ArgumentOutOfRangeException tại UnityEditor.Search.SearchDatabase khi lập chỉ mục. Stack này thuộc Editor. |
| Chọn thẻ, spawn, chết (smoke.log) | Gọi UpgradeUI.OnClickUpgrade trực tiếp đưa timeScale về 1. Sau thêm 4 giây đồng hồ thực vẫn đo được 0 EnemyBase active. Probe không ghi thời gian mô phỏng đã trôi, chưa xác nhận spawn hoặc gem drop. Gọi PlayerHealth.TakeDamage với sát thương chí tử đưa timeScale về 0. Chưa thử chết do địch hoặc bấm nút bằng chuột. |
| Build Windows | **Thất bại ở bước compile Assembly-CSharp**. RangedEnemy.cs:3, CS0234, thiếu UnityEditor.Experimental.GraphView. WaveSpawner.cs:3, CS0246, thiếu Mono trong Mono.Cecil.Cil. Log kết thúc với AUDIT_BUILD Failed. |
| Input, hình ảnh, âm thanh và tải thực | Batch headless chưa xác minh được thao tác chuột/phím vật lý, hitbox lúc animation, độ rõ VFX, âm thanh, FPS hay hành vi của executable. |

Log của phiên này nằm dưới thư mục tạm `%LOCALAPPDATA%/Temp/ErevaleAudit-f4772d7d-7d82-4bc5-bc4f-a2ae2b5f63bf` (audit.log cho import, probe.log cho khởi động và build). Có thể tái hiện build bằng cách mở bản sao với đúng Editor, đặt SampleScene vào Build Profiles và chọn Windows x86_64 Development.

## Phát hiện từ source, scene và dữ liệu

| Ưu tiên | Bằng chứng | Hệ quả và cách xác minh tiếp |
|---|---|---|
| P0 · Build (trước khi sửa) | Hai lỗi compiler ở trên nằm trong script runtime. Ngoài ra EnemyPooler import UnityEditor, EnemyBase và LevelUpManager import NUnit. | Xử lý hai lỗi đã ghi nhận trước, sau đó build lại và chạy file exe. Các import khác là điểm rà soát, chưa có lỗi compiler tương ứng trong log. |
| P1 · Vòng chơi | SampleScene dòng 4177 trở đi có WaveManager inactive với Wave_01–04. Enemy Spawn active (dòng 6090), interval 2 giây, chọn 3 tag từ pool. Wave_05 không được gán. WaveSpawner dừng sau nhóm cuối mà chưa phát sự kiện thắng. | Gameplay mặc định là sinh tồn với địch ngẫu nhiên. Khi chuyển sang thử wave, kiểm tra chỉ một spawner hoạt động và theo dõi số địch còn lại sau lượt sinh cuối. |
| P1 · Kết thúc | PlayerHealth.Die gọi GameManager.EndGame, dừng timeScale. SampleScene:6143 ghi gameOverPanel có fileID 0. Có RestartGame nhưng scene không có binding m_MethodName: RestartGame. | Đường chết có thể dừng ngay hoạt ảnh và người chơi thiếu nút chơi lại. Thử chết giữa đòn rồi khởi động lại từ giao diện. |
| P1 · Tái sử dụng object | ObjectPooler.Awake tạo size + 1 object mỗi tag. GetFromPool lấy phần tử đầu và enqueue ngay, kể cả khi object đang active. EnemyBase.ResetEnemy khôi phục HP nhưng không hủy Invoke Deactivate còn chờ. | Khi pool quay vòng, địch đang sống có thể bị chuyển vị trí, gem chưa nhặt biến mất hoặc callback cũ tắt instance mới. Stress bằng cách giữ trên 31 slime cùng loại, theo dõi ID và HP. |
| P1 · Level-up | ExperienceManager.Start phát OnLevelUp. AddExperience dùng while, trong khi LevelUpManager chỉ giữ một bảng chọn 3 thẻ. Khi mọi thẻ đã max, code vẫn pause và ẩn cả ba nút. | Thử cộng XP vượt hai ngưỡng với một lần gọi rồi thử khi mọi thẻ đã max. Kiểm tra số lần chọn và khả năng tiếp tục. |
| P2 · Nâng cấp dở | Scene đăng ký damage, fire rate, speed, orbit và Smite 1–4. Smite_Buff_05 có ID trống, modifier null và chưa nằm trong allUpgrades. HealthModifier tồn tại trong source. | Chốt danh sách thẻ định giao cho người chơi. Kiểm tra mỗi ID, điều kiện mở khóa, độ dài valuesPerLevel và descriptionsPerLevel so với maxLevel. |
| P2 · Combat và input | Giáo phụ thuộc animation event và targetLayer. Gun dùng Blue_Bullet, ultimate dùng Bullet, vampire dùng projectile riêng. Bullet.OnTriggerEnter2D dùng mask loại trừ. InputHandler và PlayerCombat cùng đọc input trong Update. PlayerInputReader và EnemyPooler có Start/Update rỗng. | Test đâm theo bốn hướng, giữ/nhả chuột, đổi súng khi đang bắn, dash và R đầy mana. Đối chiếu prefab layer, trigger, animation event và số lần trừ HP. |
| P2 · Feedback và hiệu năng | EnemyBase gọi StopCoroutine(HitFlashRoutine()) bằng enumerator mới trước khi tạo một routine nữa. Smite dùng OverlapCircleAll và Instantiate, giáo dùng OverlapBoxAll. MapController tạo hai List ở mỗi lần đổi ô và spawn chunk mới trước khi thu chunk cũ. | Kiểm tra màu sau nhiều hit và sau respawn. Profile lúc Smite đánh cụm địch, so với đi qua ranh giới chunk. Chưa có số đo chi phí hoặc bằng chứng tụt FPS. |

## Tham chiếu asset

Đối chiếu GUID ngoài trong các tệp unity, prefab, controller, anim, asset và mat dưới Assets với meta của Assets, Packages và Library/PackageCache. Loại GUID dựng sẵn của Unity. Phép quét phát hiện 8 GUID chưa tìm thấy đích.

- SampleScene:2223, Animator trên Main Camera dùng controller GUID `001884da884be5641803f6e26e347ae0`. Kiểm tra trường Controller trong Inspector, sau đó thử follow và shake trong Game view.
- Renderer2D.asset:20–25 có sáu tham chiếu debug probe volume (bốn shader, một mesh, một texture). Kiểm tra sau import với URP đúng phiên bản và render một frame có sprite/light trước khi kết luận tác động hình ảnh.
- Thaleah_PixelFont/Thaleah_Demo.unity dùng cùng GUID `f70555f144d8491a825f0804e09c671c` ở sáu trường m_Script. Demo font nằm ngoài scene build.
- Trong phạm vi quét, toàn bộ GUID ngoài của các prefab gameplay đều tìm thấy meta. Tồn tại GUID chưa chứng minh local fileID, subasset, kiểu component, listener hoặc trường tùy chọn gán đúng. Đã đối chiếu tám tag pool trong scene với ba tag EnemySpawner và bốn loại địch ở Wave_01–04. Nếu tag sai, GetFromPool trả null còn spawner vẫn gọi TryGetComponent.

## Quyết định cho portfolio

Có thể trình bày prototype và kiến trúc trong video phát triển. Build Windows đã khởi động được. Điều kiện tiếp theo cho bản demo tải về là hoàn thiện và kiểm chứng một lượt từ bắt đầu tới chơi lại. [Lộ trình](DEVELOPMENT_ROADMAP.md) đặt hai việc này trước chỉnh VFX và tối ưu.

