# GroundCleanA demo và phần cần ôn lại

Bản triển khai ngày 30/11/2026 dùng `Assets/_Game/Scenes/SampleScene_GroundCleanA.unity`. Mục tiêu là hoàn thành một lượt sinh tồn 180 giây, có hướng dẫn, chọn nâng cấp, thắng/thua và chơi lại. `ProjectSettings/EditorBuildSettings.asset` trỏ tới scene này.

Tệp scene cũ `SampleScene.unity` và prefab nền `MapChunk_GroundCleanA.prefab` được giữ nguyên nội dung. Các script gameplay là tài nguyên dùng chung: sửa script vẫn tác động đến scene nào sử dụng chúng. Dữ liệu cân bằng mới nằm trong `Assets/_Game/Data/Demo`, được gán riêng cho scene phát hành.

## Cập nhật Vọng Âm

Combo súng đánh dấu, giáo kích nổ và hộ thân đã được tích hợp tiếp vào scene mới. Xem [báo cáo Vọng Âm](VONG_AM_IMPLEMENTATION.md) để đọc phần thay đổi này. Các số liệu 12 ca kiểm tra ở phần dưới là mốc trước khi thêm combo; kết quả mới nằm trong báo cáo Vọng Âm.

## Trước và sau

| Phần | Trước | Sau |
|---|---|---|
| Bắt đầu | Mở trực tiếp bảng nâng cấp; chưa cầm vũ khí | Màn hướng dẫn, nút Begin Run; súng được trang bị sẵn; thẻ mở đầu chỉ hiện sau khi bắt đầu |
| Mục tiêu | Spawn ngẫu nhiên vô hạn, wave đang tắt | Sống đủ 180 giây; thời gian chọn thẻ và pause không tính vào lượt |
| Kết thúc | Dừng thời gian ngay khi chết; thiếu panel/nút restart | Cho animation chết chạy 0,65 giây; kết quả hiện thời gian và số địch hạ; Play Again tải lại scene |
| Pause | Chưa có luồng chung | ESC hoặc nút Pause; Continue và Restart |
| Input/sát thương | Các script đọc input và xử lý riêng | Dùng `GameManager.AllowsGameplay` để chặn di chuyển, tấn công, sát thương, nhặt gem và kỹ năng tự động ngoài trạng thái Playing |
| Pool | Quay vòng lấy lại cả object đang sống; tạo size + 1 | Chỉ lấy instance rảnh; mở rộng tới giới hạn; không có chỗ thì trả null và bên gọi xử lý |
| Enemy tái sử dụng | Còn callback/coroutine/trạng thái animation từ lần trước | Hủy Invoke và coroutine, reset HP, collider, vận tốc, màu, target và Animator |
| Nâng nhiều cấp | Nhiều sự kiện ghi đè một bảng chọn | Tăng `pendingChoices`; mỗi lượt xử lý đúng một thẻ |
| Hết nâng cấp | Pause với các nút đều ẩn | Bỏ qua lượt chọn khi không còn thẻ; tiếp tục game |
| Đổi vũ khí | Đổi về súng làm đầy băng; trạng thái đòn cũ có thể còn | Giữ số đạn; hủy reload khi cất súng; dọn trigger và bool animation của đòn cũ |
| Tốc bắn | 0,4 − 0,45 = −0,05 giây ở cấp cuối | Khoảng bắn = `baseInterval / (1 + bonusAttackSpeed)`, có chặn dưới 0,05 giây |
| Tốc chạy | Nhân dồn trên tốc độ đã tăng | Mỗi thẻ cộng phần trăm tốc độ gốc; tách buff ultimate khỏi nâng cấp lâu dài |
| Smite cấp 4 | Mô tả tăng damage nhưng modifier tăng số tia/giảm cooldown | Thẻ Storm Power dùng modifier riêng, cộng 50 damage |
| Feedback | Chỉ có sound bắn/reload được gọi | Thêm sound cơ bản cho trúng đòn, địch chết, nhặt gem và mở bảng nâng cấp; báo R khi đủ mana |
| Camera | Animator tham chiếu controller không tìm thấy | Bỏ Animator không dùng trên camera của scene mới; camera follow/shake hiện có tiếp tục dùng |

## Luồng trạng thái

