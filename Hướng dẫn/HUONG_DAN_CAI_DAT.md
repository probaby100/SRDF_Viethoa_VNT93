# Việt Hóa Shadowrun: Dragonfall - Director's Cut (Bản Hoàn Chỉnh v1.0.3)

Bản Việt Hóa **hoàn chỉnh 100% toàn bộ chiến dịch Director's Cut** tích hợp sẵn **3 chế độ ngôn ngữ** (`TIẾNG VIỆT 100`, `TIẾNG VIỆT 50`, `ENGLISH`), **2 bộ phông chữ Tiếng Việt** (`Cyberpunk` & `Be Vietnam Pro`), hỗ trợ đầy đủ cả **nhân vật chính Nam & Nữ** (xưng hô tự động theo giới tính nhân vật), giao diện cài đặt ngay trong game, và **không ghi đè hay chỉnh sửa bất kỳ tệp gốc nào của game**.

## Quy mô & Độ phủ bản dịch (100%)

- **24.979 chuỗi văn bản gốc được Việt hóa trọn vẹn** qua 4 phiên bản song song (`vi100_m`, `vi100_f`, `vi50_m`, `vi50_f`):
  - **20.072 dòng hội thoại** trải dài toàn bộ **495 đoạn hội thoại** xuyên suốt chiến dịch Berlin 2054 (*Act 1 Harfeld Manor & Kreuzbasar, Act 2 các nhiệm vụ chính & nhiệm vụ niềm tin đồng đội Eiger/Dietrich/Glory/Blitz, Act 3 APEX/Vauclair/Feuerschwinge & toàn bộ các nhánh kết thúc*).
  - **4.639 chuỗi giao diện, bảng chọn độ khó, hộp thoại hướng dẫn, HUD chiến đấu, vật phẩm, vũ khí, phép thuật, cấy ghép, kỹ năng, mẹo chơi & trang kết truyện**.
  - **207 nhãn giao diện gắn cứng** trên các màn hình chính, phân bổ Nghiệp lực/Karma, tạo nhân vật & trang bị.
  - **61 màn hình tải & biến hiển thị động** (chỉ dịch tại thời điểm hiển thị, bảo toàn tuyệt đối toàn bộ biến logic kịch bản).
- **2 bộ phông chữ Tiếng Việt chuẩn sắc nét, khóa thẳng đường chân chữ 0 px** (`Cyberpunk` & `Be Vietnam Pro`, `30` biến thể NGUI phủ đủ `100%` bảng ký tự Tiếng Việt).
- **28 ảnh hướng dẫn (`HelpScreen`)** độ phân giải gốc `1024×889`, Việt hóa riêng biệt cho **TIẾNG VIỆT 100** (`14` trang) và **TIẾNG VIỆT 50** (`14` trang).
- **Bộ tài liệu & kho thuật ngữ chuẩn 651 mục** đi kèm trong thư mục `Hướng dẫn/` (`Huong_dan_AI_dich.md`, `Thu_vien_thuat_ngu_AI.json`, `TRA_CUU_THUAT_NGU_SRDF.xlsx` và `Ma_Nguon_CSharp/`).

---

## 1. Hướng dẫn cài đặt (Windows)

1. Mở thư mục **`Thư mục Việt Hóa`** đi kèm trong gói này.
2. Sao chép **toàn bộ** các tệp và thư mục bên trong `Thư mục Việt Hóa` (`winhttp.dll`, `.doorstop_version`, `doorstop_config.ini`, và thư mục `ShadowrunDragonfallVietHoa`) dán trực tiếp vào **thư mục gốc cài game** — nơi chứa tệp `Dragonfall.exe` (ví dụ: `D:\Shadowrun Dragonfall\`).
3. Khởi chạy game như bình thường.
4. Ở lần mở game đầu tiên, bảng chọn chế độ ngôn ngữ sẽ xuất hiện tại Menu chính để bạn chọn `TIẾNG VIỆT 100`, `TIẾNG VIỆT 50`, hoặc `ENGLISH`.

## 2. Hướng dẫn cài đặt (Steam Deck / Linux Proton)

1. Chép toàn bộ nội dung trong **`Thư mục Việt Hóa`** vào thư mục gốc chứa `Dragonfall.exe` (giống bước cài trên Windows).
2. Trong Steam, nhấn chuột phải vào **Shadowrun: Dragonfall - Director's Cut** → **Properties** → **General** → **Launch Options** và thêm dòng:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
3. Khởi chạy game bình thường.

---

## 3. Phím tắt trong game

| Phím tắt | Chức năng |
| --- | --- |
| **`Ctrl + F10`** | Mở / đóng bảng cài đặt Việt Hóa (đổi chế độ `TIẾNG VIỆT 100` / `TIẾNG VIỆT 50` / `ENGLISH`, đổi phông `Cyberpunk` / `Be Vietnam Pro`, bật/tắt dòng giới thiệu ở Menu chính). |
| **`Ctrl + F9`** | Chuyển nhanh giữa Tiếng Việt và Tiếng Anh bất cứ lúc nào (giữ nguyên phím `F9` gốc cho Quickload của game). |
| **`F11`** | Tải lại tệp dữ liệu `srdf_viethoa.sdvh` mà không cần thoát game. |

---

## 4. Giải thích 3 chế độ ngôn ngữ

- **TIẾNG VIỆT 100**: Việt hóa trọn vẹn 100% hội thoại, giao diện, trang bị, phép thuật và thuật ngữ sang Tiếng Việt hiện đại tự nhiên (giữ trọn không khí Berlin 2054 và chia xưng hô chuẩn cho nhân vật chính Nam & Nữ).
- **TIẾNG VIỆT 50**: Việt hóa tự nhiên toàn bộ hội thoại và mô tả (chuẩn Nam & Nữ), giữ nguyên các thuật ngữ gameplay/cyberpunk/phe phái/địa danh đặc trưng bằng Tiếng Anh (*Shadowrunner, Decker, Rigger, Street Samurai, Cyberware, Matrix, Karma, Nuyen, Flux State, Kreuzbasar...*).
- **ENGLISH**: Trả về nguyên bản Tiếng Anh gốc của game ngay lập tức.

---

## 5. Gỡ cài đặt

Chỉ cần xóa 4 mục sau trong thư mục gốc cài game (nơi chứa `Dragonfall.exe`):
- `winhttp.dll`
- `.doorstop_version`
- `doorstop_config.ini`
- Thư mục `ShadowrunDragonfallVietHoa`

Tệp gốc của game hoàn toàn không bị thay đổi.

---

## 6. Ghi công & Giấy phép nguồn mở

- **Bản Việt Hóa**: Thực hiện bởi **VNT93**.
- **UnityDoorstop v4.6.0 (x86)**: CC0 1.0 Universal (NeighTools/UnityDoorstop).
- **HarmonyX 2.9 / MonoMod / Mono.Cecil**: MIT License (BepInEx / HarmonyX).
- **Phông chữ Tiếng Việt**:
  - Bộ **Cyberpunk** (Chakra Petch + Barlow): SIL Open Font License 1.1.
  - Bộ **Be Vietnam Pro**: SIL Open Font License 1.1.
