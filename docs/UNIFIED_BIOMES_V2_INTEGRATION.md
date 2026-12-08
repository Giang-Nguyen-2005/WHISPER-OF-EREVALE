# Unified Survival Biomes v2 — chỉ Phần I

Đã bỏ Phần II theo yêu cầu mới nhất. Không nhập bộ 23 VFX Pack A+B, không đổi hiệu ứng súng/giáo, kỹ năng, hộ thân hoặc các hook combat cũ.

## Nội dung đã tích hợp

| Biome | Nơi dùng | Thời tiết |
|---|---|---|
| VenomForest | Stage 1 — Venom Hollow | Đom đóm |
| FrozenBastion | Stage 2 — Frozen Bastion | Tuyết nhẹ |
| EclipseRuins | Stage 3 — Eclipse Sanctum | Tàn lửa |
| AshenDesert | Asset bonus, chưa thêm màn thứ năm | Bụi nhẹ |

Stage 0/Mire giữ nền cũ. CampHub, menu/shop và các bộ boss được giữ nguyên.

- Nền ba tầng dùng fBm và mask 8 hướng theo tọa độ thế giới, có vùng trống quanh điểm xuất phát và một tile đệm giữa tầng 2 với tầng 0. Mỗi chunk vẫn 64×64 tile, 32×32 world unit; MapController tái sử dụng chín chunk.
- Props lấy đúng pivot, palette, landmark và mật độ từ manifest. Mỗi prop có một chunk sở hữu; chunk giữ lại các instance để dùng khi quay lại. Bóng chân và ánh sáng cộng là renderer con.
- Player/enemy và props dùng cùng lớp Y-sort trong biome mới. Props cao mờ về alpha 0,45 khi player đi phía sau. Collider props mặc định tắt; bật `enablePropColliders` chỉ tạo collider chân với bán kính dương trong manifest.
- Sa mạc có nước tầng 2 bốn frame/4 FPS. Gợn nước tám frame/10 FPS chỉ phát khi vào nước, di chuyển khoảng 0,48 unit hoặc đứng yên khoảng 1,1 giây. Ba biome còn lại không có hiệu ứng bước chân.

## Luồng code để ôn lại

1. `SurvivalBiomeImporter.Configure`: sao chép nguồn, cắt atlas/pivot, tạo 432 Tile assets, bốn biome và prefab chunk, gắn Stage 1–3.
2. `SurvivalBiome`: tính tầng nền và tra nước từ vị trí thế giới. Tọa độ Y của preview được phản chiếu sang Unity; N luôn là +Y.
3. `SurvivalTerrainChunk.Paint`: dựng nền từ vùng đệm ngoài chunk, sinh landmark theo macro cell và chỉ nhận props thuộc chunk hiện tại.
4. `BiomeProp` / `BiomeDepthActor`: Y-sort, bóng chân, nhịp sáng và che khuất. EnemyBase chỉ thêm nhóm sắp xếp khi spawn trong biome mới.
5. `BiomeWeather` / `BiomeWaterRipple`: thời tiết quanh camera và gợn nước riêng của sa mạc.

48 entry VFX trước đây được giữ nguyên; thư viện chỉ thêm `OasisWaterRipple` thuộc Phần I. Sáu scene có ObjectPooler được thêm đúng một pool `Biome_OasisRipple` (4 ban đầu, tối đa 16). Các hiệu ứng combat không được thay thế.

## Nhập lại và kiểm tra

Nguồn: `C:/Users/Giang/stylized-vfx-lab/public/erevale-biomes-v2`.
Trong Unity: **Tools > Erevale > Import Survival Biomes**. Không cần chạy script copy tile cũ. Manifest gốc được giữ nguyên; `biomes_unity.json` chuyển dictionary props thành mảng cho JsonUtility. Bỏ qua `_raw`.

Đã chạy importer và kiểm tra tham chiếu trong bản sao project, sau đó đưa tài nguyên/metas đã tạo vào project chính. **49/49 PlayMode test đạt**, gồm tám test biome: clearing/buffer, mask biên âm/dương, pool props, canopy, collider tùy chọn, nước/thời tiết, ripple và đi qua nhiều chunk trên Stage Venom thật. Các fixture cũ được cập nhật theo menu và skill suite hiện tại; không đổi gameplay để chiều test.

Đối chiếu hash: **1.040 file asset cũ không đổi**, **78 file nguồn biome giữ nguyên**. Các script combat được khôi phục về bản trước Pack A+B; EnemyBase chỉ có phần thêm Y-sort cho biome. Chưa build EXE và chưa đo FPS bằng Profiler. Cần tự duyệt hình trong Unity ở zoom chơi thật.

Kết quả máy: `Logs/UnifiedV2-partI-report.json`, `Logs/UnifiedV2-partI-tests-final.xml`, `Logs/UnifiedV2-partI-validation.log`. Bản trước thay đổi: `Logs/UnifiedV2-before`; phần Pack A+B đã hủy được cất trong `Logs/UnifiedV2-cancelledPartII`.

## Sửa đường mép nhấp nháy — 05/12/2026

Map băng được bổ sung hai lớp bảo vệ khi render:

- `BiomeTerrainAtlas`: gom 12 sheet tile/648 sprite vào một atlas, padding 4 px, không xoay/tight packing, Point, không mipmap và không nén. PNG nguồn giữ nguyên. Importer biome tự dựng atlas; có thể chạy riêng **Tools > Erevale > Repack Biome Terrain Atlas**.
- `BiomePixelCamera`: chỉ căn ma trận view khi render theo pixel màn hình, rồi trả lại camera bình thường. Giữ transform phục vụ ngắm chuột, camera follow, shake và mức zoom 6,8. MapController chỉ gắn component ở biome v2; trại/Mire không bị thay đổi.

Đã chạy **9/9 test biome**, gồm kiểm tra render URP 1280×720: các dịch chuyển trong cùng một pixel cho ảnh tile giống nhau, không lộ nền magenta dưới tuyết và không thay transform camera. Test này kiểm tra render, bổ sung cho các test mask/chunk trước đó. Chưa build EXE; cần duyệt lại map băng ở độ phân giải/Game View đang dùng thực tế. Bằng chứng: `Logs/TileSeams-tests.xml`, `Logs/TileSeams/report.json`.