```mermaid
stateDiagram-v2
    [*] --> Ready
    Ready --> Playing: Begin Run
    Playing --> Upgrading: Có lượt chọn thẻ
    Upgrading --> Playing: Chọn xong một thẻ
    Playing --> Paused: ESC hoặc Pause
    Paused --> Playing: Continue
    Playing --> Ending: HP về 0
    Ending --> Ended: Sau 0,65 giây thực
    Playing --> Ended: Đủ 180 giây
    Ended --> Ready: Play Again tải lại scene
```

Nếu còn nhiều lượt chọn, vừa trở lại Playing thì `LevelUpManager` mở lượt tiếp theo. Vì vậy thời gian không chạy trong lúc người chơi đang chọn thẻ.

`Time.timeScale = 0` làm thời gian mô phỏng dừng, nhưng `Update` vẫn được gọi. Chỉ đặt timeScale không đủ để chặn phím R, đổi vũ khí hoặc một lệnh tấn công trực tiếp. Các điểm vào gameplay kiểm tra `AllowsGameplay` trước khi thực hiện. Khi chết, trạng thái là Ending nên gameplay bị chặn, còn timeScale vẫn bằng 1 để Animator chạy. Coroutine trình bày cái chết đợi bằng `WaitForSecondsRealtime`, sau đó chuyển sang Ended.

## Các file nên đọc theo thứ tự

1. `Scripts/Manager/GameManager.cs`: nguồn trạng thái chung, timer, kill count, pause, thắng/thua và restart. `StateChanged` báo cho UI và hệ nâng cấp.
2. `Scripts/UI/SurvivalRunUI.cs`: tạo canvas menu/timer/kết quả khi chạy, gắn riêng trên GameManager của GroundCleanA. HUD máu/đạn và ba thẻ cũ tiếp tục được dùng. Các node menu xuất hiện trong Hierarchy khi vào Play Mode; chỉnh bố cục trong component này.
3. `Scripts/Manager/LevelUpManager.cs`: hàng đợi lựa chọn, lọc thẻ, kiểm tra prerequisite/max level và chống nhận hai click cùng frame.
4. `Scripts/Utils/ObjectPooler.cs` và `Scripts/Enemy/EnemyBase.cs`: cấp object đang rảnh và khôi phục một vòng đời mới của enemy.
5. `Scripts/Player/PlayerCombat.cs`, `Scripts/Combat/GunWeapon.cs`, `Scripts/Combat/WeaponBase.cs`: trang bị, khởi tạo một lần, hủy hành động khi cất vũ khí và đồng bộ HUD.
6. `Scripts/Player/PlayerMovement.cs`, `Scripts/Upgrade/MoveSpeedModifier.cs`, `Scripts/Utils/UltimateController.cs`: tách chỉ số lâu dài và buff tạm thời.

Các đường dẫn `Scripts/...` ở trên tương đối với `Assets/_Game`.

## Hàng đợi nâng cấp hoạt động thế nào

`ExperienceManager.AddExperience` vẫn dùng vòng while để xử lý XP vượt nhiều ngưỡng. Mỗi `OnLevelUp` tăng `pendingChoices`, thay vì trực tiếp thay nội dung bảng đang mở.

Khi có thể mở thẻ, manager lọc thẻ theo ID, modifier, cấp tối đa và prerequisite; chọn ngẫu nhiên không trùng ID rồi lưu danh sách đang được mời chọn trong `offeredUpgrades`. Khi nhận click, manager kiểm tra thẻ có thuộc danh sách này và game có đang Upgrading không. Sau khi áp dụng modifier, nó trừ một lượt chờ và tiếp tục lượt sau nếu có. Guard theo frame ngăn click cũ vô tình dùng luôn thẻ của lượt mới.

Khi tất cả thẻ đã max, các lượt chọn còn chờ được bỏ qua. Bản demo không thêm loại tiền hoặc phần thưởng dự phòng mới.

## Pool và vòng đời object

Queue hiện chứa danh sách instance của từng tag; SetActive(false) đánh dấu instance đã rảnh. Lúc cấp object, pool quét tối đa số instance đang có để tìm một instance rảnh. Nếu không có, pool tạo thêm tới `maxSize`; chạm giới hạn thì trả null. Các bên bắn/spawn kiểm tra null để không gây exception hoặc trừ đạn khi không có projectile.

Vị trí được đặt trước khi bật object. Lần kích hoạt đầu tiên cho phép Awake cache component, rồi `IPoolable.OnSpawn` reset trong cùng lần cấp, trước frame gameplay tiếp theo. Enemy hủy callback Deactivate cũ cả khi bị tắt và khi reset; tránh callback của đời trước tắt nhầm đời mới. Hit flash lưu đúng handle Coroutine để dừng routine đang chạy.

