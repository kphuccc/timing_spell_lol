# TimingSpell

Overlay nhỏ gọn, nền trong suốt dành cho Windows giúp theo dõi thời gian hồi chiêu phép bổ trợ (Summoner Spells) trong game **Liên Minh Huyền Thoại (LoL)**.

---

## Tính năng chính

- **Bảng 5 hàng × 3 cột gọn nhẹ:** 5 vị trí `T` (Top), `R` (Rừng), `M` (Mid), `A` (AD), `S` (SP) với icon **Kiệt sức** (`4:00`) và **Tốc biến** (`5:00`).
- **Thao tác nhanh:**
  - Click vào icon để bắt đầu đếm ngược.
  - Khi đang đếm: bấm **`-`** / **`+`** để giảm hoặc tăng **15 giây**; bấm vào số `m:ss` để hủy ngay về icon; hết giờ tự động hồi về icon.
  - Số tự đổi sang màu **đỏ** khi còn dưới **30 giây**.
- **Nền trong suốt & bấm xuyên qua:** không có nền tối che bản đồ; mọi vùng không cần tương tác (`T R M A S`, khoảng trống quanh icon) đều **bấm xuyên qua** thẳng xuống game.
- **Không cướp focus game:** click đếm giờ không làm alt-tab hay mất điều khiển khỏi LoL.
- **Di chuyển, phóng to/thu nhỏ & khóa vị trí:**
  - Kéo thanh `:: SPELL` để di chuyển, kéo góc dưới bên phải để thu nhỏ/phóng to (`0.45×` – `2.5×`).
  - Bấm biểu tượng **ổ khóa** để cố định vị trí và kích thước; vị trí & kích thước được tự động lưu vào `overlay-settings.json`.

---

## Cách cài đặt & chạy

### Dành cho người dùng phổ thông (Chạy ngay)
1. Tải file **`TimingSpell.zip`** trong mục **Releases**.
2. Chuột phải vào file `.zip` chọn **Extract All...** (Giải nén).
3. Mở file **`TimingSpell.exe`** vừa giải nén để dùng ngay — **không cần cài đặt thêm .NET hay bất kỳ môi trường nào**.
   > **Lưu ý nhỏ:** Lần đầu mở, nếu Windows SmartScreen hiện bảng xanh cảnh báo vì file chưa ký số, bạn bấm **More info** → **Run anyway** để chạy.

### Dành cho lập trình viên (Tự build từ mã nguồn)
Yêu cầu máy đã cài **.NET 9 SDK** trên Windows.

```powershell
# Chạy unit tests
dotnet test TimingSpell.sln -c Release

# Xuất ra 1 file TimingSpell.exe độc lập (Self-Contained, chạy trên mọi máy Windows 10/11 64-bit)
dotnet publish src/TimingSpell/TimingSpell.csproj -c Release -o publish
```

---

## Lưu ý khi chơi LoL

- Trong phần cài đặt **Video** của Liên Minh Huyền Thoại, hãy chọn chế độ hiển thị **Không viền (Borderless)** hoặc **Cửa sổ (Windowed)** để overlay luôn hiển thị nổi trên game.
- Ứng dụng hoạt động hoàn toàn độc lập như một đồng hồ bấm giờ thủ công, không can thiệp hay chỉnh sửa file/bộ nhớ game.
