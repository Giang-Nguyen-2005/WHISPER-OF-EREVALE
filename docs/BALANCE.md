# Cân bằng chỉ số và đường cong độ khó

Cập nhật 22/12/2026. Tài liệu này ghi các con số đang dùng trong bản CV, công thức tính và cách tinh chỉnh tiếp bằng số liệu thật thay vì cảm tính.

## Vấn đề trước khi sửa

Bốn màn campaign dùng **timeline wave gần như giống nhau** (6 giai đoạn cùng mốc thời gian, cùng nhịp spawn, cùng HP quái). Khác biệt duy nhất giữa các màn là tên giai đoạn thứ ba và tỉ lệ quái: Venom nhiều Runner hơn, Frozen nhiều Bulwark hơn, Eclipse nhiều Hexcaster hơn. Boss tăng HP theo màn (2600 → 3600). Người chơi đã mua nâng cấp ở trại nên màn 3–4 dễ hơn màn 1 tính theo sức mạnh tương đối, đường cong độ khó bị đi xuống. Phần thưởng vàng cũng không phụ thuộc màn.

## Giải pháp: hệ số độ khó theo màn (data-driven)

Mỗi `CampaignCatalog.Stage` có thêm khối **Difficulty**, chỉnh trực tiếp trong `Assets/_Game/Data/Encounter/Campaign.asset`:

| Màn | HP quái | Sát thương quái | Khoảng spawn | Thưởng vàng khi thắng |
|---|---|---|---|---|
| Mire Fen | ×1.00 | ×1.00 | ×1.00 | +0 |
| Venom Hollow | ×1.15 | ×1.10 | ×1.00 | +10 |
| Frozen Bastion | ×1.30 | ×1.20 | ×0.97 | +20 |
| Eclipse Sanctum | ×1.45 | ×1.30 | ×0.95 | +30 |

Riêng **Swarm không nhân HP theo màn** (`healthScalesWithStage` tắt trong `Swarm.asset`), để luôn chết sau 1 viên ở cả bốn màn.

- `StageDifficulty` (static, `Scripts/Core/StageDifficulty.cs`) đọc màn hiện tại qua `StageRun.Current`. Ngoài campaign (sandbox, test) mọi hệ số bằng 1.
- `EnemyBase.ResetEnemy` tính `MaxHealth` theo hệ số mỗi lần lấy từ pool. Thanh máu boss/tinh anh đọc `MaxHealth` thay vì `data.maxHealth`.
- Sát thương tiếp xúc, đạn Hexcaster và xung của tinh anh đi qua `ContactDamage`.
- **Boss không nhân hệ số** (`ScalesWithStage => false`) vì HP boss đã chỉnh riêng trong data từng boss, và ngưỡng 50% cuồng nộ phải khớp với thiết kế đòn đánh.
- `EnemySpawner` nhân khoảng spawn của mọi giai đoạn; `maxAlive` giữ nguyên để không vượt ngân sách hiệu năng của pool.
- `GameManager.TryClaimReward` cộng thưởng vàng của màn khi thắng: màn khó trả nhiều hơn, nên đường cong độ khó cũng là đường cong kinh tế.
- Test `PolishBalanceTests.CampaignDifficultyNeverDecreases` chặn việc vô tình làm màn sau dễ hơn màn trước.

## Bảng số đòn để hạ (súng mặc định)

Súng: 50 sát thương/viên, 0,4 giây/viên, nạp 1,25 giây. Băng đạn trong các màn do `AmmoLoadout` quyết định, **không phải** `GunData.magSize`: Ricochet 12, Pin 8, Return 6 viên. Với Ricochet mặc định, một chu kỳ 12 viên + nạp mất khoảng 6 giây, tức ~100 DPS duy trì lên một mục tiêu (125 DPS khi chưa phải nạp), chưa tính viên nảy (tối đa 2 lần, mỗi lần còn 80% sát thương). Số viên = ⌈HP ÷ 50⌉, chỉ tính viên bắn trúng trực tiếp.

| Quái | HP gốc | Mire | Venom | Frozen | Eclipse | XP |
|---|---|---|---|---|---|---|
| Swarm | 50 | 1 | 1 | 1 | 1 | 10 |
| Runner | 70 | 2 | 2 | 2 | 3 | 15 |
| Hexcaster | 90 | 2 | 3 | 3 | 3 | 20 |
| Bulwark | 240 | 5 | 6 | 7 | 7 | 25 |
| Amber Sentinel (tinh anh 60s) | 600 | 12 | 14 | 16 | 18 | 20 + thưởng săn |
| Dusk Sentinel (tinh anh 120s) | 900 | 18 | 21 | 24 | 27 | 30 + thưởng săn |

Swarm luôn chết sau 1 viên để cảm giác "dọn đàn" không đổi; áp lực tăng ở Runner, Hexcaster và Bulwark, đúng các vai trò buộc người chơi đổi vị trí và dùng giáo.