Giới hạn mặc định của mỗi pool là 256; spawner demo giới hạn 80 enemy đang active. Pool có thể phát sinh Instantiate khi mở rộng, nên không nên mô tả bản này là “không allocation” hoặc tuyên bố số FPS khi chưa đo Profiler.

## Công thức chỉ số và dữ liệu demo

| Chỉ số | Thiết lập demo |
|---|---|
| Thời lượng lượt | 180 giây Playing |
| Spawn | Interval giảm tuyến tính từ 1,4 xuống 0,35 giây theo tiến độ lượt; tối đa 80 enemy active |
| Loại enemy | SlimeWater, SlimeWind, SlimeMagma, Vampire; WaveManager tiếp tục tắt |
| XP | Ngưỡng đầu 30; các ngưỡng sau làm tròn `30 × level^1.1` |
| Di chuyển | Đi 2,5; sprint 3,5; dash 10 world unit/giây |
| Rapid Fire | Tổng bonus sau các cấp: 15%, 30%, 50%, 70%, 90% |
| Fleet Foot | Tổng bonus so với tốc đi gốc: 10%, 30%, 50%, 70%, 100% |
| Power Shot | Từng lần chọn cộng 5, 10, 15, 20, 25 damage cho súng và phép |

Súng gốc có khoảng bắn 0,4 giây. Với bonus 90% số phát mỗi giây, khoảng bắn là `0.4 / 1.9 ≈ 0.2105` giây. “Tăng tốc bắn 90%” không có nghĩa là trừ 90% thời gian giữa hai phát.

Fleet Foot dùng các hệ số từng lần chọn `1.1, 1.2, 1.2, 1.2, 1.3`. Modifier cộng `walkSpeed × (value − 1)` vào `bonusSpeed`. Với tốc đi 2,5, tổng bonus là 2,5; tốc đi tối đa là 5. Ultimate dùng `UltimateSpeedBonus` riêng, nên chọn thẻ giữa lúc ultimate hoạt động không biến buff tạm thành chỉ số vĩnh viễn. Khi unload scene, OnDisable chỉ dọn buff và VFX, không đổi vũ khí trên các object đang bị hủy.

Các con số trên là cấu hình khởi đầu cho demo, chưa phải kết quả cân bằng qua nhiều người chơi.

## Kiểm tra

Unity 6000.3.10f1 đã compile và build **Windows x86_64, BuildOptions.None** thành công trên bản sao kiểm thử. BuildReport: **0 lỗi, 1 cảnh báo**, 139.905.450 byte. Cảnh báo CS0414 trong log đến từ biến `isSpawning` chưa được đọc của WaveSpawner đang tắt trong scene. Scene mới và các prefab dưới `Assets/_Game` có **0 Missing Script** trong phép quét của Editor.

**12/12 Play Mode tests pass**, không bỏ qua ca nào. Bộ kiểm nằm trong `Assets/_Game/Tests/PlayMode/SurvivalDemoTests.cs`.

| Nhóm kiểm | Kết quả |
|---|---|
| Ready/Pause chặn sát thương, bắn, ultimate | Pass |
| Pool cấp 256 gem khác nhau, không lấy lại object active; đạt giới hạn trả null; object đã trả được dùng lại | Pass |
| Enemy tái sinh hồi đầy HP; callback chết cũ không tắt lần spawn mới | Pass |
| Một lần nhận 200 XP tạo đủ 3 lượt chọn; double click cùng frame không ăn thêm lượt | Pass |
| Toàn bộ nâng cấp max không làm pause/kẹt lượt | Pass |
| Max Rapid Fire có khoảng bắn dương; đổi giáo/súng và ultimate giữ số đạn | Pass |
| Cất súng đang reload hủy reload; trang bị lại không tự được đầy đạn; reload mới hoàn tất bình thường | Pass |
| Chọn đủ Fleet Foot trong ultimate không giữ lại buff tạm | Pass |
| Chết đi qua Ending trước kết quả; chơi lại 3 lần reset timer, kill count, XP, mana, đạn và singleton audio | Pass |
| Restart trong lúc ultimate hoạt động không giữ buff hoặc trạng thái của lượt trước | Pass |
| Timer kết thúc bằng chiến thắng và ghi nhận kill count | Pass |
| Render Ready ở 1280×720 và 960×540; render Upgrade, Playing, Paused, Victory, Defeat | Pass và đã xem ảnh |

