# Ground Clean A trong Whisper of Erevale

## 1. Khảo sát project

| Hạng mục | Cấu hình hiện tại |
| --- | --- |
| Editor và pipeline | Unity `6000.3.10f1`, URP `17.3.0` với 2D Renderer và Render Scale `1`. Có 2D Sprite, 2D Tilemap Editor và Tilemap Extras. |
| Scene gameplay | `Assets/_Game/Scenes/SampleScene.unity` là scene duy nhất được bật trong Build Settings. `MapManager` dùng `MapController` và prefab `Assets/_Game/Prefabs/MapChunk.prefab`. |
| Grid và Tilemap | `MapChunk > Grid > Ground_Map`, `Obstacle_Map`, `Detail_Ground_Map`. Grid hình chữ nhật, Cell Size `(1,1,0)`, Cell Gap `(0,0,0)`, scale `(1,1,1)`, Tile Anchor `(0.5,0.5,0)`. Grid lệch `(-1.69263,-4.47558,0)` so với root của prefab, còn các Tilemap ở gốc cục bộ của Grid. |
| Layout nền | `Ground_Map` có đủ `32×32` ô đã paint, từ `-16` đến `15` trên cả hai trục. `Detail_Ground_Map` có 212 ô được paint trong cùng vùng. `Obstacle_Map` trống. Bounds tuần tự hóa của Tilemap rộng hơn vùng đã paint. |
| Tile size và PPU | Nền hiện tại lấy sprite `16×16` ở PPU `16` từ `Assets/_Game/Art/Tiles/Background_Green_TileSet.png`. Sprite Idle của Player dùng PPU `32`. Clean A dùng sprite `32×32` ở PPU `32` để mỗi ô vẫn phủ đúng `1×1` world unit. |
| Renderer | Các Tilemap dùng chế độ Chunk và URP `Sprite-Lit-Default`. Sorting Layer `Default`, Order `-10` cho ground, `-5` cho detail và `0` cho obstacle. Renderer nhân vật ở Sorting Layer `Player`, Order `0`. Scene có `Global Light 2D` và Tilemap nền gốc có tint vàng nhạt. |
| Camera | `Main Camera` orthographic size `6.8`, Z `-10`, culling mask gồm mọi layer. Có `CinemachineBrain` và `ManualCameraControl` bám Player, dịch theo chuột và xử lý rung. Gói Pixel Perfect có trong project, camera gameplay hiện không gắn component Pixel Perfect. |
| Collision | Player dùng `Rigidbody2D` với Gravity Scale `0` và `CapsuleCollider2D`. Tile và RuleTile cũ khai báo Sprite collider, nhưng prefab `MapChunk` không gắn `TilemapCollider2D` hay `CompositeCollider2D`. Chuyển động của Player dùng vận tốc của Rigidbody2D. |
| Spawn | `EnemySpawner` đang hoạt động và lấy enemy từ pool mỗi `2` giây, ở vị trí ngẫu nhiên cách Player `10–12` world units. Script tính vị trí từ tọa độ Player, không truy vấn Tilemap. `WaveManager` đang tắt trong scene. |

Các ô của một chunk được paint sẵn trong prefab. Lúc chạy, `Assets/_Game/Scripts/Manager/MapController.cs` spawn và tái sử dụng các bản sao prefab theo vùng `3×3` quanh Player, với bước `32` world units trên cả hai trục. `Assets/_Game/RuleTiles/Gr_Rulev3.asset` chọn sprite theo hàng xóm trên từng Tilemap. Vị trí spawn enemy nằm trong `Assets/_Game/Scripts/Enemy/EnemySpawner.cs` và camera theo nhân vật nằm trong `Assets/_Game/Scripts/Core/ManualCameraControl.cs`.

## 2. Scene thử và cách tái tạo

