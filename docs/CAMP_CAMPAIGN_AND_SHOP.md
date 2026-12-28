# Sảnh đi lại, campaign và shop

Ngày 03/12/2026. Game vào **CampHub** thay cho màn menu phẳng: đi tới thương nhân để nâng cấp, tới cổng để chọn màn. Tận dụng skin/font, atlas nhà/lều và icon hiện có; chưa cần tạo thêm UI bắt buộc.

## Luồng chơi

**Camp → shop/cổng → một lượt sinh tồn → boss → kết quả → màn tiếp hoặc trở về trại.**

- WASD/phím mũi tên: đi trong trại; E gần merchant/cổng để mở giao diện.
- ESC: mở Settings hoặc đóng cửa sổ trong trại. Settings có âm lượng/fullscreen; Credits và Quit nằm tại đây.
- Mỗi màn là một lượt riêng: skill/HP/XP khởi tạo lại, còn gold và nâng cấp sảnh giữ lâu dài.
- Kết quả có NEXT STAGE nếu thắng và còn màn kế; LOBBY về trại; PLAY AGAIN chơi lại màn hiện tại.
- Bốn thẻ màn hiển thị portrait boss, mô tả, trạng thái khóa/đã hoàn thành. Màn đã mở luôn có thể chơi lại.

## Bốn màn và boss

| Màn | Boss | HP baseline | Đặc trưng |
|---|---|---:|---|
| Mire Fen | Mire Warden | 2600 | Lao, dậm đất, EXPOSED và Enraged đã có. |
| Venom Hollow | Blight Matriarch | 2800 | Phun độc, vùng độc, lunge. Phase 2 tăng số đạn, có Brood Mite bắn được, hai nhịp lunge để lại MutagenPool và vòng ChitinSpine. |
| Frozen Bastion | Rime Bastion | 3200 | Quạt CryoShard, FrostNova; phase 2 ném năm FrostChakram quay về và dựng sáu GlacialSpire quanh vị trí player đã chụp. |
| Eclipse Sanctum | Eclipse Archon | 3600 | Volley/barrage; phase 2 dùng SolarLance, tia EclipseBeam quét hoặc hai vòng đạn cùng năm MeteorZone. |

Ba boss mới nhập đủ **27 clip thân**, bốn hướng, bộ hình phase 2 riêng và **17 VFX**. Khi dưới 50% HP, phát Phase2Transform rồi đổi bộ hình; boss không nhận damage trong đoạn chuyển dạng ngắn. Recovery giữ EXPOSED +25% damage. Các đòn phát tại impact của clip/VFX; không lấy event của sprite slime cũ để gây thêm hit.

Brood Mite có HP/collider riêng, tối đa sáu con sống do boss triệu hồi. Projectile mới chịu Steam như đạn địch hiện có. Projectile, pool độc, beam và minion được dọn khi boss chết, player thua hoặc owner bị hủy. Callback trễ kiểm tra SpawnVersion để tránh ảnh hưởng instance tái sử dụng.

Các màn giữ sáu giai đoạn, săn tinh anh 60s/120s, nghỉ spawn từ 165s và boss tại 180s. Tỉ trọng enemy thay đổi: Venom nhiều Runner, Frozen nhiều Bulwark, Eclipse tăng Hexcaster. Boss mới xuất hiện lệch sang bên phải để sprite cao nằm rõ hơn trong camera; Mire giữ vị trí cũ.

Các màn tái sử dụng nền/chunk GroundCleanA, thay phối màu, wave và boss; **chưa phải ba tileset môi trường hoàn toàn mới**. Mỗi màn chỉ prewarm boss được chọn và các pool cần cho boss đó.

## Shop sáu nhánh

Chọn thẻ để xem mức hiện tại, mức kế, giá và số gold còn thiếu. Mỗi nhánh ba cấp; chỉ cập nhật sau khi lưu thành công, hiệu lực từ lượt tiếp theo. Có animation mở/đóng cửa sổ, hover/nhấn nút, phản hồi icon và thông báo mua.

