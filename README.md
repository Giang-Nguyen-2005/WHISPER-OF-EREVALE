# Whisper of Erevale

Game sinh tồn 2D nhìn từ trên xuống, xây dựng bằng Unity và C#. Từ **CampHub**, đi tới merchant để nâng cấp hoặc tới cổng chọn một trong bốn màn. Mỗi màn phát triển build trong 3 phút rồi hạ boss; thắng mở màn kế. Dùng súng/giáo, ba loại đạn và Awakening khi đủ mana.

## Chạy project

1. Mở bằng Unity **6000.3.10f1**, chờ Package Manager và import hoàn tất.
2. Nhấn **Play**: Editor tự khởi động từ CampHub và hiện menu chính.
3. Chọn **Vào khu trại / Enter Camp**, tới thương nhân hoặc cổng rồi nhấn **E**. Chọn màn để bắt đầu.

Đổi **Việt / English** ngay tại menu chính hoặc trong Cài đặt, kể cả lúc tạm dừng trong màn. Ngôn ngữ được lưu cùng hồ sơ; mặc định tiếng Việt. [Menu khởi động và song ngữ](docs/STARTUP_MENU_AND_LOCALIZATION.md).

Trại dùng bộ **artist-v2**, 15 clip/154 frame: cây, mái quầy, NPC chào, lửa/đèn, cổng và đom đóm. E tại cổng chạy kích hoạt rồi mở chọn màn; ESC hủy. [Khác biệt và luồng code trại mới](docs/ARTIST_CAMP_V2_INTEGRATION.md).

Sảnh là khu trại đi lại được, có shop **sáu nhánh**, cổng chọn màn, Settings và Credits. Gold, nâng cấp, màn đã mở và cài đặt được lưu khi đóng/mở game. [Luồng campaign, boss/shop và phần ôn code](docs/CAMP_CAMPAIGN_AND_SHOP.md).

| Điều khiển | Thao tác |
|---|---|
| WASD / phím mũi tên | Di chuyển |
| Chuột | Ngắm |
| Giữ chuột trái | Bắn súng |
| Nhấn chuột phải | Đâm giáo, hồi 3 giây; tự về súng sau 0,667 giây |
| Space | Dash khi đang di chuyển |
| Z | Sprint |
| R | Awakening khi đầy mana |
| E | Tương tác merchant/cổng trong trại; nhận rương trong màn |
| Q | Đổi đạn Ricochet / Pin / Return; mỗi loại giữ băng riêng |
| F | Nạp đạn chủ động; băng Pin kích hoạt các kim đang ghim |
| ESC | Settings/đóng cửa sổ trong trại; pause/tiếp tục trong màn |

Chọn thẻ và pause không tiêu tốn thời gian sinh tồn. Màn kết quả có nút **Play Again**.

## Combo Vọng Âm

Combo mở sẵn trong GroundCleanA: bắn bằng súng thường để đặt một dấu ấn 4 giây, nhấn chuột phải đâm giáo để kích nổ. Vụ nổ gây damage lan bán kính 1,25 tại frame impact, đồng thời cấp hộ thân chặn một đòn trong 0,75 giây khi đã hết cooldown 3 giây. Giáo mở sẵn có tầm 3 world unit, đẩy lùi nhẹ và hai lớp Core/Glow; chạm đòn tại frame 6/30 FPS. Thẻ Echo Lance mở ba mũi dài, Grand Lance tầm 6 và nội tại Thiên Thương ở cấp 5. Đạn Awakening không đặt dấu trong bản thử này.

[Báo cáo tích hợp và phần ôn code Vọng Âm](docs/VONG_AM_IMPLEMENTATION.md) giải thích luồng súng/giáo, Animation Event, pool, pause và cleanup. Bộ VFX được tạo bằng code trong pipeline PixelFX, PNG/JSON nguồn ở `Assets/_Game/Art/PixelFX/VongAm`.

[Khác biệt và luồng code Arcane Lance](docs/ARCANE_LANCE_INTEGRATION.md) ghi lại tầm mới, đồng bộ animation nhân vật với VFX và cách import lại.

[Điều khiển chuột trái/phải](docs/MOUSE_COMBAT.md) giải thích ưu tiên đòn giáo, cooldown, trở lại súng, nạp đạn và Awakening. Phím 1/2/3 không đổi vũ khí trong chế độ này.

## Skill nguyên tố

Thẻ **Snow Spirit** mở tinh linh tự thổi gió, làm chậm/đóng băng; tầm tăng đến 6, cấp 5 có Snow Queen, Blizzard và giáo phá băng. **Gravity Well** hút địch rồi Collapse; kết hợp Flame cấp 3 tạo vùng cháy. Flame cấp 5 mở Solar Orb, Ember Seed và Solar Burst. Storm Call giữ nhánh **Chain Lightning** sau Storm Power; chưa có bộ sét tiến hóa mới.

[Tiến hóa Giáo/Tuyết/Lửa: khác biệt, thông số và phần ôn code](docs/ASCENSION_INTEGRATION.md). Đợt tích hợp này chỉ biên dịch/build; bạn tự chạy thử gameplay.