1. Trong Unity, chờ import và biên dịch rồi mở `Assets/Art/Environment/GroundCleanA/GroundCleanA_Test.unity`.
2. Để dựng lại scene mẫu, chọn **Tools > Ground Clean A > Rebuild Test Scene**. Lệnh dùng `tile-mapping.json` và `sample-map.json` để tái tạo nội dung scene thử. Các thay đổi paint trực tiếp trong scene thử cần lưu ở bản sao nếu muốn giữ qua lần dựng lại.
3. Chạy **Tools > Ground Clean A > Validate Test Scene** và kiểm tra kết quả trong Console. Lệnh kiểm tra thiết lập import, khớp ID và tọa độ sprite, Tile assets, 1.200 ô, collider và cấu hình camera thử.
4. Mở `clean-a-atlas.png` trong Inspector. Texture phải là Sprite Multiple `288×256`, PPU `32`, `Full Rect`, Point, Compression None và tắt mipmaps. Kiểm đủ 72 sprite `32×32` và 72 Tile trong thư mục `Tiles`. Mỗi Tile dùng sprite theo ID và `unityRect` của mapping, với Collider Type `None`.
5. Đặt Game view ở `1280×960` (`4:3`). Camera thử có Orthographic Size `15` để hiện đủ `40×30` ô. Scene thử dùng `Sprite-Unlit-Default` để đối chiếu màu trực tiếp với `sample-preview.png` trong bộ nguồn. Ground dùng Sorting Layer `Default`, Order `-10`.

Mỗi ID ở chỉ số `i` trong `sample-map.json` nằm tại ô Unity `(i % 40, 29 - floor(i / 40), 0)`. `unityRect` dùng gốc dưới trái của atlas, còn `atlasRect` dùng gốc trên trái của PNG. Chẳng hạn, ô atlas trên trái có `atlasRect=(0,0,32,32)` và `unityRect=(0,224,32,32)`.

## 3. Đánh giá tích hợp

### A. Thay toàn layout bằng mẫu 40×30

Mẫu dùng cho scene thử độc lập. Với ô `1×1`, đặt bản sao mẫu theo bước chunk hiện tại `32` sẽ chồng `8` cột theo X và hở `2` hàng theo Y. Một bản mẫu hữu hạn cũng cần quy tắc riêng khi Player và camera tiến sát biên, vì vùng spawn enemy có thể vượt khỏi phần nền.

Sau khi xác minh scene thử, nếu muốn dùng bố cục mẫu trong gameplay, có thể thiết kế riêng một bản đồ hữu hạn với giới hạn di chuyển, camera và spawn phù hợp, hoặc dùng bố cục đó làm tham chiếu để vẽ lại các chunk `32×32` có biên ghép được. Cả hai lựa chọn cần được thử trong scene gameplay sao chép trước khi đưa vào scene chính.

### B. Giữ layout và thay artwork

`Ground_Map` dùng atlas `Background_Green_TileSet.png`. 902 ô tham chiếu `Gr_Rulev3`, 122 ô tham chiếu bốn Tile cố định mang hậu tố `_23` (108 ô), `_188` (6 ô), `_187` (6 ô) và `_166` (2 ô). Tổng cộng 13 sprite được lưu cho ground. Bản dựng từ prefab thể hiện vùng cỏ xanh bao quanh lối lát màu nâu nhạt. `Gr_Rulev3` dùng tám luật cố định `This` và `NotThis` cho cạnh và góc, với sprite mặc định ở vùng cỏ kín. Đối chiếu theo sheet và tọa độ gốc cho `0/1.024` ô ground khớp Clean A. Trong 212 ô của `Detail_Ground_Map`, 20 ô dùng sheet Forgotten Memories gốc, và tọa độ của cả 20 đều nằm ngoài các crop Clean A đã chọn. Phép thử gán mặt nạ Grass/Dirt trực tiếp từ hình dạng của 13 sprite cũ vẫn cho 98 trên 1.984 cặp ô kề bên trong chunk lệch vật liệu ở đầu cạnh. Cần phân loại vật liệu tại các đỉnh dùng chung để giữ mối nối.

Sau khi scene thử được xác minh, có thể chuyển đổi trên bản sao prefab và scene gameplay như sau.