Ca timer thắng rút thời lượng xuống 0,1 giây **trong bộ nhớ của phép kiểm**, không sửa cấu hình scene 180 giây. Phép kiểm reload/card gọi callback thật của UI và cơ chế gameplay; chưa thay thế việc chơi bằng chuột/phím vật lý. Ảnh UI được render qua camera tạm thời để chụp cả Canvas; gameplay thật vẫn dùng Screen Space Overlay.

Executable đã khởi động ngoài Editor trong 8 giây: Direct3D 11, assembly và input khởi tạo; chưa thấy exception trong Player log. Cửa sổ được mở ẩn nên CloseMainWindow không đóng được; công cụ dừng tiến trình sau thời gian kiểm tra. Phép này chưa xác nhận thoát bằng nút Quit hoặc một lượt chơi đầy đủ ngoài Editor.

Bằng chứng cục bộ (thư mục Logs được gitignore):

- `Logs/PortfolioDemo-build-final.log`
- `Logs/PortfolioDemo-playmode-results.xml` và `Logs/PortfolioDemo-playmode.log`
- `Logs/PortfolioDemo-player.log`
- `Logs/PortfolioDemo/ready.png`, `ready-small.png`, `upgrade.png`, `playing.png`, `paused.png`, `victory.png`, `defeat.png`
- `Logs/PortfolioDemo-verification.json`: source runtime/data/test và scene phát hành khớp bản đã kiểm; SHA-256 xác nhận scene cũ và prefab nền không đổi.

Bản chạy ở `Builds/WhisperOfErevale/WhisperOfErevale.exe`. Gói chia sẻ ở `Builds/WhisperOfErevale-Windows.zip`, giữ đầy đủ dữ liệu/DLL cần chạy và loại thư mục BurstDebugInformation_DoNotShip.

Chưa có số đo FPS, GC.Alloc hay bằng chứng cân bằng độ khó qua một lượt 180 giây với người chơi thật.

## Câu hỏi để tự ôn

1. Vì sao pause bằng timeScale vẫn phải chặn input và damage?
2. Nếu một gem làm tăng ba cấp, vì sao cần hàng đợi thay vì chỉ mở bảng thẻ ba lần?
3. Vì sao Queue có sẵn object chưa chứng minh object đó đã rảnh?
4. Vì sao phải hủy Invoke/coroutine khi tái sử dụng enemy?
5. Vì sao Setup vũ khí không nên nạp lại băng đạn mỗi lần trang bị?
6. +90% tốc bắn khác giảm 90% khoảng bắn ở đâu?
7. Vì sao chỉ số nâng cấp lâu dài phải tách khỏi buff ultimate?
8. Khi giới thiệu project, đâu là phần đã có phép kiểm tự động, đâu là phần cần người chơi đánh giá?

## Phần tiếp theo trước khi đưa vào CV

Chơi thử trọn lượt với chuột/phím thật để chỉnh độ khó, độ rõ projectile và âm lượng; kiểm tra giáo bốn hướng; nhờ một người khác tự chạy build. Sau đó quay video 45–60 giây, thêm README có điều khiển/đóng góp cá nhân/nguồn asset và đặt link build cùng source vào CV. Không cần thêm boss, inventory hay save/load cho bản demo này.

## Luồng chọn nâng cấp — 05/12/2026

- Camera combat: trước đây vẫn tạo offset ngẫu nhiên khi `timeScale=0`, còn thời lượng rung không giảm. `ManualCameraControl` giờ hủy rung và giữ camera khi chọn thẻ/pause; không phát lại rung cũ khi tiếp tục. Vị trí follow cũng loại offset rung của frame trước để tránh rung tích lũy vào chuyển động camera.
- Thẻ nâng cấp: `TextGroup` cũ chỉ 100×100 và VerticalLayoutGroup dùng bố cục cố định. `UpgradeUI.Setup` giờ tắt layout cũ, dành vùng bên dưới icon cho tiêu đề/mô tả, bật xuống dòng và tự co chữ, nối ô LevelBadge có sẵn. Giữ nguyên asset giao diện; ellipsis chỉ là chốt chặn cho nội dung dài vượt giới hạn trong tương lai.
- Hai test hồi quy đạt: rung → chọn thẻ/pause → tiếp tục; toàn bộ nâng cấp trong LevelUpManager, mọi cấp, cả Việt/Anh không tràn và nằm trong khung thẻ. Đã xem ảnh render tại 1280×720 và 960×540. Kết quả và ảnh ở `Logs/UpgradeFlow`, XML ở `Logs/UpgradeFlow-tests-final.xml`. Chưa build EXE.

