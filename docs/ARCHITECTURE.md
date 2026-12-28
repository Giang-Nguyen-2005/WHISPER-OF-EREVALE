# Whisper of Erevale — Kiến trúc gameplay

[Chạy project](../README.md) · [Scripts](../Assets/_Game/Scripts/) · [Cấu hình chiến dịch](../Assets/_Game/Data/Encounter/Campaign.asset)

## Vòng đời một lượt

```mermaid
flowchart LR
    Camp[CampHub] --> Select[Chọn màn]
    Select --> Ready
    Ready --> Playing
    Playing --> Paused
    Paused --> Playing
    Playing --> Upgrading
    Upgrading --> Playing
    Playing -->|Boss hoặc người chơi gục| Ending
    Ending -->|Kết thúc hoạt ảnh| Ended
    Ended -->|Đã lưu| Camp
    Ended -->|Chơi lại hoặc màn kế| Ready
```

Sơ đồ mô tả đường đi thông thường. CampHub và chọn màn là giao diện ngoài trận. Từ Ready đến Ended là các trạng thái của [GameManager](../Assets/_Game/Scripts/Manager/GameManager.cs). Chơi lại nạp scene mới. Rời trận từ Pause cần xác nhận và không phát thưởng.

| Thành phần | Trách nhiệm | Giới hạn |
| --- | --- | --- |
| [CampHubUI](../Assets/_Game/Scripts/UI/CampHubUI.cs) | Mở shop, chọn màn, chuyển scene | Kiểm tra quyền vào màn trước khi nạp |
| [StageRun](../Assets/_Game/Scripts/Manager/StageRun.cs) | Đọc màn từ catalog, thiết lập boss và môi trường | Chỉ số stage phải khớp thứ tự catalog |
| [EnemySpawner](../Assets/_Game/Scripts/Enemy/EnemySpawner.cs) | Đọc timeline, giới hạn số quái và gọi boss | Các scene chiến dịch dùng timeline của EnemySpawner |
| [LevelUpManager](../Assets/_Game/Scripts/Manager/LevelUpManager.cs) | Xếp hàng lượt chọn thẻ | Nếu không còn lựa chọn thì bỏ hàng đợi để tránh đứng trận |
| [FrontEndUI](../Assets/_Game/Scripts/UI/FrontEndUI.cs) | Chuyển menu theo sự kiện trạng thái và yêu cầu lưu lại | Chặn chuyển cảnh khi phần thưởng chưa lưu |

### Vì sao có cả Ending và Ended?

Trong Ending, hệ thống chiến đấu ngừng nhận hành động nhưng hoạt ảnh kết thúc vẫn có thể chạy. GameManager chờ thời lượng trình diễn theo thời gian thực. Sau đó FinishRun quyết định kết quả, thử ghi thưởng và chuyển sang Ended. Nếu chỉ dùng tốc độ thời gian làm điều kiện, rất khó phân biệt kết thúc trận với tạm dừng hay chọn thẻ.

Hướng dẫn mở bằng H là ngoại lệ. Trận vẫn ở Playing, hướng dẫn tạm giữ tốc độ thời gian. [HowToPlayGuideUI](../Assets/_Game/Scripts/UI/HowToPlayGuideUI.cs) kết thúc nhịp khựng của đòn đánh trước khi lưu tốc độ. Các điểm nhận lệnh chiến đấu cũng kiểm tra trạng thái hướng dẫn.

## Từ viên đạn đến vụ nổ Vọng Âm

1. [GunWeapon](../Assets/_Game/Scripts/Combat/GunWeapon.cs) quản lý nhịp bắn và nạp. Trong chiến dịch, [AmmoLoadout](../Assets/_Game/Scripts/Combat/AmmoLoadout.cs) tạo đạn theo loại đang dùng. Viên chính có thể đặt Ấn lên mục tiêu sống sót.
2. [PlayerMovement](../Assets/_Game/Scripts/Player/PlayerMovement.cs) nhận lệnh lướt và tính số bước vật lý. [PlayerCombat](../Assets/_Game/Scripts/Player/PlayerCombat.cs) quyết định có kèm đâm giáo hay không. Thức Tỉnh giữ khả năng lướt nhưng tắt đâm giáo.
3. [SpearWeapon](../Assets/_Game/Scripts/Combat/SpearWeapon.cs) lọc mục tiêu trùng và thử kích nổ trước khi trừ máu bằng giáo. Nếu đảo thứ tự, đòn kết liễu có thể xóa Ấn trước lúc nổ.
4. [VongAmCombat](../Assets/_Game/Scripts/Combat/VongAmCombat.cs) xử lý nổ diện rộng và điều kiện nhận khiên. Nếu thiếu hiệu ứng nổ, coroutine dự phòng vẫn xử lý tác động sau khoảng trễ.

## Dữ liệu, bộ nhớ và hiệu năng

- **Dữ liệu gốc** nằm trong [Data](../Assets/_Game/Data/). Hệ số HP, sát thương, nhịp sinh và thưởng thắng đọc qua [StageDifficulty](../Assets/_Game/Scripts/Core/StageDifficulty.cs). Boss dùng dữ liệu riêng. Swarm có thể bỏ qua hệ số HP để giữ ngưỡng một viên.
- **Trong trận**, [ObjectPooler](../Assets/_Game/Scripts/Utils/ObjectPooler.cs) tìm object rảnh bằng con trỏ vòng. Tái sử dụng giúp giảm tạo và hủy object. Khi cả pool bận, tìm kiếm vẫn có thể duyệt toàn bộ danh sách. Bên gọi phải xử lý trường hợp hết chỗ.
- **Đòn dây chuyền** có thể truy vấn mục tiêu ngay trong lúc xử lý danh sách cũ. [EnemyQuery](../Assets/_Game/Scripts/Combat/EnemyQuery.cs) có Find dùng lại bộ đệm và Snapshot mượn danh sách riêng. Phạm vi using trả danh sách sau khi xử lý. Bộ đệm vật lý hiện giới hạn 256 collider mỗi truy vấn.
- **Giữa các trận**, [PlayerProfile](../Assets/_Game/Scripts/Core/PlayerProfile.cs) lưu nâng cấp, màn đã mở, cài đặt và tối đa 32 biên nhận. Ghi file tạm trước khi thay file chính. Sau khi đọc dự phòng, lần ghi thành công kế tiếp giữ lại bản dự phòng tốt. Biên nhận chống cộng trùng trong phạm vi lịch sử còn lưu.

## Kiểm tra và đo

[RunTelemetry](../Assets/_Game/Scripts/Manager/RunTelemetry.cs) ghi kết quả vào `balance-log.jsonl` trong `Application.persistentDataPath`. Các lượt DryRun không ghi vào log người chơi. Dùng cùng màn, cùng cấp nâng cấp trại và cùng cách điều khiển khi so sánh. Số lần kích hoạt, số viên Thức Tỉnh đã bắn và số dấu kích nổ giúp phân biệt lối chơi. Số đạn bắn ra không cho biết số đạn trúng.

Để kiểm chứng thay đổi hiệu năng, đo CPU Main Thread, GC Alloc và thời gian khung hình ở phân vị 95 trên cùng thiết bị, cùng cảnh và mật độ quái tương đương. Tách thời gian tạo pool lúc vào màn khỏi thời gian chiến đấu. Xem [dữ liệu cân bằng và giới hạn phép đo](BALANCE.md).