1. Giữ layout `32×32`, tọa độ ô, offset Grid, stride `32`, lớp detail và lớp obstacle. Dùng `Ground_Map` hiện có làm tham chiếu hình dạng của lối đi và vùng cỏ.
2. Lập bảng đối chiếu theo **vai trò** của sprite cũ. Dùng Grass cho vùng cỏ, duyệt Dirt như lựa chọn thay cho lối lát cũ nếu muốn giữ hình dạng lối đi, rồi phân loại bốn góc của các ô biên theo vật liệu của bố cục đã duyệt. Dùng Shade khi bố cục chuyển đổi có vùng cỏ tối được duyệt.
3. Chọn chính xác họ chuyển tiếp và `mask` trong `tile-mapping.json`, với bit `NW=1`, `NE=2`, `SE=4`, `SW=8`. Tính cả các ô kề từ chunk kế tiếp. Giữ vị trí biên so với lớp detail khi thay artwork. Xử lý riêng mask `5` và `10`, chỗ Dirt chạm Shade trực tiếp hoặc điểm giao ba vật liệu. Có thể chỉnh một dải Grass đệm hoặc giữ artwork cũ tại vùng cần duyệt.
4. Kiểm các đường nối khi 9 chunk đang hoạt động và khi Player vượt ranh chunk. Quan sát chi tiết phía trên ground, đối chiếu ánh sáng bằng `Sprite-Lit-Default` và xác nhận spawn, camera, điều khiển và va chạm trên bản sao gameplay.

## 4. Kiểm chứng trong Unity

Unity `6000.3.10f1` đã import atlas, mở scene, chạy lại trình dựng và xác minh cả 72 sprite, 72 Tile assets và 1.200 ô. Ảnh `Logs/GroundCleanA-Overview.png` render bằng URP qua Direct3D 11 ở `1280×960` khớp toàn bộ 1.228.800 pixel RGBA với `sample-preview.png`. Phép thử này xác nhận bố cục, hướng Y và độ phủ ở độ phân giải gốc.

Phép kiểm Play Mode của `SampleScene` đã chạy thành công sau khi chọn thẻ nâng cấp đầu trận. Nó xác nhận `PlayerMovement` cập nhật tốc độ, Rigidbody2D và collider của Player hoạt động, enemy được spawn, và đủ 9 chunk hoạt động. Khi phép thử dịch Player qua ranh chunk, camera bám theo và vùng chunk được cập nhật. Kết quả nằm trong `Logs/GroundCleanA-PlayTests.xml`. Phép kiểm này dùng scene gameplay gốc. Phần thao tác bàn phím, dash, va chạm thực tế và cảm nhận ở mức zoom gameplay vẫn cần chơi thử trực tiếp.

Các bước cần kiểm trực tiếp khi đánh giá hình ảnh theo gameplay:

- Xem Console sau khi import, chạy trình xác minh và kiểm sprite của cả 72 Tile, kể cả bốn Tile hoa ngoài mẫu.
- So đủ `1.200` ô với `sample-preview.png`, tập trung vùng sáng phía bắc, đường đất ngang và vùng Shade phía nam. Kiểm tra nét ở kích thước gốc, khe giữa ô và đường ghép khi lia camera. Chênh màu sẵn trong atlas cần đối chiếu với PNG nguồn.
- Trong bản sao scene thử, đặt Camera Size `6.8` để so tỷ lệ với gameplay. Kiểm tra nhân vật hiển thị phía trên nền khi thử bản sao gameplay có cùng Sorting Layer, camera và ánh sáng của game.
- Mở lại `SampleScene.unity`, chọn thẻ nâng cấp đầu trận rồi dùng bàn phím và chuột để đối chiếu di chuyển, dash và va chạm. Kiểm lại các điểm đó trong bản sao gameplay khi thử chuyển đổi prefab.

## 5. Phạm vi và trạng thái