## Sống sót của người chơi

HP gốc 50 (+5 mỗi bậc Vitality, tối đa +15), bất tử 0,5 giây sau mỗi đòn. Số đòn chịu được với 50 HP:

| Nguồn | Mire | Eclipse |
|---|---|---|
| Swarm / Runner (5) | 10 | 9 (6 dmg) |
| Hexcaster đạn (7) | 8 | 6 (9 dmg) |
| Bulwark (12) | 5 | 4 (16 dmg) |

Khiên Vọng Âm chặn một đòn mỗi 3 giây khi lướt giáo nổ Ấn, và cả lượt lướt (0,18 giây + 0,1 giây) không mất máu, nên người chơi dùng combo đúng có thêm khoảng 1 đòn mỗi lần giao tranh. Thông số người chơi chưa đổi trong đợt này; số liệu từ log bên dưới sẽ quyết định có cần tăng HP gốc hay không.

## Đường XP

Ngưỡng tuyến tính `120 + 105 × (cấp − 1)` (trước đây `30 + 14 × (cấp − 1)`). Tổng XP để đạt cấp N là `120(N−1) + 52,5(N−1)(N−2)`: cấp 5 cần 1.110 XP, cấp 10 cần 4.860 XP. Quái đông hơn và ngọc dễ nhặt hơn nên ngưỡng phải cao hơn nhiều: với ngưỡng cũ, bot đã chọn khoảng 25 thẻ khi tới boss. Bản mới đo được 12 thẻ ở Mire Fen (tính cả thẻ khởi đầu), lên cấp đầu ở giây 13.

## Nhịp trận đấu (cập nhật 22/12/2026)

Người chơi đi bộ 2,5. Trước đây không quái thường nào đuổi kịp và 30 giây đầu chỉ có một Swarm mỗi 1,15 giây.

| | Cũ | Mới |
|---|---|---|
| Swarm: tốc độ / HP | 1,25 / 60 | 1,6 / 50 |
| Runner: tốc độ | 2,45 | 2,9 |
| 0–30s: khoảng spawn / quái mỗi đợt / tối đa | 1,15s / 1 / 12 | 0,4s / 1 / 30 |
| 30–60s | 0,95s / 2 / 22 | 0,6s / 2 / 40 |
| 60–100s (Mire Fen) | 1,1s / 2 / 28 | 0,95s / 2 / 38 |
| 100–140s (Mire Fen) | 1,15s / 3 / 36 | 1,0s / 3 / 42 |
| 140–165s (Mire Fen) | 0,9s / 3 / 42 | 0,8s / 3 / 48 |
| Bán kính hút ngọc | 1 + 0,35 mỗi bậc | 2 + 0,35 mỗi bậc |

Ba màn sau thưa hơn từ giây 60, vì quái trâu hơn và mỗi trận chỉ còn khoảng 10–12 thẻ (khoảng spawn chưa nhân hệ số màn / tối đa):

| Màn | 60–100s | 100–140s | 140–165s |
|---|---|---|---|
| Venom Hollow | 1,15s / 34 | 1,4s / 36 | 1,25s / 38 |
| Frozen Bastion | 1,3s / 32 | 1,7s / 32 | 1,6s / 34 |
| Eclipse Sanctum | 1,4s / 30 | 1,9s / 30 | 1,8s / 32 |

**Đợt quái vây sau WA08**. Đợt đầu xuất hiện ở giây 40 / 38 / 36 / 34 theo thứ tự chiến dịch. Người chơi có 10 / 8 / 6 / 4 giây làm quen với Runner sau khi đổi wave ở giây 30. Hai đợt sau giữ mốc 90 và 150. Ba vòng có tối đa 30 / 26 / 28 quái, báo trước 2 giây và dừng khi đạt 60 / 58 / 60 quái còn sống. Tinh anh vẫn xuất hiện ở giây 60 và 120.

### WA08 — Đo lại sau khi chỉnh Awakening

Awakening cần 60 mana, hoạt động 6 giây và bắn cách nhau 0,14 giây. Thời gian dư giữa hai khung hình được tính vào lần bắn kế tiếp, tối đa bù nửa chu kỳ. Lý thuyết khoảng 43 viên nếu đủ thời gian và pool. Giữ sát thương gốc của súng, giáo và Vọng Âm để đánh giá riêng thay đổi nhịp trận.

Log trận và AutoBalance bổ sung số lần bật chiêu (`awakenUses`), số viên tạo thành công (`awakenShots`) và số dấu kích nổ (`echoDetonations`). Số viên bắn ra không phản ánh số viên trúng. Các lượt cũ thiếu ba trường này cần tách riêng. Chưa chạy lại Unity sau WA08.

Khi so sánh, giữ cùng màn, bậc trại và chế độ ngắm. Ghi ba lượt chỉ bắn và ba lượt kết hợp lướt, so cấp lúc boss xuất hiện, lượng máu mất và thời gian diệt boss. Ghi riêng lượt thua trước boss. Số liệu bot bên dưới thuộc bản cũ.

