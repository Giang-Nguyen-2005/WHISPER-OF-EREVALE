# Asset references

Danh mục nguồn trong workspace để hoàn thiện credits phát hành. Giữ thông tin tác giả/license theo gói gốc; danh sách này không tự gán tác giả khi project chưa có thông tin đó.

| Thành phần | Nguồn trong project |
|---|---|
| Khung vàng, button, coin, heart, họa tiết, mana icon | `Assets/_Game/Art/UI` |
| Skin 9-slice dùng ở sảnh/shop | Bản sao PNG panel/button trong `Assets/_Game/Art/UI/FrontEnd`; metadata import mới, ảnh gốc giữ nguyên |
| Gem icon | Sprite từ `Assets/_Game/Prefabs/ExpGem.prefab` |
| Companion và hiệu ứng mua | SnowSpiritIdle trong `Art/PixelFX/ElementalSkills`; GuardBreak trong `Art/PixelFX/VongAm` |
| VFX tạo bằng code | Pipeline PixelFX / stylized-vfx-lab; nguồn xuất được giữ cùng JSON |
| Font pixel | `Assets/Thaleah_PixelFont` và TMP font đang dùng trong gameplay |
| Character | Gói nhân vật đã import và `Assets/_Game/Art/Characters` |
| Nền sảnh | Camera/map GroundCleanA đang có, không thêm ảnh nền bên ngoài |
| Audio | Clip được gán trong AudioManager; các thư mục audio đã import của project |
| Engine/UI text | Unity 6, Unity UI, TextMesh Pro |

Credits hiển thị trong game nằm ở `Assets/_Game/Data/UI/FrontEndTheme.asset`. Có thể bổ sung tên tác giả và URL chính xác tại đây khi đối chiếu gói nguồn.

Giao diện tiếng Việt dùng Liberation Sans từ TextMesh Pro: nguồn `Assets/TextMesh Pro/Fonts/LiberationSans.ttf`, giấy phép `LiberationSans - OFL.txt`. Atlas song ngữ do `LocalizationImporter` tạo; bản đóng gói kèm giấy phép trong thư mục `Licenses`.

Môi trường trại artist-v2 và 15 animation do pipeline Antigravity/stylized-vfx-lab xuất, nguồn `public/erevale-camp-v1/artist-v2`. Bản Unity tại `Assets/_Game/Art/Camp/ArtistV2` giữ `source/provenance.json` và `source/style-reference.json` từ output, không chỉnh sửa PNG. Đây là bộ môi trường trại riêng; thông tin crop atlas trại cũ ở bảng trên mô tả phiên bản trước.

Tile survival mới: **Top-Down-Forest** và **single-dungeon-crawler** của **Luis Zuno (@ansimuz)**, cùng **Pixel Winter Tileset Lite** của **Willosuna**. Nguồn tải nằm trong `Assets/Art/Tile-New-Collection`; sáu PNG được chọn được sao chép nguyên byte vào `Assets/_Game/Art/SurvivalBiomes`. File điều khoản đi kèm được giữ trong `Art/SurvivalBiomes/Licenses` và `Licenses` của bản Windows. Credit trong game cũng ghi tên hai tác giả. Chỉ dùng tile/props native x1 của Winter.


Unified Survival Biomes v2 được xuất từ `stylized-vfx-lab/public/erevale-biomes-v2`, giữ nguyên 78 file nguồn PNG/JSON tại `Assets/_Game/Art/SurvivalBiomesV2`, bỏ `_raw`. Manifest gốc được lưu kèm; `biomes_unity.json` chỉ chuyển dictionary props thành mảng để JsonUtility đọc. Đây là bản tích hợp môi trường Phần I; không dùng bộ 23 VFX Pack A+B. Các điều khoản/tác giả gói tile gốc nêu trên vẫn được giữ.

Bộ UI thẻ nâng cấp v2: 14 PNG cùng manifest xuất từ `stylized-vfx-lab/public/erevale-ui-v2/upgrade-cards`, sao chép nguyên byte vào `Assets/_Game/Art/UI/UpgradeCardsV2`. Khung bốn độ hiếm, huy hiệu và hoa văn cạnh được giữ thành lớp riêng; chữ dùng font song ngữ Liberation Sans có sẵn trong project.

Font **Erevale Pixel**, icon thẻ, khung UI, chữ số sát thương, tia lửa và chi tiết nền được vẽ bằng script trong `Tools/PixelFX` (xem `PIXEL_ART_V3.md`), không dùng hình hay font tải về. Font này thay Liberation Sans ở giao diện tiếng Việt.