`Assets/Art/Environment/GroundCleanA/` chứa atlas và hai JSON nguồn, Sprite Importer metadata, 72 Tile assets, scene thử và Editor tool. `sample-preview.png` được giữ tại `C:/Users/Giang/stylized-vfx-lab/local/forgotten-memories-unity-a/sample-preview.png` để đối chiếu. Bộ artwork bên thứ ba dùng trong project game, với phạm vi phân phối theo tài liệu nguồn. Việc đưa bất kỳ thay đổi nào vào scene gameplay cần chờ kết quả xác minh scene thử trong Unity.

Kiểm tra offline đã đối chiếu đầy đủ 72 ID với 72 rect `32×32`, tham chiếu sprite của từng Tile và 1.200 tọa độ trong scene. Ảnh dựng từ dữ liệu scene trùng toàn bộ pixel RGBA với preview `1280×960`. Tất cả tile nguồn có alpha 255 và phủ đúng một ô `1×1` theo cấu hình. Editor tool đã biên dịch bằng Roslyn và các assembly của Unity `6000.3.10f1` với warnings-as-errors. SHA-256 của scene gameplay, prefab map, `MapController`, Build Settings, Tag Manager và package manifest khớp bản trước tác vụ.

## 6. Bản thử gameplay theo phương án B

Mở `Assets/_Game/Scenes/SampleScene_GroundCleanA.unity`, nhấn Play và chọn một thẻ nâng cấp đầu trận để bắt đầu chơi. Scene dùng Player, camera, enemy spawner, combat và các hệ thống hiện có. Cấu hình `MapManager → MapController → Chunk Prefab` trong scene thử trỏ tới `Assets/_Game/Prefabs/MapChunk_GroundCleanA.prefab`. Scene thử có thể mở và chạy trực tiếp trong Editor. Build Settings vẫn trỏ đến scene gameplay gốc.

Prefab gốc là nguồn của layout. `MapController` đặt bản sao của cùng một prefab tại `(32 × cx, 32 × cy, 0)`, theo dõi vùng `3×3` quanh Player và tái sử dụng chunk đã rời vùng đó. Script này làm việc với transform và GameObject. Các ô và quy tắc sprite cũ nằm trong prefab và `Gr_Rulev3.asset`. RuleTile cũ tự đánh giá hàng xóm bên trong từng Tilemap, vì vậy nó có thể chọn sprite viền ở mép prefab dù chunk kế bên cũng là cỏ.

Bản thử lưu sẵn `1.024` Tile Clean A trong `Ground_Map` ở tọa độ `[-16, 15]` trên cả hai trục. Grid, Tile Anchor, `Obstacle_Map` và các thứ tự `-10/-5/0` được giữ theo prefab gốc. Ground dùng URP `Sprite-Lit-Default` với Global Light 2D của scene và tint trắng để giữ sắc độ artwork Clean A. Các Tile Ground có Collider Type `None`. Không có `TilemapCollider2D` hoặc `CompositeCollider2D` ở chunk. Camera orthographic `6.8`, Cinemachine và Sorting Layer `Player` giữ cấu hình từ scene gốc.

Lượt render đầu phát hiện `Detail_Ground_Map` có 124 ô cỏ nền xanh phủ kín chu vi. Khi hai chunk kề nhau, hai hàng hoặc cột phủ nền này tạo vạch màu rộng hai ô trên Clean A. Theo phê duyệt, prefab thử bỏ đúng 124 ô dùng sprite cỏ nền cũ đó. Cả 88 ô detail bên trong và renderer của lớp detail được giữ, gồm tọa độ, sprite và thứ tự render. Prefab gốc giữ đủ 212 ô detail.

Offset Grid cục bộ `(-1.69263, -4.47558, 0)` dịch đồng đều cả các chunk. Mép dưới trái của nền chunk `(0,0)` ở `(-17.69263, -20.47558)`, và góc giao với ba chunk phía Đông và Bắc ở `(14.30737, 11.52442)`. Tọa độ Y tăng về phía Bắc. Phép tính đổi vùng nạp trong `MapController` vẫn dùng `RoundToInt` theo vị trí Player, nên mốc đổi vùng nạp và mép artwork cách nhau đúng offset Grid hiện có.