**Hút toàn bộ ngọc:** hạ tinh anh, hoặc boss xuất hiện, sẽ kéo mọi viên ngọc trên sân về người chơi.

### Đo bằng bot

`WhisperOfErevale.exe -autobalance <số trận> -autostage <scene> -balancelabel <tên> -balanceseed <seed đầu> -balanceshop <bậc> -balanceout <thư mục>` cho bot tự chơi và ghi mỗi trận một dòng JSON. Không đụng file save.

**Bot không phải người chơi.** Nó né quái thường gần như không mắc lỗi, nhưng không né đòn boss theo cảnh báo, không hồi máu và chọn thẻ ngẫu nhiên. Chỉ dùng để so hai bộ số liệu, không dùng để đoán tỉ lệ thắng của người thật. Trận quá 420 giây bị tính là hết giờ.

Mire Fen, 12 trận mỗi bản, cùng seed, trại chưa nâng cấp:

| | Cũ | Mới |
|---|---|---|
| Thắng | 11/12 (1 hết giờ) | 8/12 (3 chết trước boss, 1 hết giờ) |
| Trận có mất máu trong 60 giây đầu | 0 | 1 |
| Lên cấp lần đầu (trung bình) | giây 11 | giây 13 |
| Số thẻ khi gặp boss | 24,8 | 12 |
| Số quái hạ | 346 | 535 |
| Quái sống cùng lúc, cao nhất | 36 | 57 |
| Thời gian đánh boss (trung bình) | 91s | 95s |

Ba màn sau, 6 trận mỗi ô. "Số cũ" là bộ số cũ chạy trên code mới, nên vẫn có bán kính hút ngọc 2 và hút toàn bộ ngọc:

| Màn | Số cũ: tới boss / thắng | Mới: tới boss / thắng |
|---|---|---|
| Venom Hollow | 6 / 6 | 6 / 4 |
| Frozen Bastion | 4 / 1 | 6 / 0 (5 hết giờ) |
| Eclipse Sanctum | 5 / 0 (2 hết giờ) | 6 / 0 (4 hết giờ) |

Chưa đạt: bot hầu như không mất máu trong phút đầu, và trận boss ở hai màn cuối quá dài với bot. Cần người chơi thật xác nhận trước khi giảm HP boss.

## Kinh tế vàng

`RewardAmount = kills/3 + 2 × (giây sống ÷ 30, tối đa 180s) + 30 nếu thắng`, cộng thưởng màn, tối đa 250 mỗi lượt. Tổng giá 6 nâng cấp × 3 bậc là 995 vàng. Ví dụ một lượt thắng Mire Fen với 150 kill: 50 + 12 + 30 = 92 vàng, Eclipse: 122 vàng. Từ khi quái đông hơn, bot hạ khoảng 535 con mỗi trận Mire Fen, tức khoảng 220 vàng nếu thắng (trước là khoảng 157), nên có thể mua đủ trại sau khoảng 5 lượt thắng. Công thức vàng chưa được chỉnh lại.

## Tinh chỉnh bằng số liệu: balance log

`RunTelemetry` tự gắn vào `GameManager` và ghi mỗi lượt kết thúc một dòng JSON vào:

```
%USERPROFILE%\AppData\LocalLow\DefaultCompany\Whisper of Erevale\balance-log.jsonl
```

(đường dẫn `Application.persistentDataPath`). Ví dụ minh họa định dạng một dòng (số liệu không phải từ lượt chơi thật):

```json
{"utc":"2026-12-18T14:02:11Z","stage":"venom_hollow","won":true,"seconds":243.5,"bossFightSeconds":63.5,"kills":187,"level":11,"levelAtBoss":10,"damageDealt":41250,"damageTaken":64,"hitsTaken":9,"lowestHealth":12,"maxHealth":60,"enemyHealthMultiplier":1.15,"enemyDamageMultiplier":1.1,"spawnIntervalMultiplier":1.0}
```

Cách đọc để chỉnh:

| Dấu hiệu sau 3–5 lượt mỗi màn | Chỉnh |
|---|---|
| `lowestHealth` thường > 60% HP và thắng dễ | tăng `enemyDamage` hoặc giảm `spawnInterval` của màn đó |
| Chết trước boss nhiều lần (`levelAtBoss = -1`) | giảm `enemyHealth` hoặc `enemyDamage` 0,05–0,1 |
| `bossFightSeconds` > 120 | DPS quá thấp so với HP boss: giảm HP boss trong data, hoặc giảm `enemyHealth` để có thêm XP trước boss |
| `bossFightSeconds` < 30 | tăng HP boss của màn |

Màn kết quả cũng hiển thị cấp đạt được, sát thương gây ra/nhận và thời gian đánh boss để người chơi thấy tiến bộ.
