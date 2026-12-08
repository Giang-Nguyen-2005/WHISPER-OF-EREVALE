# Sự kiện săn tinh anh — 02/12/2026

Bổ sung mục tiêu giữa trận vào **SampleScene_GroundCleanA**, sau mốc tiến hóa skill. Đợt này tập trung encounter, tương tác và phần thưởng; không thêm hoặc chỉnh thông số skill.

## Hành vi mới

| Mốc | Tinh anh | HP | Tốc độ | Damage xung | Rương tiếp tế |
|---|---|---:|---:|---:|---|
| 60s báo hiệu, 63s xuất hiện | Amber Sentinel | 600 | 1,35 | 12 | 60 XP, hồi 10 HP, 20 mana |
| 120s báo hiệu, 123s xuất hiện | Dusk Sentinel | 900 | 1,55 | 16 | 90 XP, hồi 15 HP, 25 mana |

Mỗi lượt săn có 3 giây báo vòng vàng trên mặt đất, cách vị trí người chơi lúc báo khoảng 6 đơn vị. Sau khi tinh anh xuất hiện, có **30 giây** để hạ. HUD góc phải dưới có mũi chỉ hướng, khoảng cách, thanh máu và thời gian còn lại.

Tinh anh đuổi người chơi và phát một xung tròn đỏ bán kính 1,9. Đòn có **0,85s báo trước**, rồi **1,1s hồi sức**; đánh khi HUD ghi **EXPOSED** gây thêm 20% damage. Sự kiện không có damage va chạm, và các event trên clip gốc không gây thêm hit thứ hai.

Tinh anh có kháng khống chế vừa phải: freeze tối đa 0,8s, slow tối đa 35%, lực hút 50%, đẩy lùi 35%. Vẫn dùng được các build giáo/Tuyết/Gravity hiện có.

Hạ đúng giờ sẽ rơi rương tại chỗ. Đến trong phạm vi **1,6** và nhấn **E** để nhận; rương hết hạn sau **20 giây**, tối đa đến mốc 175s. Tương tác là lựa chọn có đánh đổi: quay lại lấy tiếp tế hoặc tiếp tục tránh địch. Tinh anh còn rơi gem thường 20/30 XP khi chết, độc lập với phần thưởng rương. HP không vượt trần; mana dùng quy tắc hiện có của Awakening (không nạp thêm khi đang Awakening).

Hết thời gian săn, tinh anh rút lui và không rơi phần thưởng. Hết hạn rương thì mất tiếp tế. Cả hai trường hợp đều **không làm thua trận**, không trì hoãn boss và không thay đổi thời gian wave. Khi đến boss hoặc kết thúc lượt, mục tiêu, vùng báo và rương đang tồn tại được dọn sạch.

Màn kết quả bổ sung **HUNTS x/2** (hạ đúng giờ) và **CACHES x/2** (rương thực sự đã nhận). Đây là thành tích của lượt hiện tại; không cấp thêm gold ngoài công thức thưởng vốn có.

## Tài nguyên tái sử dụng

- Slime Magma/Wind và các clip gốc làm hình của hai tinh anh; đổi kích thước và tint trong prefab riêng.
- `ChestSheet_0`/`ChestSheet_4` trong Valley Ruin Asset Pack làm rương đóng/mở.
- Skin panel và font hiện có cho HUD; vòng báo dùng `CombatTelegraph`.
- Hai prefab mới ở `Assets/_Game/Prefabs/Encounter`; hai EnemyData mới ở `Assets/_Game/Data/Encounter`.

## Luồng code để ôn

`BountyImporter.Configure` tạo prefab/data/pool và gắn director/HUD vào scene mới. Các wave và skill trước đó được giữ nguyên.

`BountyDirector`: **Idle → Warning → Hunting → Cache → Resolved → Idle**. Khi hết giờ hoặc không spawn được thì bỏ qua Cache. Mọi đồng hồ dùng `GameManager.ElapsedTime`, nên pause/chọn thẻ không tiêu thời gian.

`EliteEnemy`: quản lý Chase/Warning/Impact/Recovery, chỉ gây damage ở cuối windup. Khi chết, báo director qua event của đúng instance; hết giờ/disable gỡ callback trước khi thu hồi về pool.

`BountyDirector.Claim`: kiểm tra trạng thái, khoảng cách và HP → đánh dấu đã nhận → hồi máu/mana → cập nhật rương/thông báo → cấp XP cuối cùng. Thứ tự này tránh nhận lặp khi XP mở bảng nâng cấp ngay trong cùng frame. `PlayerHealth.Heal` phát lại event HUD và trả lượng HP hồi thực tế.

`BountyRunUI`: đọc dữ liệu director để cập nhật mũi chỉ hướng và trạng thái; không điều khiển kết quả săn. `FrontEndUI` đọc hai bộ đếm khi mở kết quả.

## Xác nhận và phần bạn tự test

Chỉ biên dịch/cấu hình/build Unity; không chạy gameplay, PlayMode, automated test hay preview UI. Log cục bộ: `Logs/Bounty-build.log`. Bản scene trước tích hợp được giữ ở `Logs/Bounty-scene-before.unity`.

Build Windows thành công: **0 lỗi**, 1 cảnh báo cũ `CS0414` tại `WaveSpawner.isSpawning`. Preflight không thấy missing script trên scene hoặc prefab.

Ưu tiên tự kiểm tra: hai mốc săn; né xung đỏ và đánh lúc EXPOSED; hạ đúng giờ rồi nhấn E nhận một lần; để quá giờ săn/rương; pause/chọn thẻ giữ đồng hồ; chết/restart/boss không còn mục tiêu cũ; kết quả đếm HUNTS và CACHES đúng.

Để thử nhanh, sau khi nhấn Play có thể đổi `hunts.startsAt` trên `GameManager > BountyDirector` thành 10 và 50 giây. Thoát Play để khôi phục mốc chuẩn; không cần sửa scene lưu trên đĩa.

Import lại bằng **Tools > Demo > Configure Optional Elite Hunts** khi mở GroundCleanA. Chạy công cụ này sau nếu vừa cấu hình lại encounter gốc.