`Assets/Art/Environment/GroundCleanA/GroundCleanA_ChunkLayout.json` ghi lại ID các ô theo từng hàng từ Bắc xuống Nam. Khi biên mẫu được lặp theo bước 32, đỉnh chung ở các cạnh được xét theo chu kỳ để tính cùng một vật liệu cho cả hai phía. Prefab chứa kết quả dựng sẵn, nên việc tái sử dụng chunk vẫn theo đúng đường chạy cũ của `MapController`.

### Đối chiếu vật liệu và giới hạn atlas

| Nền trong bản thử | Số ô mỗi chunk | Căn cứ |
| --- | ---: | --- |
| Meadow | 677 | Cỏ trong layout cũ, gồm vùng ở biên từng hiển thị viền do RuleTile thiếu hàng xóm. |
| Dirt | 122 | Giữ đúng tọa độ của 122 ô lối lát màu be cũ (`_23`, `_166`, `_187`, `_188`). |
| Meadow ↔ Dirt | 150 | Dựng lại từ hình cạnh và góc của sprite cũ qua đỉnh vật liệu dùng chung. |
| Shade | 39 | Vùng cỏ tối thử màu được chọn trong footprint Meadow cũ, có phần băng qua ranh X. Layout cũ không có vùng Shade riêng. |
| Meadow ↔ Shade | 36 | Ghép theo cùng quy tắc bốn góc. Vùng này cách Dirt bằng Meadow. |

13 sprite nền cũ, bao phủ `1.024` ô, đều không có sprite Clean A trùng sheet và tọa độ crop. JSON ghi lại số ô và mặt nạ suy ra từ hình của từng sprite cũ. Bản thử dùng 54 ID Clean A và không có ô fallback. Atlas A thiếu các mặt nạ chéo `5`, `10`, chuyển tiếp trực tiếp Dirt–Shade và giao điểm ba vật liệu. Layout thử không cần các trường hợp đó.

Các đầu cạnh có cùng vật liệu ở đủ `2.048` cặp kề nhau, gồm `64` cặp qua hai ranh chunk. `62/64` ranh trùng từng pixel ở mép atlas. Hai cặp còn sai khác màu nhỏ vốn có trong artwork, tại `(15,9) → (-16,9)` và `(15,2) → (-16,2)` theo tọa độ ô cục bộ. Hình dạng nền vẫn lặp theo chu kỳ 32 ô của prefab gốc.

### Kiểm chứng Play Mode và ảnh

Unity Test Framework báo `1/1 Passed` sau khi import prefab đã bỏ viền. Phép kiểm mở scene thử, chọn thẻ nâng cấp đầu trận và xác minh Player, Rigidbody2D, CapsuleCollider2D, camera và enemy spawner thật. Player đi qua ranh bằng `PlayerMovement` qua trạng thái input do phép kiểm đặt, thực hiện dash và bắn một viên đạn từ pool bằng súng hiện có. Các checkpoint xác minh `(0,0)`, `(1,0)`, `(0,1)`, `(-1,0)`, chunk nạp mới, chunk thu hồi và tái sử dụng. Mỗi vùng hoạt động có `9.216` ô Ground liên tục, đúng ID và sprite, không chồng ô hoặc thêm collider. Mọi chunk có đúng 88 ô detail và chu vi không còn lớp cỏ cũ. Không có exception integration trong lượt kiểm.

Ảnh PNG `1280×720` trong `Logs/GroundCleanA-Gameplay/` lấy từ camera gameplay trong Play Mode. Phép kiểm đặt Player thật ở các vị trí dưới đây để chụp. Camera render riêng nên canvas HUD dạng Screen Space Overlay không xuất hiện trong ảnh. Có enemy được spawn trong khung ở bốn trên năm ảnh.

| Ảnh | Vị trí trong chunk `(0,0)` |
| --- | --- |
| `01-player-meadow.png` | Ô `(-9,8)` |
| `02-player-shade.png` | Ô `(-15,6)` |
| `03-player-dirt.png` | Ô `(1,0)` |
| `04-player-transition.png` | Ô `(-5,2)`, chuyển tiếp Meadow–Dirt |
| `05-player-four-chunk-boundary.png` | World `(14.30737,11.52442)`, giao bốn chunk |

