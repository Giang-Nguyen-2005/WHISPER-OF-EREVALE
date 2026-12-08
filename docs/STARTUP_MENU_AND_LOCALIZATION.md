# Menu khởi động và Việt / English

Trước đây Play vào thẳng khu trại. Giờ Play trong Editor và chạy EXE đều hiện menu chính trên nền trại: Vào khu trại, Cài đặt, Credits, Thoát và đổi ngôn ngữ. Avatar chỉ đi lại sau khi đóng menu. Trở về từ màn chiến đấu vào thẳng trại; trong Cài đặt của trại có nút về menu chính.

`StartupMenuEditor` đặt `EditorSceneManager.playModeStartScene` thành CampHub, nên không cần đổi scene đang chỉnh trước khi Play. Unity khôi phục scene biên tập khi dừng Play. Build giữ CampHub đứng đầu danh sách năm scene.

`CampHubUI` giữ cờ vào trại trong phiên chạy; cờ được reset mỗi lần Play, kể cả khi tắt Domain Reload. Menu dùng lại panel, button, animation và Snow Spirit có sẵn.

`PlayerProfile.Data.language` lưu `vi` hoặc `en` bằng cơ chế commit hiện có. Save cũ mặc định tiếng Việt, giữ nguyên vàng, nâng cấp và tiến độ. Nút ngôn ngữ nằm ở menu chính và Cài đặt, cả trong trại lẫn màn pause.

`GameLocalization` đọc bảng Anh–Việt trong `Assets/_Game/Resources/Localization/Vietnamese.txt`. `LocalizedText` giữ riêng câu gốc, đổi ngôn ngữ thuận nghịch và cập nhật các nhãn động khi số thay đổi. Giữ nguyên tag rich text, phím điều khiển và tên riêng boss. Bảng phủ menu, shop, chọn màn, HUD chiến đấu, săn phụ, thẻ nâng cấp và kết quả.

Tiếng Việt dùng atlas Liberation Sans có dấu, tạo bởi `LocalizationImporter` từ font đã có trong TextMesh Pro. English giữ font pixel hiện tại. Nhãn tự thu chữ trong giới hạn để phù hợp khung. File nguồn và OFL của Liberation Sans có sẵn tại `Assets/TextMesh Pro/Fonts`.

Chỉ kiểm tra biên dịch, tài nguyên/font và đóng gói; không chạy gameplay. Khi tự kiểm tra, ưu tiên: Play từ scene bất kỳ; menu chặn di chuyển; đổi ngôn ngữ cả hai chiều; khởi động lại giữ lựa chọn; vào trại, shop, chọn màn, pause và kết quả. Duyệt thêm thẻ mô tả dài ở độ phân giải bạn dùng.
