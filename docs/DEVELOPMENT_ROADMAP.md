# Lộ trình đưa prototype vào portfolio

Cập nhật campaign 03/12/2026: đã thêm trại đi lại, cổng chọn bốn màn, ba boss Blight Matriarch/Rime Bastion/Eclipse Archon có bộ hình phase 2, shop sáu nhánh và mở màn lưu cùng thưởng. Xem [báo cáo campaign/sảnh/shop](CAMP_CAMPAIGN_AND_SHOP.md). Dùng lại UI/atlas hiện có; người dùng tự chơi thử, đợt này chỉ compile/build.

Cập nhật visual 02/12/2026: đã thay Spear Suite v2, năm effect Octopath v2 và Mire Warden bốn hướng; đồng bộ impact giáo/boss, giữ Death 0,8s trước kết quả thắng. Xem [báo cáo thay visual](VISUAL_V2_REPLACEMENT.md). Đợt này chỉ biên dịch/build, chưa chạy gameplay/test.

Cập nhật đạn/cộng hưởng 02/12/2026: đã nối ba loại đạn, đổi loại bằng thẻ nâng cấp, F nạp chủ động và bốn phản ứng Tuyết/Sét/Gravity/Lửa. Xem [báo cáo rà assets và tích hợp](AMMO_SYNERGY_INTEGRATION.md). Khế ước bên dưới vẫn là backlog, chưa triển khai.

Cập nhật sảnh/shop 01/12/2026: đã triển khai sảnh, 3 nâng cấp lâu dài, thưởng theo lượt, save/backup, volume/fullscreen và credits bằng UI có sẵn. Người dùng tự thử luồng đầy đủ; chỉ biên dịch/build ở đợt này. Xem [báo cáo sảnh/shop/save](LOBBY_SHOP_SAVE.md). Bước tiếp theo là chỉnh theo kết quả chơi tay và đóng video/README bản CV.

Cập nhật wave/boss 01/12/2026: đã triển khai 6 giai đoạn, 4 vai trò enemy, XP tuyến tính và Mire Warden; thắng khi hạ boss. Người dùng tự chơi thử/cân bằng; không chạy test gameplay ở đợt này. Xem [báo cáo wave và boss](WAVES_AND_BOSS.md). Sảnh/shop/save là phần tiếp theo.

Cập nhật 01/12/2026: đã tích hợp Tinh Linh Tuyết v2, Gravity v2, sét nối, cháy/nổ và các thẻ nâng cấp vào GroundCleanA. Điều khiển chuột trái/phải giữ nguyên. Xem [báo cáo skill nguyên tố](ELEMENTAL_SKILLS_INTEGRATION.md); cân wave, boss và sảnh/shop vẫn là phần tiếp theo.

Cập nhật Vọng Âm: combo đã có trên GroundCleanA, 25/25 kiểm thử pass và Windows build thành công. Bước gameplay tiếp theo là cân HP địch, sức mạnh player và nhịp wave dựa trên chơi thử; xem [báo cáo Vọng Âm](VONG_AM_IMPLEMENTATION.md).

Cập nhật 30/11/2026: bản demo GroundCleanA đã có vòng chơi 180 giây, menu/kết quả/restart, sửa pool/nâng cấp/vũ khí, build Windows và 12 ca Play Mode pass. README và báo cáo ôn code đã có. Các tiêu chí chơi bằng input thật, cân bằng, Profiler, thử trên máy khác và video vẫn cần thực hiện. Chi tiết tại [báo cáo triển khai](PORTFOLIO_DEMO_CHANGES.md).

Project có đủ hệ thống để kể câu chuyện kỹ thuật về combat theo animation, wave theo dữ liệu và tái sử dụng đối tượng. Bản demo dùng trong CV cần chứng minh người khác có thể tự mở build, hiểu cách chơi và kết thúc một lượt. Các chỉ tiêu sau là mục tiêu cho công việc tiếp theo.