Kết quả có trong `Logs/GroundCleanA-Gameplay/playmode-results.xml` và `unity-playmode.log`. Ảnh tại ranh xác nhận vạch cỏ cũ đã biến mất. Một số tile detail bên trong vẫn lộ nền vuông và màu xanh của atlas cũ. Các tile đó thuộc 88 ô đã giữ theo phạm vi của bản thử. Điều khiển bàn phím và chuột thật chưa được chạy qua tự động.

Tệp mới trong project gồm `SampleScene_GroundCleanA.unity`, `MapChunk_GroundCleanA.prefab`, `GroundCleanA_ChunkLayout.json` và ba tệp `.meta` tương ứng. Tài liệu này được cập nhật. Đối chiếu SHA-256 sau Play Mode xác nhận scene và prefab gốc, script gameplay, cấu hình project, VFX và assets Clean A có sẵn trong phạm vi kiểm đều khớp bản đầu.

## 7. Cleanup detail và đánh giá độ lặp

Lượt này so sánh prefab thử trước cleanup (`88` ô detail) với bản đã cleanup (`13` ô). Tọa độ dưới đây là tọa độ ô cục bộ `(x,y)` trong mỗi chunk. Mọi ô được gỡ khỏi `Detail_Ground_Map` đều có ô Clean A đầy đủ ở `Ground_Map` ngay bên dưới.

| Phân loại | Số ô | Xử lý |
| --- | ---: | --- |
| Cỏ, đốm màu và chuyển tiếp từ `Background_Green_TileSet` | 52 | Gỡ. Mỗi sprite có alpha 255 ở cả `256/256` pixel, phủ đè 30 ô Meadow, 1 Shade, 8 Dirt và 13 chuyển tiếp Clean A. |
| Mảng lát đá Forgotten Memories | 20 | Gỡ cả cụm. Mảnh có vùng trong suốt và màu gần nền mới, nhưng cụm lát đá chồng lên Dirt và làm lối đi dày chi tiết. |
| `stone and bush_479` | 3 | Gỡ ba bản sao chỉ có một pixel đục mỗi ô. Giữ bụi cây chính cùng cụm. |
| Hai cặp detail cỏ trong suốt và các prop cũ có silhouette riêng | 13 | Giữ nguyên Tile, sprite, tọa độ và thứ tự vẽ. |

Toàn bộ 88 ô ban đầu là Tile trang trí. Các Tile cũ có trường Collider Type `Sprite`, nhưng prefab không có `TilemapCollider2D` hoặc `CompositeCollider2D`. Không Tile nào tham chiếu GameObject để instantiate. `MapController` và `EnemySpawner` không đọc detail để nạp chunk hoặc sinh enemy. Collider của Player và enemy đến từ các GameObject gameplay hiện có.

### 13 ô giữ lại

| Tile | Tọa độ `(x,y)` | Detail |
| --- | --- | --- |
| `Grass_On-Top_TileSet_27` | `(8,-4)`, `(12,2)` | Nửa trái của hai cụm cỏ nhỏ |
| `Grass_On-Top_TileSet_28` | `(9,-4)`, `(13,2)` | Nửa phải của hai cụm cỏ nhỏ |
| `stone and bush_3` | `(-14,11)` | Biển gỗ |
| `stone and bush_29` | `(-4,3)` | Hoa vàng |
| `stone and bush_57` | `(-10,6)` | Hoa trắng |
| `stone and bush_60` | `(9,-8)`, `(-9,-4)`, `(9,6)` | Đá nhỏ |
| `stone and bush_455` | `(12,-5)` | Ngọn hoa tím |
| `stone and bush_471` | `(12,-6)` | Gốc hoa tím |
| `stone and bush_486` | `(-13,-8)` | Bụi cây |

### 75 ô gỡ khỏi prefab thử

