## ADDED Requirements

### Requirement: Cảnh xe buýt VinBus 08 qua Làng Đại học

Mỗi chuyến VinBus 08 giữa Xóm trọ và KHTN Cơ sở 2 SHALL phát một cảnh xe chạy khoảng 7 giây trước khi tải cảnh đích, cho phép bỏ qua bất kỳ lúc nào, và MUST NOT thay đổi giá vé, điểm xuất hiện hay dữ liệu lưu của chuyến xe.

#### Scenario: Đi từ Xóm trọ tới trường

- **WHEN** người chơi lên VinBus 08 ở Xóm trọ để sang KHTN
- **THEN** cảnh xe buýt chạy qua lần lượt Nhà Văn hóa Sinh viên, ĐH Khoa học Xã hội & Nhân văn, ĐH Bách khoa, ĐH Công nghệ Thông tin, mỗi nơi có chú thích tên, rồi dừng trước cổng KHTN Cơ sở 2 và tải `Scene_Campus` sau khoảng 7 giây.

#### Scenario: Về Xóm trọ

- **WHEN** người chơi lên VinBus 08 ở cổng trường để về trọ
- **THEN** cảnh xe buýt đi qua các địa điểm theo thứ tự ngược lại, dừng trước dãy nhà trọ rồi tải `Scene_DormStreet`.

#### Scenario: Bỏ qua cảnh xe buýt

- **WHEN** người chơi nhấn Space, Enter, Esc hoặc click trong lúc cảnh đang chạy
- **THEN** cảnh tắt trong khoảng một phần tư giây, cảnh đích được tải đúng một lần và điều khiển trở lại bình thường.

#### Scenario: Thoát game giữa cảnh xe buýt

- **WHEN** người chơi đóng game trong lúc cảnh xe buýt đang chạy rồi mở lại và chọn Tiếp tục
- **THEN** ô lưu đã ghi điểm đến của chuyến xe nên người chơi xuất hiện ở cảnh đích, không bị trừ vé lần nữa.

### Requirement: Trạm VinBus 08 hướng vào trường

Trạm VinBus 08 ở cổng KHTN SHALL đặt trên vỉa hè phía bên kia đường so với cổng, mặt trạm hướng vào trường, và xe buýt SHALL đậu ở làn giữa trạm và cổng.

#### Scenario: Nhìn trạm ở cổng trường

- **WHEN** người chơi đi ra khu đường trước cổng trường
- **THEN** thấy trạm VinBus 08 ở vỉa hè phía dưới đường với phần lưng trạm (vách kính, bảng tuyến) quay về phía người xem, xe buýt đậu trên làn sát trạm giữa trạm và cổng, và vẫn tương tác được với trạm để lên xe.
