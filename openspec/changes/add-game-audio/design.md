## Decisions

- **D1 – Một bộ điều khiển sống suốt phiên chơi.** `AudioDirector` tự khởi tạo, chọn nhạc theo scene, chuyển chéo giữa hai nguồn.
- **D2 – Nạp theo tên từ `Resources/Audio`.** Thiếu tệp thì im lặng, nên có thể thêm nhạc sau mà không sửa mã.
- **D3 – Nhạc nhường.** Nhỏ lại khi thoại, minigame, tạm dừng; tắt khi xe khách hoặc easter egg đang phát nhạc riêng.
- **D4 – Tiếng ngắn tổng hợp bằng mã** (`art/audio/generate-sfx.js`); nhạc do công cụ AI tạo từ prompt, nguồn ghi trong `art/audio/SOURCES.md`.