| Hậu tố `Background_Green_TileSet` | Tọa độ `(x,y)` |
| --- | --- |
| `_0` | `(-8,3)` |
| `_3` | `(-9,-1)` |
| `_4` | `(-8,-14)`, `(13,-13)`, `(6,0)`, `(0,1)`, `(7,1)`, `(-8,6)` |
| `_5` | `(-15,-15)`, `(-15,-14)`, `(-15,-13)`, `(14,-13)`, `(14,-12)`, `(14,-11)` |
| `_22` | `(1,2)` |
| `_25` | `(8,-10)`, `(9,10)` |
| `_26` | `(-5,-6)`, `(13,-4)`, `(-14,0)`, `(11,7)` |
| `_27` | `(2,-6)`, `(4,-4)`, `(-13,-2)`, `(11,-1)`, `(-11,3)`, `(6,8)` |
| `_42` | `(-8,1)` |
| `_43` | `(0,2)` |
| `_45` | `(-7,9)` |
| `_46` | `(-14,-11)`, `(-12,-11)`, `(-13,7)`, `(-13,10)` |
| `_61` | `(1,-6)` |
| `_111` | `(-1,2)` |
| `_113` | `(-11,-6)`, `(-7,3)`, `(-1,3)` |
| `_114` | `(-10,-6)`, `(-6,3)`, `(0,3)` |
| `_135` | `(1,-5)`, `(-1,1)` |
| `_136` | `(1,1)` |
| `_137` | `(-11,-7)`, `(-7,1)` |
| `_138` | `(-10,-7)` |
| `_187` | `(0,-11)`, `(8,-11)`, `(0,-9)`, `(-2,13)` |

20 mảnh lát đá `TileSet_*` của Forgotten Memories được liệt kê theo thứ tự X tăng dần trên từng hàng. Các mảnh `271–273` ở `y=10, x=-2…0`, `315–318` ở `y=9, x=-3…0`, `366–370` ở `y=8, x=-3…1`, `409–413` ở `y=7, x=-3…1` và `455–457` ở `y=6, x=-2…0`. Ba ô `stone and bush_479` ở `(-14,-8)`, `(-14,-7)` và `(-13,-7)`.

### Chu kỳ chunk và phương án biến thể

`MapController` nạp hoặc lấy lại cùng một prefab cho mọi tọa độ chunk. Vì vậy cả 1.024 ID ground, hình Dirt (122 ô nền và 150 ô chuyển tiếp), hình Shade (39 ô nền và 36 ô chuyển tiếp) và các detail được giữ đều lặp sau mỗi 32 world unit trên cả hai trục. Vật liệu vẫn khớp qua cả 64 cạnh nối. Shade nối liên tục qua biên X ở hàng cục bộ `y=2…9`. Hai cặp mép có sai khác màu nhẹ có sẵn trong atlas đã nêu ở trên. Đường uốn Dirt và khối Shade có hình dáng riêng, dễ nhận ra khi đi qua vài chunk dù khung nhìn gần biên vẫn liền.

Nếu cần giảm lặp họa tiết sau này, có thể băm tọa độ world nguyên có dấu cùng một seed cố định. Với chunk `(cx,cy)` và ô cục bộ `(x,y)`, dùng khóa `(cx × 32 + x, cy × 32 + y)` và chỉ chọn Tile Clean A cùng họ, cùng mask và cùng bốn dải pixel mép. Đối chiếu atlas cho thấy `939/1.024` ô có ít nhất một lựa chọn như vậy, gồm 838 ô nền và 101 ô chuyển tiếp. Một component riêng của prefab có thể áp lại theo vị trí khi chunk được kích hoạt sau pooling. Điều này giữ đường đi và hình Shade hiện tại. Thay hình Shade trong tương lai cần biến thể layout có đỉnh biên dùng chung, hoặc quyết định vật liệu theo tọa độ đỉnh world, và vẫn phải loại mask `5/10`, chỗ Dirt chạm Shade trực tiếp và điểm giao ba vật liệu. Lượt cleanup chưa triển khai biến thể hoặc thay đổi hệ nạp chunk.

### Ảnh gameplay trước và sau cleanup