Bộ đạn mới có Ricochet nảy, Pin ghim/nạp kích hoạt và Return quay về. Có bốn cộng hưởng: phản xạ băng, mạch điện giữa kim, giếng giữ/phóng đạn và hơi nước làm chậm đạn địch. [Rà assets, điều khiển và luồng code đạn/cộng hưởng](docs/AMMO_SYNERGY_INTEGRATION.md).

Đã thay **Spear Suite v2**, bộ **Octopath v2** và **Mire Warden bốn hướng** vào scene. Boss có overlay Enraged và animation chết trước màn thắng. [Khác biệt, timing mới và luồng code](docs/VISUAL_V2_REPLACEMENT.md).

[Báo cáo thay đổi, thông số và luồng code](docs/ELEMENTAL_SKILLS_INTEGRATION.md).


## Wave và boss

Campaign: **Mire Fen → Venom Hollow → Frozen Bastion → Eclipse Sanctum**, lần lượt gặp Mire Warden, Blight Matriarch, Rime Bastion và Eclipse Archon. Các màn dùng chung cơ chế chunk tái chế, với nền, wave và boss theo màn.

Venom, Frozen và Eclipse dùng **Unified Survival Biomes v2**: nền ba tầng nối theo tọa độ thế giới, landmarks thưa được tái sử dụng, bóng chân, ánh sáng cộng và tán cây mờ khi che player. Thời tiết nhẹ theo biome; collider props mặc định tắt. Mire giữ nền cũ. **AshenDesert** có sẵn dưới dạng biome bonus, nước động và gợn nước riêng, chưa thêm màn thứ năm. [Khác biệt và luồng code biome v2](docs/UNIFIED_BIOMES_V2_INTEGRATION.md).

Wave chuyển từ Swarm sang Runner, Hexcaster và Bulwark, có 15 giây nghỉ spawn trước boss. Mire Warden có chiêu lao và dậm báo vùng đỏ; dưới 50% HP đánh nhanh hơn. Phản công khi HUD báo **EXPOSED** để gây thêm damage. XP tăng theo ngưỡng 30, 44, 58… để phát triển build trước boss.

[Thông số wave/boss, khác biệt và hướng dẫn tự thử](docs/WAVES_AND_BOSS.md). Đợt này chỉ biên dịch/build, chưa chạy kiểm thử gameplay.

Ở mốc 60s và 120s có **sự kiện săn tinh anh tùy chọn**. Hạ mục tiêu trong 30s để rơi rương, lại gần nhấn E nhận XP/HP/mana. Tinh anh có xung đỏ báo trước và cửa sổ EXPOSED để phản công; bỏ qua sự kiện vẫn tiếp tục đánh boss bình thường. HUD chỉ hướng và màn kết quả thống kê số lượt săn/rương đã nhận.

[Thông số săn tinh anh, phần ôn code và hướng dẫn tự test](docs/ELITE_HUNTS.md).

## Build Windows

[Luồng sảnh/shop/save, giá và hướng dẫn tự thử](docs/LOBBY_SHOP_SAVE.md). Nút Play Again bắt đầu lượt mới; Lobby trở về sảnh.

Trong **File > Build Profiles**, chọn Windows x86_64. Build Settings dùng CampHub đầu tiên và bốn scene Stage sau. SampleScene_GroundCleanA giữ làm sandbox VFX trong Editor. Bản build cục bộ nằm ở `Builds/WhisperOfErevale/WhisperOfErevale.exe`; cần giữ executable cùng thư mục dữ liệu và DLL đi kèm.

## Các hệ thống chính

- Trạng thái lượt chơi, timer, kết quả và restart.
- Combat theo animation event, đạn, enemy cận chiến/tầm xa.
- Nâng cấp bằng ScriptableObject, prerequisite và hàng đợi chọn thẻ.
- Object pool có giới hạn, không cấp lại instance đang sử dụng.
- Nạp/tái sử dụng các chunk tilemap quanh người chơi.
- HUD, hit flash, camera shake, âm thanh và Awakening.

## Đọc code và kiểm tra

[Báo cáo trước/sau và hướng dẫn ôn code](docs/PORTFOLIO_DEMO_CHANGES.md) giải thích các quyết định và công thức chỉ số. Bộ kiểm hồi quy nằm trong `Assets/_Game/Tests/PlayMode`; chạy bằng **Window > General > Test Runner > PlayMode**. Kết quả build/kiểm thử cục bộ được ghi ở phần kiểm tra trong báo cáo.

Mốc wave/boss mới chưa chạy test gameplay; các ca cũ giả định tự thắng sau 180 giây cần cập nhật trước khi chạy lại. Xem hướng dẫn tự chơi thử trong [báo cáo wave/boss](docs/WAVES_AND_BOSS.md).

## Tài nguyên

Project dùng các tài nguyên được nhập sẵn, gồm The Female Adventurer, free slime mobs, Vampire, các pack UI/tilemap/VFX trong `Assets/_Game/Art`, Sci-Fi Weapons–Bullet Hell Sound Effects Pack và font Thaleah/TextMesh Pro. Chúng là tài nguyên bên ngoài, tách biệt với code gameplay và phần tích hợp. Các âm thanh ngắn trong `Assets/_Game/Audio/Demo` được tổng hợp cho bản demo này. Thông tin tác giả và điều khoản đi kèm từng pack nằm trong các thư mục tài nguyên tương ứng khi có.
