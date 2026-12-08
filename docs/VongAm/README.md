# Vọng Âm — sprite VFX

PNG và JSON gốc: `Assets/_Game/Art/PixelFX/VongAm/`.
Mở `docs/VongAm/index.html` bằng trình duyệt để xem chuyển động trên ba nền,
đổi 1×/4×, tạm dừng hoặc tiến từng tick. Mỗi tick là 1/24 giây.

| Animation | Frame | Sheet | Số frame | FPS | Loop |
|---|---|---|---|---|---|
| Mark | 32×32 | 256×32 | 8 | 12 | Có |
| ResonanceBurst | 96×96 | 768×96 | 8 | 24 | Không |
| GuardLoop | 64×64 | 512×64 | 8 | 12 | Có |
| GuardBreak | 64×64 | 384×64 | 6 | 24 | Không |

Tất cả sheet nằm một hàng, không padding, không border, không trim, không xoay.
Pivot giữa frame, PPU 32. RGB chỉ dùng palette được yêu cầu; alpha chỉ gồm
0, 64, 128, 192, 255. Dữ liệu RGBA là straight alpha, không premultiply RGB.
Pixel trong suốt hoàn toàn có RGBA = (0,0,0,0).

## Import Unity

1. Chọn từng PNG: Texture Type = Sprite (2D and UI), Sprite Mode = Multiple.
2. Pixels Per Unit = 32; Filter Mode = Point; Compression = None;
   Generate Mip Maps = Off; Non Power of 2 = None; Wrap Mode = Clamp.
   Bật Alpha Is Transparency, Mesh Type = Full Rect.
3. Trong Sprite Editor, Slice theo Grid by Cell Size đúng kích thước frame
   ở bảng trên, Offset = (0,0), Padding = (0,0), Pivot = Center.
   Giữ **Keep Empty Rects** để giữ cả frame trong suốt cuối của hai hiệu ứng không loop.
4. Tạo AnimationClip theo thứ tự trái sang phải, Samples đúng FPS. Chỉ bật
   Loop Time cho Mark và GuardLoop. Key cuối ở `(frameCount - 1)/FPS`;
   Unity đã tính đủ thời lượng `frameCount/FPS` cho các sample của bộ này.
   Không thêm key giữ tại `frameCount/FPS`: kiểm tra trong Unity cho thấy cách đó
   làm dư một frame. Importer đặt start/stop time và event kết thúc theo đúng thời lượng.

JSON ghi rect theo gốc trên trái. Khi dùng API Rect của Unity, đổi y thành
`sheetHeight - rect.y - rect.h`. Pivot chuẩn hóa là (0.5,0.5).
ResonanceBurst có `impactFrame = 2`, tương ứng `2/24 = 0.083333...` giây.
GuardBreak frame 0 khớp chính xác GuardLoop frame 0. Nếu trạng thái shield
đang ở pha khác, hình ellipse vẫn giữ nguyên; điểm sáng chuyển về pha chuẩn.

Preview GIF phát lại hai hiệu ứng không loop mỗi giây để quan sát và giữ
frame cuối trong suốt trong khoảng nghỉ. Đây chỉ là hành vi preview.

## Tái tạo bằng pipeline hiện có

Từ thư mục gốc project, dùng Node 18+ và Python có Pillow:

```powershell
node Tools/PixelFX/export-vong-am.mjs C:/Users/Giang/pixelfx
node Tools/PixelFX/vong-am/check-timing.mjs C:/Users/Giang/pixelfx
python Tools/PixelFX/vong-am/preview-and-check.py
```

Nếu bỏ tham số, script tìm PixelFX tại `%USERPROFILE%/pixelfx`.
Renderer dùng `renderFrames`, `Painter`, `createFx`, `composite` và PNG encoder
từ pipeline PixelFX project đang dùng cho HUD. Adapter đóng sheet sao chép
thẳng RGBA để giữ palette, alpha, bố cục một hàng. Không sửa pipeline bên ngoài.

Hình được raster ở độ phân giải gốc bằng cụm pixel và dải màu rời rạc.
Không blur, không supersample, không additive blend. Không dùng random;
tám mảnh có góc/hướng cố định, vị trí là hàm của thời gian tuyệt đối.
Các cặp đối xứng giữ tâm ổn định. Preview 4× chỉ nhân pixel nearest-neighbor.

## Kiểm tra đã thực hiện

- Đọc lại PNG xuất để kiểm tra kích thước, mọi RGB/alpha và rect trong JSON.
- Tâm bounding box tất cả frame có hình trùng pivot chính giữa.
- Khoảng trống nhỏ nhất: Mark 4 px, ResonanceBurst 8 px, GuardLoop 6 px,
  GuardBreak 4 px; không pixel hiệu ứng nào chạm mép cell.
- Bán kính mọi pixel của ResonanceBurst không vượt 40 px.
- Frame cuối ResonanceBurst và GuardBreak hoàn toàn trong suốt.
- Vùng giữa guard trong suốt; GuardBreak frame 0 bằng GuardLoop frame 0.
- Render lấy thời gian trực tiếp, render ngược thứ tự và render tuần tự cho
  kết quả giống nhau. Hai loop tại đúng chu kỳ trùng trạng thái thời gian 0.
- Chênh lệch pixel khi nối frame cuối về frame đầu không vượt bước chuyển
  thông thường trong loop; không chèn bản sao frame đầu ở cuối sheet.
- Đã xem contact sheet 1×/4× trên nền olive, đất và tối: hình chính vẫn đọc
  được ở 1×, các frame cuối giảm sáng có chủ đích.

Báo cáo xuất ảnh: `validation.json`, `timing-validation.json`. Bộ VFX đã được import
và kiểm tra trong Unity 6000.3.10f1 cùng combo gameplay trên GroundCleanA.
Xem [báo cáo tích hợp Unity](../VONG_AM_IMPLEMENTATION.md) để đọc kết quả và phần ôn code.
PNG/JSON gốc giữ nguyên; các clip/controller/prefab được sinh riêng trong project.

Trong Unity có thể dùng **Tools > PixelFX > Import Vong Am Assets**, sau đó mở
GroundCleanA và chọn **Tools > PixelFX > Configure Open GroundCleanA for Vong Am**.
Importer giữ Sprite ID khi chạy lại, gắn impact event từ JSON và không nhân đôi pool.

## File preview

- `contact-{olive,earth,dark}-{1,4}x.png`: toàn bộ frame đúng thứ tự.
- `animated-{olive,earth,dark}-{1,4}x.gif`: chuyển động trên ba nền.
- `index.html`: preview dùng PNG gốc, thời gian thực, không lượng tử hóa GIF.
- `overview.png`: đối chiếu các hình chính trên ba nền.

Nền preview chỉ nằm trong `docs/VongAm`, không được bake vào PNG gốc.