Hai lượt chạy chụp cùng tâm camera, cùng orthographic size `6.8` và độ phân giải `1280×720`. Mỗi cặp có cùng số Player, enemy và hiệu ứng trong cảnh. Vị trí cầu lửa có thể khác theo pha quỹ đạo. Ảnh lấy từ camera URP trong Play Mode nên không gồm HUD Screen Space Overlay.

| Khung hình | Trước cleanup | Sau cleanup |
| --- | --- | --- |
| Meadow | [Trước](../Logs/GroundCleanA-DetailReview/Before/01-player-meadow.png) | [Sau](../Logs/GroundCleanA-DetailReview/After/01-player-meadow.png) |
| Shade | [Trước](../Logs/GroundCleanA-DetailReview/Before/02-player-shade.png) | [Sau](../Logs/GroundCleanA-DetailReview/After/02-player-shade.png) |
| Dirt | [Trước](../Logs/GroundCleanA-DetailReview/Before/03-player-dirt.png) | [Sau](../Logs/GroundCleanA-DetailReview/After/03-player-dirt.png) |
| Transition | [Trước](../Logs/GroundCleanA-DetailReview/Before/04-player-transition.png) | [Sau](../Logs/GroundCleanA-DetailReview/After/04-player-transition.png) |
| Giao bốn chunk | [Trước](../Logs/GroundCleanA-DetailReview/Before/05-player-four-chunk-boundary.png) | [Sau](../Logs/GroundCleanA-DetailReview/After/05-player-four-chunk-boundary.png) |
| Enemy và VFX | [Trước](../Logs/GroundCleanA-DetailReview/Before/06-player-crowd-combat-vfx.png) | [Sau](../Logs/GroundCleanA-DetailReview/After/06-player-crowd-combat-vfx.png) |

Lối Dirt và chuyển tiếp hiện liền hơn khi bỏ các mảng vuông cũ. Player và enemy dễ nhận hình hơn ở đoạn giao đường đất. Player vẫn đọc được trên Shade, dù phần tối của sprite gần màu nền hơn. Trong hai khung combat, có 5 enemy đang hoạt động, 3 trong vùng camera, 2 cầu lửa từ `OrbitController` và 1 đạn thật từ pool. VFX cam/vàng nổi rõ, còn đạn xanh nhạt rất nhỏ ở mức zoom hiện tại. Ảnh tại giao bốn chunk không thấy đường kẻ, khe nền hoặc chồng ô. Mảng Shade và đường Dirt vẫn lặp về hình dạng theo chu kỳ chunk.

### Kết quả kiểm tra

- Unity Test Framework báo `1/1 Passed` ở cả lượt trước và sau. Runtime xác nhận `88 → 13` ô detail trên từng chunk. Cả 9 chunk đang hoạt động phủ `9.216` ô ground đúng ID, sprite, PPU và tọa độ, nền không sinh collider. [Trước](../Logs/GroundCleanA-DetailReview/Before/playmode-results.xml) · [Sau](../Logs/GroundCleanA-DetailReview/After/playmode-results.xml)
- Player di chuyển qua mép hình ảnh và mốc đổi vùng nạp, dash, kích hoạt đạn súng từ pool và cầu lửa có sẵn. Camera bám theo, enemy spawn, chunk cũ được thu hồi và tái sử dụng. Không có lỗi hoặc exception gameplay trong hai lượt kiểm. Phép kiểm dùng trạng thái input trong bộ nhớ và gọi cơ chế combat hiện có. Bàn phím và chuột thật chưa được thử.
- Chỉ dữ liệu `Detail_Ground_Map` của `MapChunk_GroundCleanA.prefab` và tài liệu này thay đổi. Scene thử dùng lại tham chiếu prefab hiện có. Đối chiếu SHA-256 xác nhận 388 tệp liên quan giữ đúng nội dung ban đầu, gồm cả scene thử, scene và prefab gameplay gốc, atlas Clean A, script, VFX và thiết lập project. Các Tile asset đã dùng trước cleanup vẫn nằm trong project.
