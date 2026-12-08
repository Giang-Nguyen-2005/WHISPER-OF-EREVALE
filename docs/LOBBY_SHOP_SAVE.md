# Sảnh, shop và save — v0.1

> Bản mới dùng CampHub đi lại, shop sáu nhánh và tiến độ bốn màn; xem [báo cáo campaign](CAMP_CAMPAIGN_AND_SHOP.md). Báo cáo này giữ mốc UI cũ để tham khảo.

GroundCleanA, 01/12/2026. Game mở ở sảnh trong cùng scene, dùng map làm nền. Vòng chơi: **sảnh → trận → kết quả/thưởng → sảnh/shop → trận mới**. Play Again và Restart bắt đầu trận mới; Lobby trở về sảnh. Bỏ dở từ pause không nhận tiền.

## Trước và sau

| Trước | Hiện tại |
|---|---|
| Màn bắt đầu/kết quả phẳng | Sảnh, shop, settings, credits, pause và kết quả dùng bộ khung vàng có sẵn |
| Chết/chơi lại, không có tiến trình lâu dài | Tiền và ba nâng cấp giữ qua các lượt và qua lần mở game |
| Chưa có thưởng sau trận | Nhận gold một lần cho mỗi lượt kết thúc; kết quả đếm tiền và báo đã lưu |
| Nhặt gem khi chạm gần | Có GemMagnet bán kính cơ bản 1 unit, tăng bằng nâng cấp shop |
| Cài đặt mặc định | Master/music/SFX, fullscreen/windowed; lưu cùng profile |

## Shop

Mỗi món tối đa 3 cấp, có hiệu lực **từ lượt tiếp theo**. Nâng cấp trong trận vẫn reset khi bắt đầu lượt mới.

| Món | Hiệu ứng mỗi cấp | Giá cấp 1 / 2 / 3 |
|---|---|---|
| Vitality | +5 HP tối đa và khởi đầu | 20 / 45 / 80 gold |
| Gem Reach | +0,35 tầm hút; tổng 1 / 1,35 / 1,70 / 2,05 unit | 15 / 35 / 65 gold |
| Arcane Spark | +5 mana khởi đầu; tối đa +15 | 25 / 50 / 90 gold |

Nút mua khóa khi thiếu tiền hoặc đạt tối đa. Giao dịch ghi file thành công rồi mới công bố tiền/cấp mới; double-click được chặn ngắn để tránh vô tình mua hai cấp.

Gold sau lượt: `floor(kill / 3) + 2 × floor(min(thời gian, 180) / 30) + 30 nếu thắng`, giới hạn 250/lượt. Phần thời gian chỉ có khi đã hạ ít nhất một địch. Thắng/thua đều có thể nhận gold; quit/abandon giữa trận không có thưởng.

## Save và settings

- File: `%USERPROFILE%/AppData/LocalLow/DefaultCompany/Whisper of Erevale/profile-v1.json` trên Windows.
- File được ghi khi nhận thưởng, mua hoặc đổi settings; mở game rồi chưa làm gì có thể chưa tạo file.
- Ghi qua file tạm rồi replace, giữ `.bak`. Đọc lỗi thì thử backup; file chính không đọc được được giữ một bản `.corrupt-…` trước khi dùng profile mới.
- Journal giữ 32 mã lượt gần nhất để không cộng lại thưởng của cùng một lượt. Không resume trận đang chơi dở.
- Nếu ghi lỗi: không trừ tiền mua; kết quả có Retry Save. Settings preview ngay và lưu sau một khoảng ngắn, lúc rời cửa sổ hoặc thoát game.
- Chế độ windowed dùng 1280×720; fullscreen dùng độ phân giải màn hình. Editor chỉ ghi lựa chọn fullscreen, không thay cửa sổ Unity Editor.

## UI và animation tái sử dụng

Khung `RectangleBox_96x96` và `Button_52x14` được chép vào `Art/UI/FrontEnd`, cấu hình Point và 9-slice; PNG gốc không sửa. Coin, heart, gem, mana và họa tiết dùng sprite có sẵn. SnowSpiritIdle là companion ở sảnh; GuardBreak làm hiệu ứng mua thành công. Button có hover/nhấn, cửa sổ fade/dịch nhẹ, số tiền tăng dần; toàn bộ animation menu dùng thời gian unscaled để chạy khi pause.

`FrontEndTheme.asset` giữ sprite/font/credits. Có thể chỉnh theme và nội dung credits trong Inspector. Menu tạo lại: **Tools > Demo > Configure Lobby Shop and Save UI**.

## Code để ôn

- `PlayerProfile`: dữ liệu profile, giá, mua, thưởng theo mã lượt, atomic save/backup và settings.
- `GameManager`: áp dụng bonus một lần khi BeginRun, claim thưởng khi kết thúc, phân biệt replay với về sảnh.
- `GemMagnet` / `ExpGem.BeginPull`: tìm và hút gem, không cần sửa sprite/physics gốc.
- `FrontEndUI`: cửa sổ, shop, kết quả, settings và chuyển cảnh; `FrontEndMotion` dùng unscaled time.
- `SurvivalRunUI`: giữ HUD gameplay, nhường menu cho FrontEndUI khi có theme.
- `AudioManager`: áp dụng volume được lưu, dùng lại audio source hiện tại.

## Bạn tự thử

Theo yêu cầu, không chạy PlayMode/test tự động, không tự chơi UI hoặc chụp preview. Chỉ biên dịch/cấu hình/build. Các test menu cũ cần cập nhật cho giao diện và luồng mới trước khi dùng lại.

Build Windows thành công, 0 lỗi; scene/prefab không có missing script. Log: `Logs/FrontEnd-build.log`. Source trong workspace chính khớp bản đã build; PNG skin là bản sao nguyên byte của asset gốc, chỉ thêm metadata 9-slice riêng.

1. Bắt đầu từ sảnh, chơi một lượt thắng/thua, kiểm tra gold và Play Again/Lobby.
2. Mua một cấp, đóng/mở game; kiểm tra tiền/cấp còn đúng và HP/mana/tầm hút có hiệu lực khi vào lượt mới.
3. Đổi volume/fullscreen, thoát/mở lại; thử settings từ pause, Escape để về pause rồi resume.
4. Kiểm tra nút thiếu tiền/max cấp và nhấn nhanh nhiều lần không mua ngoài ý muốn. Không dùng file profile đang chơi thật để thử phá dữ liệu.
