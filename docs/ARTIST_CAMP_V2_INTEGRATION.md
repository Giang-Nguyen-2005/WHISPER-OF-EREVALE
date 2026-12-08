# Khu trại artist-v2 trong Unity

Đã thay môi trường CampHub bằng bộ `stylized-vfx-lab/public/erevale-camp-v1/artist-v2`: bốn lớp nền, 45 instance theo layout, lều/quầy/cổng tách lớp, bóng tiếp xúc, ánh sáng mặt đất và đom đóm. Menu chính, shop sáu nhánh, chọn bốn màn và Việt/English tiếp tục dùng luồng hiện có.

## Khác biệt khi chơi

- Nhấn Play vẫn hiện menu chính. Vào trại xuất hiện tại điểm spawn của layout mới; nhìn bao quát cả trại.
- Đến trước thương nhân: NPC vẫy chào; E mở shop. Rời vùng tương tác trở về idle.
- Đến cổng: E chạy animation kích hoạt một giây rồi mở chọn màn. Trong lúc kích hoạt, nhân vật đứng yên; ESC hủy.
- Thân cây và các props được sắp lớp cùng nhân vật theo chân. Tán cây, mái lều/quầy và vòm cổng có thể mờ còn 52% khi nhân vật đứng phía sau.
- Tán hai loại cây, dương xỉ, mái quầy và đom đóm chạy lệch pha. Đèn và lửa có lớp ánh sáng riêng.
- Biên đi lại là polygon kín từ layout. Footprint hình hộp/ellipse tạo collider riêng; các tán/mái, bóng và ánh sáng không có collider.

## Animation

| Clip | Frame | FPS | Cách chạy |
|---|---:|---:|---|
| campfire | 10 | 10 | Loop |
| lantern | 8 | 6 | Loop |
| portal_energy | 16 | 6 | Loop |
| campfire_light | 10 | 10 | Loop |
| lantern_light | 8 | 6 | Loop |
| portal_light | 16 | 6 | Loop |
| merchant_npc_idle | 8 | 6 | Ngoài vùng shop |
| merchant_npc_greet | 8 | 8 | Trong vùng shop |
| portal_runes | 12 | 6 | Loop |
| portal_activate | 12 | 12 | Một lần khi nhấn E |
| oak_canopy_sway | 8 | 5 | Loop, lệch pha |
| oak_02_canopy_sway | 8 | 5 | Loop, lệch pha |
| fern_bush_sway | 6 | 5 | Loop, lệch pha |
| merchant_awning_sway | 8 | 5 | Loop |
| camp_fireflies | 16 | 6 | Ba cụm lệch pha |

15 clip / 154 frame được dùng qua 38 component animation, gồm clip vẫy chào và kích hoạt được chuyển bằng code. Sprite sheet cắt theo row-major từ góc trên trái, chỉ lấy số frame thật; giữ pivot metadata, PPU 32, Point, không mipmap/nén. Lớp rune/kích hoạt/đom đóm và light pool dùng material additive sẵn có.

## Phần ôn code

- `CampHub`: vùng tương tác hình chữ nhật, trạng thái chờ cổng và khóa di chuyển khi menu/cổng mở.
- `CampArtistWorld`: chuyển idle/greet và gọi one-shot cổng.
- `CampSpriteAnimation`: playback theo FPS, loop/one-shot, callback kết thúc và hủy callback.
- `CampActorSort` cùng SortingGroup: sắp lớp theo chân, giữ các lớp của một vật thể cùng nhau.
- `CampArtOcclusion`: kiểm tra nhân vật đứng sau tán/mái và thay alpha, không đổi collider.
- `CampCameraFrame`: giữ toàn bộ bản đồ 896×576 trong khung hình khi đổi độ phân giải.
- `CampArtistImporter`: import/slice PNG, tạo thư viện animation, 100 tile assets và dựng lại riêng scene CampHub. CampaignImporter tự áp lại bộ artist-v2 khi dựng lại campaign.

Hero tiếp tục dùng controller/animation cũ, scale 1,25 trong trại để cao khoảng 29 pixel và căn chân về collider tròn bán kính 6 pixel. Animation chiến đấu và source PNG không bị chỉnh sửa. Lều nghỉ hiện là trang trí theo layout; chưa thêm cơ chế nghỉ mới.

## Cập nhật từ Antigravity

1. Chạy `python Tools/import_artist_camp.py` tại root project, hoặc truyền `--source` thư mục artist-v2 mới.
2. Trong Unity chọn `Tools > Erevale > Import Artist V2 Camp`.

Script sao chép 56 file nguồn, giữ PNG nguyên byte và chỉ tạo thêm `layout-unity.json` để JsonUtility đọc các mảng lồng nhau. Hash nguồn lưu tại `Logs/ArtistCamp-source-assets.json`. Bản trại trước đợt tích hợp được giữ ở `Logs/ArtistCamp-before/CampHub.unity`.

Đã kiểm tra import, tham chiếu, cấu hình và biên dịch/build. Không vào Play Mode hoặc chạy thử gameplay. Khi tự test: đi tới merchant/cổng từ spawn, va chạm thân cây/đồ đạc, đi sau tán, ESC hủy cổng, quay lại trại sau màn và đổi cửa sổ/toàn màn hình.