## Animation tương tác thẻ — 05/12/2026

> Đã hoàn tác theo yêu cầu: trở về chọn thẻ ngay, giữ phần sửa chữ và camera pause. Nội dung bên dưới ghi lại thử nghiệm đã bỏ.

- Thẻ xuất hiện lần lượt cách nhau 0,08 giây. Rê chuột nâng/phóng 1,04× và nghiêng nhẹ, thẻ khác giảm sáng. Nhấn giữ làm thẻ lún; kéo ra ngoài rồi thả sẽ không chọn.
- Chọn thẻ: bật nhẹ, ánh sáng quét, thẻ khác mờ, đóng sau 0,38 giây. Toàn bộ chạy bằng thời gian unscaled khi game đang Upgrading. Khung/icon hiện có được giữ; vệt sáng được vẽ bằng UI mesh.
- `UpgradeCardMotion` tạo lớp hình bên trong root thẻ; vùng raycast và thứ tự HorizontalLayoutGroup đứng yên. Animator cũ được tắt ở runtime để tránh cùng điều khiển scale. `UpgradeUI.OnClickUpgrade` đi qua `LevelUpManager.SelectUpgradeAnimated`; manager khóa cả ba thẻ, áp dụng nâng cấp ở cuối animation đúng một lần và hủy callback nếu lượt chơi kết thúc. `SelectUpgrade` vẫn là API áp dụng trực tiếp cho logic/script; khóa khi đang có lựa chọn animated.
- Đã chạy bộ 55 test đạt; sau tinh chỉnh alpha thẻ được chọn, chạy lại ba test tương tác đều đạt. Có kiểm tra raycast thật, giữ/hủy, chọn trùng, giữ pause suốt animation và hủy khi kết thúc lượt. Ảnh hover/held/selected cùng báo cáo ở `Logs/CardMotion`. Chưa build EXE.

## Bộ thẻ upgrade-cards v2 — 05/12/2026

Đã tích hợp 14 PNG và manifest từ `stylized-vfx-lab/public/erevale-ui-v2/upgrade-cards` vào `Assets/_Game/Art/UI/UpgradeCardsV2`, giữ nguyên byte nguồn. Nền/khung/focus có border 9-slice 28 px; hai hoa văn cạnh là Image Simple 28×80, neo giữa cạnh, lật X bên phải. Huy hiệu 32×32 neo đáy, cách mép 6 px. Icon và chữ dùng safe regions từ manifest.

`UpgradeCardTheme.asset` trong Resources/UI chứa bốn bộ sprite, màu, vị trí và Rarity Rules có thể chỉnh trong Inspector. Phân loại hiển thị mặc định: chỉ số cơ bản là Thường; các nhánh kỹ năng là Hiếm ở cấp 1–2, Sử thi cấp 3–4, Huyền thoại cấp 5; chuỗi sét phân loại theo từng nhánh tương ứng. Quy tắc này chỉ chọn skin/nhãn; không đổi tỉ lệ roll, điều kiện mở, chỉ số hoặc modifier. Các UpgradeData giữ nguyên.

`UpgradeCardSkin` thay lớp hình cũ ở runtime, giữ các text/icon và Button hiện có. Dùng font song ngữ cho cả Việt/Anh, màu và cỡ theo manifest. Nhãn Thường/Hiếm/Sử thi/Huyền thoại được bổ sung vào catalog. Focus chỉ bật/tắt viền tĩnh; không có nâng/nghiêng/hold/tween hoặc trì hoãn chọn. Sửa tràn chữ và camera pause trước đó vẫn giữ.

Menu nhập lại: **Tools > Erevale > Import Upgrade Card Kit**. Importer đọc `placement_native` của hoa văn và không ghi đè Rarity Rules đã chỉnh sau lần khởi tạo đầu tiên.

Đạt **4/4 test liên quan**: mọi cấp nâng cấp ở cả hai ngôn ngữ không tràn; bốn khung có đúng sprite/border; hoa văn giữ kích thước và đúng cạnh khi đổi card size; Setup lặp không sinh lớp thừa; nhãn đổi ngôn ngữ và chọn thẻ áp dụng ngay. Đã xem ảnh 1280×720 và 960×540. Kết quả/ảnh ở `Logs/CardKit`, XML `Logs/CardKit-tests.xml`. Chưa build EXE.
