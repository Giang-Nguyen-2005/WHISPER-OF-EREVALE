> Báo cáo bản tile cũ. Phiên bản đang dùng: [Unified Survival Biomes v2](UNIFIED_BIOMES_V2_INTEGRATION.md).

# Tile collection: lựa chọn và tích hợp

Đã rà `Assets/Art/Tile-New-Collection` và chọn ba bộ phù hợp với campaign fantasy hiện có. Map tiếp tục là sân survival rộng, không có collider môi trường mới, không xây vách/hành lang hay thêm cơ chế làm chậm trên băng.

| Màn | Bộ dùng | Thiết kế |
|---|---|---|
| Mire Fen | Giữ GroundCleanA/Forgotten hiện tại | Giữ điểm xuất phát của phong cách rừng cũ |
| Venom Hollow | Top-Down-Forest — Ansimuz | Cỏ xanh trầm, vài cụm cỏ thấp |
| Frozen Bastion | Pixel Winter Tileset Lite — Willosuna | Tuyết xanh xám, mảng băng nhỏ có chuyển tiếp, cụm tuyết thưa |
| Eclipse Sanctum | single-dungeon-crawler — Ansimuz | Sàn đá tím tối, dấu vết chéo/vòng bằng chính tile sàn; không dựng tường |

Desert, Town và Sci-Fi để dành cho biome/chủ đề khác. `cavernTILESET01.png` chưa dùng trong đợt này. Chỉ sao chép sáu PNG cần thiết, manifest winter và hai file license; không chỉnh PNG nguồn hoặc import bản x2/x4 để làm tile native.

## Map và cách ghép

Ba biome mới dùng tile native 16 px, PPU 32, cell 0,5 world unit. Mỗi chunk 64×64 cell, tương đương **32×32 world unit như trước**. Mỗi biome có ba biến thể: nền thoáng, dấu vết phân tán, khoảng trống giữa với trang trí/mảng nền lệch bên. Tuyết có 47 autotile mask cho mép băng. Băng chỉ là nền đi qua được.

Hai lớp Tilemap là Ground và Low details. Trang trí được đặt thưa, không sát mép chunk; trung tâm chunk gốc chừa chỗ cho player. Chọn tile bằng hash tọa độ và seed nên quay lại cùng tọa độ nhận cùng bố cục. Mép nền vẫn kín, không sinh hàng cây/vách ngăn đường.

MapController tái sử dụng chín chunk quanh player. Chunk rời vùng được trả về pool trước khi lấp ô mới. Các mảng tile được giữ và dùng lại, không repaint mỗi frame. Chưa đo Profiler hoặc đưa ra số liệu FPS.

## Luồng code

- `CampaignCatalog.Stage.biome`: tham chiếu biome của màn; Mire để trống và dùng prefab cũ.
- `SurvivalBiome`: palette tile, patch mask, màu nền, seed, kích thước và prefab chung. Có thể chỉnh màu/seed trong Inspector.
- `SurvivalTerrainChunk.Paint`: dựng hai lớp từ tọa độ, chọn biến thể và nối mép băng; không thêm Collider2D.
- `MapController.Start`: nhận biome từ StageRun, chọn prefab/kích thước; khi đổi chunk gọi Paint.
- `StageRun.ApplyChunk`: biome mới dùng màu đã thiết kế riêng; các map cũ tiếp tục dùng groundTint như trước.
- `SurvivalBiomeImporter`: cắt atlas, tạo Tile assets không collider, ba biome và prefab. CampaignImporter giữ tham chiếu biome khi dựng lại campaign.

## Nhập lại

1. `python Tools/copy_survival_tiles.py` sao chép đúng các nguồn được chọn, giữ nguyên file tải về.
2. Trong Unity: `Tools > Erevale > Import Survival Biomes`.

Tài nguyên đã xử lý ở `Assets/_Game/Art/SurvivalBiomes`; các biome/Tile assets ở `Assets/_Game/Data/SurvivalBiomes`; prefab là `Assets/_Game/Prefabs/SurvivalTerrainChunk.prefab`. Hash nguồn ghi tại `Logs/SurvivalBiomes-source-assets.json`; bản sao code/catalog trước khi sửa ở `Logs/SurvivalBiomes-before`.

Chỉ kiểm tra import, tham chiếu, cấu hình và biên dịch/build; không chạy gameplay hoặc Play Mode. Khi tự test: chọn Venom/Frozen/Eclipse, đi ngang/dọc/chéo qua nhiều chunk rồi quay lại; xem mép nối và độ rõ enemy/VFX trên tuyết. Trại artist-v2 và layout Mire không được dựng lại trong đợt này.
