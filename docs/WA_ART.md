# Whisper of Erevale — Đồng bộ pixel art

WA01 và WA02 đã rà soát asset và chuyển 89 texture nhân vật, quái sang Point. WA03-A đã giảm sáng mặt nhân vật và đồng bộ Slime nước, Vampire, Mire Warden.

| Đợt | Phạm vi đã tích hợp |
| --- | --- |
| WA03-B | 24 file Slime gió, 24 Slime dung nham. Blight Matriarch 18 sheet, Rime Bastion 17, Eclipse Archon 17 gồm cả chuyển pha. Giữ màu đạn và vùng báo đòn. |
| WA04 | Mire Fen dùng groundTint trong Campaign và CampaignImporter. Đổi màu 3 texture Venom Forest, 14 Frozen Bastion và 3 Eclipse Ruins. |
| WA05 | 31 sheet kỹ năng gồm lõi và Vọng Âm. Giữ nguyên Glow, thời điểm đánh và thời lượng clip. |
| WA06 | 24 icon. Khi nhập lại thẻ, ưu tiên PixelFont và dùng font song ngữ dự phòng. Giới hạn cỡ chữ tối thiểu theo kích thước thẻ. |

Các cặp RGB gốc và đích nằm trong `Tools/PixelFX/wa_palette.json`. Màu đã được áp vào asset. Công cụ tạo icon đọc mục icons khi xuất lại. Với nguồn khác, nếu thay bằng bộ gốc, áp bảng tương ứng một lần vào pixel có alpha khác 0, bỏ qua lớp bóng của slime.

Chưa chạy Unity. Khi duyệt, kiểm tra hướng di chuyển và chuyển pha, độ rõ của đòn trên nền tuyết, hiệu ứng chồng nhau và thẻ tiếng Việt ở độ phân giải nhỏ.