| Nhánh | Mỗi cấp | Giá cấp 1 / 2 / 3 |
|---|---|---|
| Vitality | +5 HP tối đa | 20 / 45 / 80 |
| Gem Reach | +0,35 phạm vi hút gem | 15 / 35 / 65 |
| Arcane Spark | +5 mana đầu lượt | 25 / 50 / 90 |
| Sharpened Arms | +2 bonus damage dùng chung | 30 / 65 / 110 |
| Quick Reload | −8% thời gian nạp so với gốc | 25 / 55 / 95 |
| Quickstep | −0,5s hồi lướt giáo (gốc 2,5s), không dưới 1s | 30 / 60 / 100 |

Icon bổ sung tận dụng icon đạn và MoveSpeed. Lều/quầy/cổng là sprite rect từ tileset_camp.png và TilesetHouse.png; atlas gốc không bị sửa. Avatar dùng art/controller adventurer; merchant dùng bản recolor làm placeholder có thể thay sau. Avatar được sắp lớp theo vị trí để đi trước/sau props; lều, quầy và cổng có collider.

## Tiến độ và save

Màn 1 mở sẵn. Thắng và lưu kết quả thành công sẽ ghi clearedStages, nâng unlockedStage và cộng gold trong **cùng một commit**. Thua không mở màn. Tiếp tục dùng receipt theo runId để tránh nhận thưởng lặp.

Giữ file profile-v1.json, coin, ba rank cũ, volume/fullscreen và backup. Trường mới mặc định 0/danh sách rỗng khi đọc save cũ. Thắng Mire Warden ở phiên bản cũ chưa có stageId nên không được suy đoán thành một màn đã hoàn thành; thắng Mire Fen trong campaign để mở màn 2.

## Scene và luồng code

- CampHub.unity: sảnh, avatar, merchant, cổng, camera, âm thanh và EventSystem.
- Stage_MireFen.unity, Stage_VenomHollow.unity, Stage_FrozenBastion.unity, Stage_EclipseSanctum.unity: bốn lượt chiến đấu.
- CampaignCatalog lưu tên/scene/boss/theme/portrait và assets sảnh; StageRun chọn boss, màu chunk và ngữ cảnh save.
- CampHub xử lý di chuyển/proximity; CampHubUI tạo shop/chọn màn/Settings; CampDepthSort sắp lớp avatar.
- CampaignBoss điều khiển pattern theo archetype; HostileProjectile xử lý đạn quay về, đáp độc và Steam; BossVisualDriver chọn normal/phase2 theo hướng.
- PlayerProfile ghi sáu nhánh và tiến độ; GameManager áp dụng meta một lần và lưu kết quả; FrontEndUI xử lý Next Stage/Return Camp.
- CampaignBossImporter đọc schema rows/phase2Image; CampaignImporter tạo asset, sảnh và bốn scene. Công cụ dựng lại scene campaign, nên chỉ chạy lại khi muốn tái sinh các scene này.

Build Settings dùng CampHub đầu tiên, sau đó bốn Stage. SampleScene_GroundCleanA giữ làm sandbox VFX cũ trong Editor; reload vẫn hỗ trợ khi scene không nằm trong build.

## Xác nhận và tự chơi thử

Build Windows thành công: **0 lỗi**, 1 cảnh báo cũ CS0414 tại WaveSpawner. Preflight xác nhận năm scene, bốn boss, đủ frame bốn hướng/phase2 và không missing script trên scene. Chỉ compile/import/build; **không chạy gameplay, PlayMode, automated test hoặc preview UI**.

Mở **CampHub.unity** để thử luồng chính. Mở trực tiếp scene Stage rồi Play để thử boss mà không phải mở khóa qua trại. Có thể đổi Survival Duration trên GameManager thành 10s trong lúc Play để gặp boss sớm; thoát Play khôi phục dữ liệu scene. Chơi trong Editor vẫn dùng save hiện có.

Ưu tiên thử E tại merchant/cổng; đóng cửa sổ và đi lại; mua rồi vào màn xem chỉ số; thắng/thua/replay/Next Stage/Return Camp; quit/mở lại giữ gold/rank/màn; từng boss trước/sau 50% HP; pause và kết thúc khi đang có projectile/pool/beam. Bố cục UI, va chạm và độ khó cần được xác nhận bằng chơi thật.

Nguồn lab giữ nguyên, hash ở Logs/Campaign-source-assets.json; code/data trước sửa ở Logs/Campaign-before. Log build: Logs/Campaign-build-final.log.