| Giai đoạn | Công việc | Tiêu chí nghiệm thu |
|---|---|---|
| 1 · Khôi phục bản chạy | Giải quyết lỗi build theo log trong audit. Kiểm tra controller camera và prefab trong Inspector. Ghi phiên bản, máy và cách build. | Build Windows từ bản sao sạch, mở được SampleScene ngoài Editor, không có lỗi C# hoặc Missing Script ở scene và prefab gameplay. |
| 2 · Khép kín một lượt | Làm rõ thẻ mở đầu, hướng dẫn phím và mục tiêu. Hoàn thiện chết, thắng sau khi dọn wave cuối, chơi lại và xử lý hết thẻ. | Người thử tự vào game, đổi vũ khí và nâng cấp. Thử chết giữa wave, thắng, hết thẻ và tăng nhiều cấp cùng lúc. Mỗi cấp xử lý đúng một lựa chọn hoặc bỏ qua có chủ đích. Chơi lại 3 lần, HP, XP, mana, wave và thời gian đều reset. |
| 3 · Combat và VFX | Kiểm tra frame gây damage của giáo, đường đạn của cả hai phe, báo hiệu vampire sắp bắn. Cân hit flash, độ rung, âm thanh, Smite và ultimate theo độ quan trọng của đòn. | Quay chậm một đòn trúng và một đòn hụt cho từng vũ khí. HP đổi đúng lúc tiếp xúc, người thử phân biệt được đạn địch và vùng Smite khi nhiều slime cùng xuất hiện. Clip chết hiển thị được trước màn kết thúc. |
| 4 · Ổn định và hiệu năng | Stress pool bằng cách giữ enemy/gem sống đến wave hỗn hợp. Theo dõi instance ID, callback trễ, collider, màu sprite và GC khi bắn hoặc vượt ranh giới chunk. Tối ưu theo số đo. | Chạy 3 lượt trên cùng máy, ghi CPU/GPU frame time p95, GC.Alloc và số object trước/sau. Mục tiêu đề xuất 60 FPS tại 1080p trên máy được ghi tên. Không tái cấp object đang dùng, không có chunk hở khi đi chéo hoặc qua tọa độ âm, số chunk active về 9 sau mỗi lần đổi ô. |
| 5 · Đóng gói CV | Tạo bản build tải được, video 45–60 giây và README ngắn. Trình bày đóng góp cá nhân, nguồn art/audio, sơ đồ XP hoặc pool và một kết quả Profiler có thể tái đo. | Một người trên máy khác chạy được bản phát hành, hoàn thành một lượt bằng hướng dẫn đi kèm. Link CV mở được build và video, số liệu ghi rõ cấu hình và tình huống đo. |

Ưu tiên giai đoạn 1–2 trước khi thêm enemy hoặc wave mới. Mỗi giai đoạn sửa trong thay đổi riêng và đối chiếu lại SampleScene, dữ liệu serialize cùng GUID trước khi bàn giao.

## Backlog khế ước ngày 02/12/2026

Đã ghi nhận ba ý tưởng dưới đây để phát triển tiếp; **chưa triển khai**. Các thông số là baseline thảo luận, chưa chốt cân bằng. Hiện ưu tiên cải thiện gameplay bằng assets sẵn có; bộ art/animation boss mới đang tạm hoãn.

Đền thờ dự kiến xuất hiện khoảng 35 giây. Đến gần nhấn E, chọn một khế ước hoặc bỏ qua; mỗi lượt chỉ chọn một, hiệu lực đến hết lượt. Có thể tạo thêm ba icon pixel 32×32 nền trong suốt, cần đọc rõ ở kích thước nhỏ. Tên và hình icon sẽ đi theo các khế ước mới dưới đây, thay cho bộ tăng chỉ số đơn thuần được đề xuất ban đầu.

| Khế ước | Cơ chế | Đánh đổi và quyết định |
|---|---|---|
| Vọng Thương | Mỗi cú đâm có một ảo thương đâm tiếp sau 0,25 giây, gây 60% sát thương; tái sử dụng animation giáo. | Súng giảm 20% sát thương. Bắn đặt dấu rồi căn hướng để hai nhịp thương trúng nhóm địch. |
| Lòng Tham | Gem nằm trên đất lớn dần, đạt gấp đôi XP sau 8 giây. | Gem biến mất sau 15 giây. Chọn nhặt sớm để lên cấp an toàn hoặc quay lại đúng lúc để lấy nhiều XP. |
| Săn Kép | Mỗi đợt săn có hai tinh anh cùng lúc, mỗi con có một rương riêng. | Thời hạn săn giữ nguyên. Chọn mục tiêu và vị trí đánh; hạ được một con vẫn nhận rương của con đó. |

Trước khi triển khai cần chốt cách ảo thương tương tác với đánh dấu, bộ đếm Thiên Thương và phản ứng nguyên tố để tránh kích hoạt lặp; tuổi gem có tiếp tục tính khi đang được hút hay không; cách HUD và kết quả đếm hai mục tiêu trong một đợt săn. Pause/chọn thẻ phải dừng mọi đồng hồ của khế ước. Các ý tưởng này chưa thay đổi mã gameplay hoặc assets hiện tại.
