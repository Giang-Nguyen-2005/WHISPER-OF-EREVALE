# Wave và Mire Warden

GroundCleanA, 01/12/2026. Mục tiêu mới: **phát triển build trong 3 phút → hạ Mire Warden để thắng**. Đủ 180 giây không còn tự thắng. Thời gian kết quả bao gồm cả trận boss; pause và chọn thẻ không tính vào thời gian chơi.

## Khác biệt

| Phần | Trước | Hiện tại |
|---|---|---|
| Spawn | Chọn ngẫu nhiên loại địch, interval giảm dần | 6 giai đoạn có thành phần, số lượng và giới hạn địch riêng |
| Enemy | Dùng các prefab chung | 4 biến thể riêng: Swarm, Runner, Bulwark, Hexcaster |
| XP | Ngưỡng tăng theo lũy thừa | 30 XP đầu, ngưỡng tiếp theo tăng 14 mỗi cấp: 30, 44, 58, 72… |
| Kết thúc | Tự thắng sau 180s | Boss xuất hiện tại 180s; chỉ thắng khi boss chết |
| HUD | Countdown sống sót | Countdown tới boss, tên giai đoạn, máu boss và báo hành động/EXPOSED |

## Nhịp wave

| Thời gian | Giai đoạn | Spawn | Cap địch thường |
|---|---|---|---|
| 0–30s | First Contact | 1 địch/1,15s; Swarm | 12 |
| 30–60s | Quickening | 2 địch/0,95s; 65% Swarm, 35% Runner | 22 |
| 60–100s | Crossfire | 2 địch/1,1s; thêm 25% Hexcaster | 28 |
| 100–140s | Break the Line | 3 địch/1,15s; thêm Bulwark | 36 |
| 140–165s | Last Push | 3 địch/0,9s; đội hình hỗn hợp | 42 |
| 165–180s | Gather Your Strength | Ngừng sinh địch mới; dọn địch còn lại và nhặt gem | — |

Tỷ lệ giai đoạn hỗn hợp cuối: Swarm 35%, Runner 30%, Bulwark 20%, Hexcaster 15%. Các con số là thông số ban đầu để chơi thử; chưa có số liệu cân bằng. Địch sinh cách player 9–12 unit. WaveSpawner cũ được tắt trên scene mới để tránh hai hệ cùng spawn.

## Vai trò địch

| Loại | HP | Tốc độ | Damage | XP/gem |
|---|---:|---:|---:|---:|
| Swarm | 60 | 1,25 | 5 | 10 |
| Runner | 70 | 2,45 | 5 | 15 |
| Bulwark | 240 | 0,8 | 12 | 25 |
| Hexcaster | 90 | 1,05 | 7 | 20 |

Bulwark lớn hơn, chỉ chịu 30% lực đẩy. Hexcaster có dấu báo vàng 0,35s trước động tác bắn, mỗi lần chuẩn bị chỉ bắn một phát; đạn tốc độ 3,2. Địch dùng prefab/data biến thể trong `Assets/_Game/Prefabs/Encounter` và `Assets/_Game/Data/Encounter`, giữ asset gốc. Pool gốc vẫn có thể gọi nhưng không prewarm 120 địch không dùng; pool biến thể được tạo sẵn theo nhu cầu mới.

## Mire Warden

- Dùng art slime mẫu phóng lớn 2,6 lần; HP 2600, tốc độ đuổi 1,2. Có 2,5s xuất hiện trước khi bắt đầu truy đuổi.
- **Lao:** khóa hướng khi bắt đầu báo vùng đỏ; chờ 0,9s rồi lao 0,65s với tốc độ 8,5. Damage 16, mỗi lần lao đánh player tối đa một lần.
- **Dậm:** báo vòng đỏ 1s; bán kính 2,4, damage 14. Damage theo vùng đã báo, không dựa vào callback animation slime cũ.
- **EXPOSED:** đứng hồi sau chiêu khoảng 1,2–1,4s và nhận thêm 25% damage. Đây là cửa sổ phản công bằng giáo.
- **Dưới 50% HP:** báo lao còn 0,6s; báo dậm còn 0,75s, bán kính 2,8; damage cả hai chiêu 18. Hồi chiêu/động tác ngắn hơn.
- Pha sau gọi hai địch nhỏ mỗi 8s nếu đang có ít hơn 8 địch thường; địch cũ không bị xóa đột ngột khi boss tới.
- Đóng băng boss tối đa 0,5s, làm chậm tối đa 20%, chịu 15% lực đẩy và không bị kéo bởi Gravity. Các skill vẫn gây damage bình thường.

## Code để ôn

`EnemySpawner`: timeline và chọn địch theo trọng số, giới hạn batch, thời gian nghỉ và spawn boss một lần. `BossEnemy`: state machine Arrival/Chase/Warning/Attack/Recovery, vùng đánh và kháng khống chế. `CombatTelegraph`: hình cảnh báo pixel dựng bằng code, tái sử dụng theo enemy. `GameManager`: đăng ký boss, thắng khi boss chết và giữ thời gian thực tế sau phút 3. `ExperienceManager`/`ExpGem`: ngưỡng XP tuyến tính và thưởng theo loại địch. `EncounterImporter`: tạo biến thể, pool và cấu hình scene; menu **Tools > Demo > Configure Wave and Mire Warden Encounter**.

## Bạn tự chơi thử

Không chạy PlayMode, test tự động hoặc tự chơi gameplay ở đợt này, theo yêu cầu. Chỉ biên dịch/cấu hình/build Windows. Kết quả 41/41 của đợt skill trước không phải kết quả của thay đổi này; các test kỳ vọng tự thắng sau 180s cần cập nhật khi dùng lại.

Build Windows đã thành công: 0 lỗi, 1 warning cũ về `WaveSpawner.isSpawning`; kiểm tra dữ liệu build không có missing script trong scene/prefab. Log: `Logs/Encounter-build-final.log`. Scene, map và clip giáo gốc được giữ nguyên; code trong workspace chính khớp bản đã biên dịch.

1. Chơi đủ 3 phút: kiểm tra độ đông địch, tốc độ lên cấp và có hoàn thiện được một nhánh skill không.
2. Đánh boss: thử né lao/dậm, phản công lúc EXPOSED và kiểm tra pha dưới 50% HP. Thử cả Snow/Gravity và súng–giáo.
3. Thử pause/chọn thẻ giữa lúc boss báo chiêu, chết khi boss còn sống, hạ boss rồi Play Again; wave, HP, XP và boss phải bắt đầu lại.

Muốn thử boss nhanh trong Editor: tạm đổi **GameManager > Survival Duration** từ 180 xuống 15 trước Play, sau đó trả về 180. Không cần chạy lệnh hay thêm phím debug.
