# Điều khiển súng và giáo

## Hiện tại (22/12/2026): lướt giáo

Trong màn chỉ còn **WASD, Space, R**. Chuột phải và phím Z không còn tác dụng.

| Thông số | Giá trị | Nơi chỉnh |
|---|---|---|
| Quãng lướt | 13,9 đơn vị/giây × 0,18 giây ≈ 2,5 đơn vị | `Data/Demo/PlayerData.asset` |
| Không mất máu | Cả lúc lướt và thêm 0,1 giây | `PlayerMovement.dashGrace` |
| Hồi chung cho lướt và đâm | 2,5 giây; Quickstep giảm 0,5 giây mỗi bậc, không dưới 1 giây | `PlayerMovement.dashLanceCooldown` |
| Súng tạm dừng khi đâm | 0,667 giây | `SpearWeapon.lanceDuration` |

- Có bấm hướng thì lướt theo hướng đi; đứng yên thì theo hướng ngắm.
- Khi lướt, collider người chơi bỏ qua layer quái (`Collider2D.excludeLayers`) nhưng vẫn chạm tường. Mặt nạ cũ được trả lại khi lướt xong, bị ngắt, chết hoặc component tắt.
- Đòn chạm khi lướt xong (khoảng 0,18 giây sau khi bấm), vẫn trong lúc không mất máu.
- Vùng trúng gồm quãng đường đã lướt (rộng 1,1) và tầm đâm phía trước. Mỗi quái trúng một lần mỗi lượt lướt. Quái ở phía sau bị đẩy ra xa người chơi.
- Đòn chặn lúc lướt không tiêu Khiên Vọng Âm.
- Khi Awakening, Space vẫn lướt và không mất máu nhưng không đâm.

Luồng code: `InputHandler` → `PlayerMovement.TryDash()` → `PlayerCombat.TryDashThrust()` → `SpearWeapon.BeginDashThrust()` → event chạm đòn của VFX → `VongAmCombat.TryDetonate()`. Quãng lướt đếm theo bước vật lý nên không đổi theo FPS hay khi pause. Test: `DashLanceTests`.

**Tự ngắm là mặc định.** `PlayerProfile.manualAim = false`, kể cả save cũ chưa có trường này. Cài đặt đổi sang ngắm chuột: giữ chuột trái để bắn, F nạp đạn.

---

## Lịch sử: bản điều khiển bằng chuột phải

Phần dưới mô tả bản trước. `HandleMouseCombat()` vẫn giữ nhánh đâm đứng yên cho test hồi quy, nhưng không còn phím nào gọi tới.

> Cập nhật visual v2: đòn giáo dài 20/30 = 0,667 giây, tự về súng sau mốc này; impact f6 và cooldown vẫn 3 giây. Xem [bản thay visual mới](VISUAL_V2_REPLACEMENT.md).

Áp dụng trên GroundCleanA. Đây là bước tiếp theo sau [Arcane Lance v1](ARCANE_LANCE_INTEGRATION.md).

| Trước | Hiện tại |
|---|---|
| Phím 2/3 đổi giáo/súng; chuột trái đánh vũ khí đang cầm | Súng mặc định; giữ chuột trái bắn, nhấn chuột phải đâm giáo |
| Giáo hồi 0,5 giây, tiếp tục cầm sau khi đâm | Giáo hồi 3 giây từ lúc bắt đầu đâm, tự về súng sau 0,4 giây |
| HUD chỉ báo dấu và hộ thân | Thêm `RMB SPEAR READY`, trạng thái đang đâm và số giây hồi chiêu |

Giáo vẫn gây 30 damage, tầm 2 unit, chạm f4/30 FPS, đẩy lùi và kích hoạt Vọng Âm. Súng và wave giữ các thông số hiện có; đây là bước đổi điều khiển trước khi cân lại sức mạnh.

## Quy tắc thao tác

- Nhấn hai nút cùng lúc: giáo được ưu tiên nếu sẵn sàng. Hồi chiêu chưa xong thì súng vẫn bắn bình thường.
- Mỗi lần nhấn chuột phải chỉ đâm một lần; không giữ để tự đâm, không xếp hàng lệnh trong thời gian hồi.
- Trong 0,4 giây đâm, súng tạm dừng. Hết động tác, súng trở lại và bắn tiếp nếu còn giữ chuột trái.
- Giáo ngắt lần nạp đạn đang chạy; số đạn không được làm đầy. Khi về súng và giữ chuột trái với băng trống, việc nạp bắt đầu lại.
- Click trên UI không khởi động đòn. Pause và màn nâng cấp đóng băng hồi chiêu cùng động tác.
- Awakening ngắt giáo đang chờ, giữ cooldown và dùng chế độ bắn riêng. Kết thúc Awakening luôn trở lại súng trong chế độ chuột này.
- Phím 1/2/3 không đổi vũ khí trong GroundCleanA. Scene cũ vẫn dùng nhánh điều khiển cũ khi `mouseCombat` tắt.

## Luồng code để ôn

1. `InputHandler` đọc giữ LMB và nhấn RMB, chạy trước các script mặc định để giảm lệch một frame.
2. `PlayerCombat.HandleMouseCombat()` kiểm tra gameplay, UI, Awakening và trạng thái hồi động tác; khi RMB hợp lệ thì chuyển tạm sang giáo rồi gọi `Attack()`.
3. `SpearWeapon` sở hữu cooldown nên đổi vũ khí không reset. Sát thương vẫn do event f4 của VFX quyết định.
4. Sau `AttackDuration`, `PlayerCombat` gọi `SwitchWeapon(gunWeapon)`, phục hồi icon/đạn đúng số còn lại và xử lý LMB.
5. `UltimateController` lưu `WeaponToRestore` trước khi ngắt đòn để tránh trở lại giáo sau Awakening.

`ArcaneLanceImporter` cấu hình `mouseCombat`, cooldown 3 giây và duration 0,4 giây khi import lại scene. Kiểm tra Unity và ảnh HUD được ghi ở `Logs/MouseCombat-*`.

## Kết quả kiểm tra

Unity PlayMode đạt **33/33**: gồm 29 kiểm tra survival/Vọng Âm/Arcane Lance và 4 kiểm tra điều khiển mới cho ưu tiên RMB, tự về súng, giữ đạn, UI, pause, phím số, hồi chiêu, reload và Awakening. Build Windows thành công, 0 lỗi và 1 warning cũ `WaveSpawner.isSpawning`; scene/prefab không có missing script. Đã xem ảnh menu ở 960×540 và HUD cooldown trong scene thật. Kiểm tra dùng cùng hàm định tuyến với input runtime; chưa có lượt chơi cân bằng bằng chuột thật.

![HUD hồi chiêu giáo](MouseCombat.png)
