# Pixel art: cảnh báo, số sát thương, UI, nền đất

Mọi hình trong phần này đều vẽ bằng script, không tải từ ngoài. Muốn đổi màu hay hình thì sửa script, chạy lại, rồi nhập vào Unity.

| Script (cần Python, Pillow, numpy, fontTools) | Kết quả |
|---|---|
| `Tools/PixelFX/make_combat_fx.py` | `Resources/CombatFX`: chữ số, tia lửa, khói, lấp lánh; `Art/UI/Icons`: icon thẻ và kỹ năng |
| `Tools/PixelFX/make_pixel_ui.py` | `Art/UI/PixelHud`: khung, nút 4 trạng thái, thanh máu, ô kỹ năng |
| `Tools/PixelFX/make_pixel_font.py` | `Art/UI/PixelFont/ErevalePixel.ttf`: font tiếng Việt |
| `Tools/PixelFX/make_ground_details.py` | `Resources/CombatFX/GroundDetails.png`: cỏ, sỏi, hoa, nấm cho 4 màn |
| `Tools/PixelFX/recolor_combo.py` | Đổi huy hiệu combo từ hồng sang vàng, chạy sau `export-hud.mjs` |

Sau khi chạy script: trong Unity chọn **Erevale > Art > Import Pixel Art**. Luôn chạy mục này sau cùng, vì các importer cũ hơn sẽ trỏ khung và icon về hình cũ.

## Quy ước

- Thế giới: 32 pixel một đơn vị. UI: một pixel hình bằng 4/3 đơn vị trên canvas 1280x720, tức 2 pixel màn hình ở 1080p. Cỡ chữ nét nhất trên canvas đó là 16, 24, 32, 40.
- Cam đỏ: nguy hiểm từ địch. Xanh cyan: Vọng Âm và lướt. Vàng: phần thưởng, tiến trình. Xanh lá: hồi máu.
- Lọc điểm (Point), không nén, không chuyển màu mượt.

## Mã chính

- `CombatTelegraph`, `Shaders/GroundWarning`: vùng cảnh báo, dùng cùng con số với vùng gây sát thương.
- `DamageNumbers`, `PixelFx`: số và hiệu ứng, dùng lại đối tượng cũ.
- `PixelBar`, `SkillSlot`, `GothicUIKit.Style`: thanh, ô kỹ năng, nút.
- `GroundScatter`: rải chi tiết nền theo tọa độ mảnh đất, một mesh mỗi mảnh.
