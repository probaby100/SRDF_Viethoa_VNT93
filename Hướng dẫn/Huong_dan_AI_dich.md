# HƯỚNG DẪN DỊCH THUẬT & BIÊN TẬP — *SHADOWRUN: DRAGONFALL - DIRECTOR'S CUT*

> **Kiến trúc 3 tầng chuẩn mực:**
> - **Tầng 1 (Lõi phổ quát):** `Kinh nghiệm dịch thuật/CLAUDE.md` và `01`–`04` (UTF-8 NFC, bỏ dấu kiểu mới `hóa/thủy/tòa/khóa`, nhịp nói `~1.05×–1.13×`, chống calque dịch máy, UI xưng `bạn`).
> - **Tầng 2 (Hồ sơ vũ trụ):** [`profiles/shadowrun_sixth_world.md`](file:///C:/Users/tuyen/OneDrive/Desktop/Kinh%20nghi%E1%BB%87m%20d%E1%BB%8Bch%20thu%E1%BA%ADt/profiles/shadowrun_sixth_world.md) (*Cân bằng Cyberpunk–Berlin 2054*, cách ly hoàn toàn với *Disco Elysium*, *BG3*, *DOS2*, *PoE*, *PST:EE*, *Warhammer 40K*).
> - **Tầng 3 (Tài liệu này & Kho thuật ngữ):** Quy chuẩn trực tiếp cho dự án Việt hóa *Shadowrun: Dragonfall - Director's Cut*, đi kèm [`THU_VIEN_THUAT_NGU.json`](./THU_VIEN_THUAT_NGU.json) và [`TRA_CUU_THUAT_NGU_SRDF.xlsx`](./TRA_CUU_THUAT_NGU_SRDF.xlsx).

---

## 1. Kiến Trúc Song Bản × Song Giới Tính (4 Cột Dữ Liệu)

Hệ thống Việt hóa *Shadowrun: Dragonfall - Director's Cut* hỗ trợ chuyển đổi trực tiếp giữa **3 chế độ ngôn ngữ** (`TIẾNG VIỆT 100`, `TIẾNG VIỆT 50`, `ENGLISH`) và tự động phân nhánh theo giới tính nhân vật chính (`thisPlayer.thisGender`). Vì vậy mọi dòng hội thoại được lưu theo **4 cột**:

| Cột dữ liệu | Phiên bản | Giới tính PC | Quy tắc biên tập cốt lõi |
| :--- | :--- | :--- | :--- |
| **`vi100_m`** | `Bản 100` (Việt hóa 100%) | **Nam** | Việt hóa toàn diện công nghệ, phép thuật, nghề, chỉ số, tiếng lóng; giữ hương vị Berlin Đức (*Kiez, Herr/Frau, Scheiße, Polizei, KSK*) + `¥`; **`0` chú thích `(English)`**; chia đại từ/xưng hô chuẩn cho PC Nam. |
| **`vi100_f`** | `Bản 100` (Việt hóa 100%) | **Nữ** | Giống `vi100_m`, nhưng chia đại từ/xưng hô và mọi biến giới tính chuẩn cho PC Nữ (không viết gượng `anh/chị` hay `ông/bà`). |
| **`vi50_m`** | `Bản 50` (Giữ thuật ngữ gốc) | **Nam** | Giữ tiếng Anh cho thuật ngữ gameplay/cyberpunk/ma thuật/phe phái/địa danh/vật phẩm/lớp nhân vật đích thực với **`0` lặp nghĩa song ngữ**; Việt hóa toàn bộ lời thoại, từ đời thường và tiếng lóng Shadowrun; chuẩn PC Nam. |
| **`vi50_f`** | `Bản 50` (Giữ thuật ngữ gốc) | **Nữ** | Giống `vi50_m`, chia đại từ/xưng hô chuẩn cho PC Nữ. |

- **UI thuần túy** (menu, tạo nhân vật, bảng Nghiệp lực/Karma, tooltip kỹ năng/vật phẩm/cấy ghép, mục tiêu nhiệm vụ, màn hình tải, slide trợ giúp) chỉ có 2 bản `vi100` / `vi50` và **luôn xưng `bạn`** (`0` `"ngươi"`).
- **Tuyệt đối không** đưa các nhãn kỹ thuật nạp bộ nhớ hay từ viết tắt kỹ thuật nội bộ vào tên thư mục, tiêu đề menu, thông báo hay tài liệu hướng dẫn người dùng.

---

## 2. Quy Tắc Kỹ Thuật Sống Còn Của Engine Shadowrun (Unity 4.3.4f1)

Mọi dịch giả và kiểm định viên bắt buộc thuộc lòng **6 quy tắc kỹ thuật sau** để tránh lỗi hiển thị hoặc hỏng logic nhiệm vụ trong game:

### 2.1. Định Dạng Khóa Hội Thoại
- Lời NPC / Người dẫn chuyện (GM): `convo|<convoId>|n<nodeIndex>`
- Lựa chọn trả lời của người chơi (PC): `convo|<convoId>|n<nodeIndex>|b<branchIndex>`
- **Cấm dùng `link.idRef.id`** làm khóa vì không duy nhất trên toàn cục.

### 2.2. Thẻ `{{GM}}...{{/GM}}` và `{{CC}}...{{/CC}}` — CẤM BỌC `[ ]` THỦ CÔNG
- Engine chạy cơ chế **`AutoGMBrackets`** tự động bọc cặp ngoặc vuông `[...]` quanh nội dung trong `{{GM}}...{{/GM}}` khi hiển thị.
  - ❌ `[{{GM}}Monika nháy mắt với bạn.{{/GM}}]` hoặc `{{GM}}[Monika nháy mắt với bạn.]{{/GM}}` → hiển thị sai thành `[[Monika nháy mắt với bạn.]]`.
  - ✅ `{{GM}}Monika nháy mắt với bạn.{{/GM}}`
- Giữ nguyên tuyệt đối mọi thẻ `{{CC}}...{{/CC}}` (kiểm tra chỉ số/kỹ năng/ứng xử xã hội trong hội thoại) và giữ nguyên số cặp thẻ mở/đóng khớp 100% nguyên tác (lưu ý một vài nút gốc trong dữ liệu game có lệch 1 thẻ hiếm hoi — giữ đúng cân bằng thẻ hợp lệ).

### 2.3. Bộ Lọc `Utilities.HideSymbols` — Quy Chuẩn Dấu Câu
- Engine xử lý một số chuỗi qua `Utilities.HideSymbols`, tự chuyển **`—` / `–` → `-`** và **`…` → `...`**.
- **Quy định dự án:** Trong toàn bộ bản dịch hội thoại và chuỗi UI, dùng dấu nối ASCII **` - `** và ba chấm **`...`** (không dùng `—`, `–`, `…`). Dùng ngoặc kép thẳng **`"..."`**, cấm `« »`. Đặt dấu câu logic ngoài ngoặc đơn (`'.` / `',`).
- **Chuẩn UTF-8 NFC & bỏ dấu kiểu mới:** Luôn dùng **`hóa`, `thủy`, `tòa`, `khóa`, `hòa`, `xóa`, `túy`, `quý`**, không dùng kiểu cũ (`hoá, thuỷ, toà, khoá`).

### 2.4. Đảo Chiều Token Trong `ConversationLink.responseText` (QUAN TRỌNG)
Engine hoán đổi vai trò `s` (*speaker*) và `l` (*listener*) giữa lời thoại NPC và lựa chọn trả lời của người chơi:

| Ngữ cảnh chuỗi | `$(s.*)` chỉ ai? | `$(l.*)` chỉ ai? | Ví dụ thực tế |
| :--- | :--- | :--- | :--- |
| **`node.text`** (Lời NPC / GM) | **NPC** (người đang nói) | **PC** (người chơi) | `"So you're $(l.name)... the right $(l.man) for the job."` → `$(l.name)` & `$(l.man)` là **PC**. |
| **`ConversationLink.responseText`** (Lời đáp của PC) | **PC** (người chơi!) | **NPC** (người đang nghe!) | `"I'm the $(s.guy) you need."` → `$(s.guy)` là **PC**! Nếu thấy `$(l.name)` trong câu PC thì đó là tên **NPC**! |

*(Luôn đối chiếu trường `token_orientation` do bộ trích xuất gắn sẵn trước khi dịch!)*

### 2.5. Bảng Xử Lý Toàn Bộ Token Nội Suy (Kiểm Chứng Từ Protobuf `DragonfallExtended`)
Dữ liệu thực tế từ `534` tệp `.convo.bytes` có các nhóm token sau:

| Token gốc | Ý nghĩa runtime | Cách xử lý trong bản dịch `_m` (Nam) và `_f` (Nữ) |
| :--- | :--- | :--- |
| `$(l.name)` / `$(s.name)` | Tên nhân vật (PC hoặc NPC) | **GIỮ NGUYÊN 100%** ở cả 4 cột, đặt đúng vị trí ngữ pháp tiếng Việt. |
| `$(l.race)` / `$(s.race)` | Chủng tộc Á nhân (*Human/Elf/Dwarf/Ork/Troll*) | **GIỮ NGUYÊN 100%** (engine nội suy từ chuỗi chủng tộc đã Việt hóa qua `Strings.T`). |
| `$(l.he)` / `$(s.he)` | *he* / *she* | Thay trực tiếp bằng đại từ tiếng Việt tự nhiên theo giới tính: `_m` = `anh ta / hắn / gã / cậu ta / ông ta`; `_f` = `cô ta / chị ta / ả / cô ấy` (tùy thái độ người nói). |
| `$(l.him)` / `$(s.him)` | *him* / *her* | Thay tự nhiên theo cột `_m` / `_f` như trên (tuyệt đối không để sót token tiếng Anh thô giữa câu tiếng Việt). |
| `$(l.hisher)` / `$(l.his)` / `$(s.hisher)` | *his* / *her* | Thay bằng `của anh ta / của cô ta / của cậu ta / của hắn...` hoặc lược bỏ nếu tiếng Việt không cần sở hữu từ rườm rà. |
| `$(l.man)` / `$(s.man)` | *man* / *woman* | `_m`: `gã đàn ông / người đàn ông / tay / người`; `_f`: `người phụ nữ / cô nàng / nữ chiến binh / người` (tùy ngữ cảnh: *"the right $(l.man) for the job"* → `_m`: *"đúng người đàn ông phù hợp"* hoặc gọn *"đúng người chúng tôi cần"*, `_f`: *"đúng người phụ nữ phù hợp"* / *"đúng người chúng tôi cần"*). |
| `$(l.guy)` / `$(s.guy)` | *guy* / *gal* (hoặc *girl*) | `_m`: `tay / gã / anh chàng / thằng cha`; `_f`: `cô nàng / cô gái / ả`. |
| `$(l.sir)` / `$(l.honorific)` | *sir* / *ma'am* (hoặc *Mr.*/*Ms.*) | `_m`: `thưa ông / anh / ngài`; `_f`: `thưa bà / cô / chị` (khớp đúng bậc tôn trọng của NPC!). |
| `$(l.freund)` *(27 lần!)* | Tiếng Đức: *Freund* (Nam) / *Freundin* (Nữ) | **Giữ nguyên chất Berlin hoặc Việt hóa tự nhiên đúng giới tính:** có thể giữ `Freund` (`_m`) / `Freundin` (`_f`) với các nhân vật Đức điển hình như *Samuel Beckenbauer, Jan Goldschmidt, Zaak Flash*, hoặc dịch `ông bạn` (`_m`) / `cô bạn` (`_f`) khi nhịp thoại tiếng Việt mượt hơn — **luôn thống nhất theo giới tính `_m` ≠ `_f`**. |
| `$(scene.badfantasy)` / `$(scene.himher)` | Biến giới tính cục bộ theo cảnh | Nằm trong `DYNAMIC_VAR_ALLOWLIST` — dịch tự nhiên theo ngữ cảnh cảnh chứa biến (kiểm tra `dynamic_vars.json`). |
| `$(story.*)`, `$(scene.*)`, `$(global.*)`, `$(team.*)`, `$(player.*)` | Biến số liệu / ngày tháng / tiền quyên góp / độ khó kiểm tra | **GIỮ NGUYÊN 100%** tên biến (như `$(story.Global_Skillcheck_Easy)`, `$(story.Haven_Global_SamuelDonations)`, `$(scene.iBountyToCollect)`). |

### 2.6. Bảo Toàn Biến Logic (`DYNAMIC_VAR_ALLOWLIST` vs Denylist)
- Chỉ dịch các biến hiển thị trong `DYNAMIC_VAR_ALLOWLIST` (25 màn hình tải + 12 biến hiển thị UI/hội thoại đã xác minh).
- **Cấm tuyệt đối** dịch hoặc sửa các giá trị chuỗi dùng trong phép so sánh `Compare String` của trigger.

---

## 3. Phong Cách Cân Bằng Cyberpunk–Berlin 2054 & Ví Dụ Đối Chiếu

### 3.1. Bốn Quy Tắc Vàng Khi Viết Câu Tiếng Việt
1. **Nhịp thoại sắc gọn (`1.05×–1.13×` tiếng Anh):** Cắt sạch calque dịch máy (*"một cách lạnh lùng"* → *"lạnh băng"*; *"Thế còn việc... thì sao?"* → *"Còn vụ... thì sao?"*; *"Không thể... sao?"* → *"Sao không... đi?"*; bỏ *"của bạn"* thừa).
2. **Danh sách cấm phổ quát:** `0` `chết tiệt`, `0` `quái gì` / `cái quái` / `quái nào`, `0` từ kiếm hiệp (*tại hạ, các hạ, đa tạ, bằng hữu, thiên hạ, nhân thế, vạn vật, đại họa...*).
3. **Chính sách `vị` / `viên` (Thế Giới Thứ Sáu):**
   - **Cấm tuyệt đối** `viên` hành chính và `vị` kính ngữ trước sếp tập đoàn, *Mr. Johnson*, cảnh sát/*Polizei*/*Knight Errant*, tay đánh thuê ngầm, lính đánh thuê, bác sĩ, thương nhân, dân thường.
   - **Chỉ cho phép `vị`** trong 3 trường hợp: (a) mỉa mai châm biếm có chủ đích, (b) **Cổ Long** (*Lofwyr, Feuerschwinge, Kaltenstein, Nebelherr*), (c) **Tinh linh / Vật tổ (*Totem/Idol*) / Giáo phái** mang sắc thái tôn kính.
4. **Không tự kiểm duyệt, không chêm meme mạng:** Dịch thẳng tay tiếng chửi thề (*fuck, shit, asshole, son of a bitch, drek, frag, Scheiße*), lời phân biệt chủng tộc của *Humanis Policlub* (*trog, keeb, dandelion eater*), và không khí đen tối của Berlin 2054.

### 3.2. Ví Dụ Đối Chiếu Thực Tế (*Dịch Máy ❌ → Bản 100 ✅ → Bản 50 ✅*)

| Nguyên tác (EN) | Dịch máy ❌ | `Bản 100` ✅ | `Bản 50` ✅ |
| :--- | :--- | :--- | :--- |
| `Trying to get home in time for "Wyrm Talk," love?` *(Dietrich → Monika)* | *Đang cố về nhà kịp giờ cho "Wyrm Talk", tình yêu?* | *Vội về nhà cho kịp chương trình "Chuyện Rồng" à, cưng?* | *Vội về cho kịp "Wyrm Talk" à, cưng?* |
| `That's a big freaking vault, Liebchen.` *(Dietrich → Monika)* | *Đó là một cái hầm lớn chết tiệt, Liebchen.* | *Cửa hầm to tổ bố đấy, Liebchen.* | *Cửa hầm to tổ bố đấy, Liebchen.* |
| `A quick jaunt into the Matrix, a little digital hand-waving, and I'll have this door open.` *(Monika)* | *Một chuyến đi nhanh vào Ma Trận, một chút vẫy tay kỹ thuật số, và tôi sẽ mở cánh cửa này.* | *Lướt vào Ma Trận một loáng, vẩy tay gõ vài lệnh là cửa bật ngay thôi.* | *Lướt vào Matrix một loáng, vẩy tay gõ vài lệnh là cửa bật ngay thôi.* |
| `Never been a big fan of policlubs in general, let alone a bunch of swine like Humanis.` *(Blitz)* | *Chưa bao giờ là người hâm mộ lớn của các câu lạc bộ chính trị nói chung, chứ đừng nói đến một lũ lợn như Humanis.* | *Tôi vốn chẳng ưa gì đám hội chính trị, huống hồ lũ lợn Humanis.* | *Tôi vốn chẳng ưa gì đám policlub, huống hồ lũ lợn Humanis.* |
| `Those sons of bitches hit the wrong kiez.` *(Gunari)* | *Những tên khốn nạn đó đã đánh nhầm khu phố.* | *Lũ khốn đó đụng nhầm Kiez rồi.* | *Lũ khốn đó đụng nhầm Kiez rồi.* |
| `My organization is displeased with your performance in the AG Chemie Europa office.` *(Luca Duerr)* | *Tổ chức của tôi không hài lòng một cách sâu sắc với hiệu suất của bạn tại văn phòng AG Chemie Europa.* | *Tổ chức của tôi không hài lòng với cách làm việc của anh tại văn phòng AG Chemie Europa.* *(bản `_m`)* | *Tổ chức của tôi không hài lòng với cách làm việc của anh tại văn phòng AG Chemie Europa.* *(bản `_m`)* |
| `Behold, the dragonslayer.` *(Aljernon)* | *Hãy chiêm ngưỡng, vị kẻ giết rồng.* | *Kìa, kẻ đồ long đã tới.* | *Kìa, kẻ đồ long đã tới.* |
| `{{GM}}She smirks.{{/GM}}\n\nYou're a wiz decker, chummer. Null sweat.` | `[{{GM}}Cô ta cười khẩy một cách tự mãn.{{/GM}}]\n\nBạn là một decker phù thủy, chummer. Không mồ hôi.` | `{{GM}}Cô nhếch mép.{{/GM}}\n\nCậu đúng là tay Tin tặc Mạng cự phách đấy, chiến hữu. Khỏi lo.` | `{{GM}}Cô nhếch mép.{{/GM}}\n\nCậu đúng là tay Decker cự phách đấy, chiến hữu. Khỏi lo.` |

---

## 4. Kiểm Chứng Dữ Liệu Gốc Protobuf (Đính Chính Sai Lệch Wiki)

Mọi thông tin nhân vật dưới đây được đối chiếu trực tiếp từ tệp Protobuf gốc (`DragonfallExtended/data/chars/crew_lv1_*.ch_inst.bytes`, `story.story.bytes`, `534` tệp `.convo.bytes` và `33` tệp `.srt.bytes`) — **Protobuf luôn là chân lý tối hậu, thắng tuyệt đối mọi wiki bên ngoài**:

1. **Eiger (`Berlin:Story/TrollFemaleEiger`):** Nữ **Troll**, cựu lính đặc nhiệm **KSK** (*Kommando Spezialkräfte*), chuyên gia vũ khí/bắn tỉa (*"Highly-trained former Special Forces commando. Marksman with a sniper rifle."*). *(Đính chính: không phải người thường hay GSG-9.)*
2. **Glory (`Berlin:Story/HumanFemaleGlory`):** Nữ **Người**, Võ sĩ Đường phố vuốt thép kiêm Quân y chiến trường (*"Razor-clawed, close-combat street samurai and battlefield medic."*), lắp hai cánh tay cấy ghép cổ (*Antique Cyberarm*) và bơm Adrenaline; quá khứ từng bị cuốn vào giáo phái *The Adversary* của **Harrow** tại **Feuerstelle** (tên thật cũ gắn với bi kịch Marta). *(Đính chính: không phải thí nghiệm Renraku hay Physical Adept.)*
3. **Dietrich (`Berlin:Story/HumanMaleDietrich`):** Nam **Người** trung niên, cựu ca sĩ nhạc punk rock (ban nhạc *Messerkampf*) kiêm Shaman vô chính phủ theo Vật tổ **Dragonslayer Idol** (*"Middle-aged former punk rocker and shaman of the Dragonslayer icon."*); có cháu trai là **Alexander** dính líu trong nhiệm vụ *False Flag* (*Humanis*).
4. **Blitz (`Berlin:Story/HumanMaleBlitz`):** Nam **Người**, Tin tặc Mạng láu cá, mồm mép (*"Hotshot decker, full-time smartass."*), có quá khứ ở *Drogenkippe* với tình cũ **Emilie** và món nợ máu với trùm **Meat Grinder**.
5. **Monika Schäfer (`Seattle:Core/HumanFemale`):** Nữ **Người**, đội trưởng kiêm Tin tặc Mạng xuất sắc, chiến hữu cũ của PC (*"Team leader, badass decker, and one of the best runners in the Flux."*), tử nạn do Băng Đen của APEX trong phi vụ đột nhập **Harfeld Manor** đầu game.
6. **Panzerdrohne (`Berlin:Drone/DroneApex`):** Drone chiến đấu hạng nặng đời cũ lơ lửng bằng lớp giáp thép rỗ mặt của **APEX** (chỉ nhận được nếu thỏa thuận với APEX ở Act 3).
7. **Alice (`Haven-PostHotel_Alice`, `a3_RabbitHole_s1-Alice`):** Môi giới thông tin Ma Trận bí ẩn, lạnh lùng, liên lạc qua máy chơi game thùng cũ đặt ở sân ga *U-Bahn* bỏ hoang tại Kreuzbasar (hình đại diện nữ mặc vest xám than, son xanh lạnh trong văn phòng thám tử cổ điển), bán tung tích Dr. Vauclair với giá `¥50,000`. *(Đính chính: không phải trưởng khu chợ Kreuzbasar.)*
8. **Dante (`Haven-Global_Dante`, `Haven-a3_Dante`):** Chú chó già trung thành của Monika, sau biến đổi mang bản năng hung dữ/kỳ dị gần như chó địa ngục nhưng vẫn trung thành với PC.
9. **Lofwyr (`a3_Epilogue-Hans`):** Cổ Long Vàng, Chủ tịch *Saeder-Krupp*, đích thân xuất hiện trong hình hài nhân loại dưới bí danh **Hans Brackhaus** trên chuyến tàu *U-Bahn* vắng hướng về *Brandenburger Tor* ở đoạn kết.
10. **Cảnh báo nhân vật "Zia":** Rà soát toàn bộ `534/534` tệp `.convo.bytes` của `DragonfallExtended` xác nhận **`Zia` = `0` lần xuất hiện** (nhầm lẫn từ nguồn bên ngoài/tựa game khác). Thay vào đó, cư dân Kreuzbasar thực sự trong Protobuf bao gồm: **Paul Amsel, Altuğ Burakgazi, Kami, Samuel Beckenbauer, Dr. Ezkibel, Aljernon, Absinthe, Luca Duerr, Alice, Dante, Mogens, Gunari Mettbach, Jan Goldschmidt, Maliit Holyey, Schrotty Buchman, Lucky Strike, Aleksi Laine, Simmy, Zaak Flash, David, Seffi, Schockwellenreiter Informer**.

---

## 5. Ma Trận Xưng Hô 4 Chiều (`Người nói → Người nghe × Nam/Nữ × Thân thiện/Trung lập/Thù địch`)

> **Quy ước đọc bảng:** Cặp đại từ viết theo chiều **`[Người nói tự xưng] – [Gọi Người nghe]`** (ví dụ `tôi – cậu` nghĩa là NPC xưng `tôi`, gọi PC là `cậu`).
> **Quy tắc `HOSTILITY_FLIP`:** Tuyệt đối **không** tự ý nhảy sang cột *Thù địch (`mày – tao`)* nếu nút hội thoại chưa có cờ `HOSTILITY_FLIP` đã xác minh hoặc không phải cao trào lật mặt/truy sát thực sự! Các cảnh ở hub **Kreuzbasar** (`haven`, `a3_haven`) luôn giữ cột *Thân thiện / Trung lập* (ngoại lệ duy nhất: mạch *Dietrich nổi giận* nếu PC bỏ rơi ông trong nhiệm vụ cứu cháu trai, và thái độ gay gắt lạnh lùng ban đầu của *Eiger* dùng `tôi – cô/anh` mỉa mai chứ không xưng `tao – mày` vô cớ!).

### 5.1. Năm Đồng Đội Cốt Lõi + Panzerdrohne (`NPC → PC` và `PC → NPC`)

| Nhân vật (Protobuf Ground Truth) | Giọng | Thân thiện (`_m` / `_f`) | Trung lập (`_m` / `_f`) | Thù địch / `HOSTILITY_FLIP` (`_m` / `_f`) | Chiều `PC → NPC` | Đặc trưng thoại & Biệt danh bắt buộc |
| :--- | :---: | :--- | :--- | :--- | :--- | :--- |
| **Monika Schäfer**<br>*(HumanFemale — Đội trưởng / Decker, chiến hữu cũ)* | T2 | **Nam:** `tôi – cậu` / `mình – cậu`<br>**Nữ:** `tôi – cậu` / `mình – cậu` | **Nam:** `tôi – cậu`<br>**Nữ:** `tôi – cậu` | *(Không có — đồng minh ruột cho tới lúc tử nạn)* | `tôi – cậu` / `tôi – Monika` | Ấm áp, tinh nghịch, tin cậy tuyệt đối. Gọi PC là **`tay cừ`** / **`chiến hữu`** (*ace*) hoặc `$(l.name)`. Tuyệt đối không gọi PC là `ngài` hay `anh/chị` xa cách. |
| **Eiger**<br>*(TrollFemaleEiger — Cựu đặc nhiệm KSK, Bắn tỉa)* | T1–T3 | **Nam:** `tôi – anh` / `tôi – sếp`<br>**Nữ:** `tôi – cô` / `tôi – sếp` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(mỉa mai lạnh)* / `tao – mày` *(chỉ khi trở mặt cực độ)*<br>**Nữ:** `tôi – cô` *(mỉa mai lạnh)* / `tao – mày` *(chỉ khi trở mặt cực độ)* | `tôi – cô` / `tôi – Eiger` *(căng thẳng có thể gắt `tôi – cô` sắc lạnh)* | Kỷ luật quân đội, thẳng thắn, cục cằn. Đầu Act 1–2 cay cú vì cái chết của Monika, gọi mỉa **`"chỉ huy tài ba"`** (*fearless leader*). Sau nhiệm vụ *The Engineer* dần tôn trọng thực sự. |
| **Dietrich**<br>*(HumanMaleDietrich — Cựu rocker punk, Shaman Dragonslayer, trung niên)* | T1–T2 | **Nam:** `tôi – cậu` / `chú – cháu` *(tránh quá gia trưởng; ưu tiên **`tôi – cậu`** / **`tôi – sếp`**)*<br>**Nữ:** `tôi – cô` / `tôi – em` *(ưu tiên **`tôi – cô`** / **`tôi – sếp`** thân tình)* | **Nam:** `tôi – cậu` / `tôi – sếp`<br>**Nữ:** `tôi – cô` / `tôi – sếp` | **Nam:** `tôi – anh` *(lạnh băng cắt đứt)* → `tao – mày` *(bùng nổ mất cháu)*<br>**Nữ:** `tôi – cô` *(lạnh băng)* → `tao – mày` *(bùng nổ)* | `tôi – ông` / `tôi – chú` *(ưu tiên nhất quán **`tôi – ông`** kiểu đồng đội chênh tuổi thân mật)* | Ông chú punk Berlin ấm áp, hóm hỉnh, giàu nghĩa khí. Hay gọi PC là **`sếp`** (*boss*), **`nhóc`** (*kid* lúc bông đùa thân mật), gọi Monika là **`Liebchen`**. Khi bị bỏ rơi ở nhiệm vụ *Humanis* sẽ gầm lên cực gắt (giữ nguyên chửi thề). |
| **Glory**<br>*(HumanFemaleGlory — Võ sĩ Đường phố vuốt thép & Quân y)* | T3 | **Nam:** `tôi – anh` / `tôi – $(l.name)`<br>**Nữ:** `tôi – cô` / `tôi – $(l.name)` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(băng giá)* / `tao – mày` *(nếu phản bội tàn nhẫn ở Feuerstelle)*<br>**Nữ:** `tôi – cô` *(băng giá)* / `tao – mày` | `tôi – cô` / `tôi – Glory` | Cực kỳ kiệm lời, bình tĩnh, điềm đạm đến rợn người, chuyên môn y tế sắc bén. Không đùa cợt thừa; khi mở lòng sau *Feuerstelle* giọng mềm đi nhưng vẫn giữ cặp `tôi – anh / cô` trang trọng, chân thành. |
| **Blitz**<br>*(HumanMaleBlitz — Tin tặc Mạng láu cá)* | T1–T2 | **Nam:** `tôi – sếp` / `tôi – ông bạn`<br>**Nữ:** `tôi – sếp` / `tôi – cô bạn` | **Nam:** `tôi – sếp`<br>**Nữ:** `tôi – sếp` | **Nam:** `tôi – anh` *(cáu)* / `tao – mày` *(khi hoảng loạn bị bán đứng cho Meat Grinder)*<br>**Nữ:** `tôi – cô` / `tao – mày` | `tôi – cậu` / `tôi – anh bạn` *(ưu tiên nhất quán **`tôi – cậu`**)* | Nói liến thoắng, hay pha trò che giấu bất an, dùng cực nhiều tiếng lóng đường phố. Luôn gọi PC là **`sếp`** (*chief*). Gặp nguy hay tự trào (sợ *Meat Grinder* cắt ngón cái). |
| **Panzerdrohne**<br>*(DroneApex — Drone chiến đấu hạng nặng của APEX)* | — | *(Không thoại ngôn ngữ người — chỉ mô tả `{{GM}}` và tín hiệu hệ thống)* | *(Trung tính máy móc)* | *(Trung tính máy móc)* | Gọi là **`nó`** / **`con Panzerdrohne`** | Trong lời dẫn `{{GM}}` và thoại đồng đội: mô tả cảm giác nặng nề, cổ lỗ nhưng nguy hiểm, mắt cảm biến đơn dõi theo từng chuyển động. |

#### Ma Trận Xưng Hô Banter Giữa Các Đồng Đội Với Nhau (Khóa Cứng)

| Cặp giao tiếp | Chiều A → B | Chiều B → A | Ghi chú sắc thái |
| :--- | :--- | :--- | :--- |
| **Monika ↔ Dietrich** | `tôi – ông` / `tôi – Dietrich` | `tôi – cô` / gọi **`Liebchen`**, **`cưng`** (*love*) | Tình bạn gắn bó như chú–cháu / đồng đội lâu năm. |
| **Monika ↔ Eiger** | `tôi – cô` / `tôi – Eiger` | `tôi – cô` / `tôi – Monika` | Tôn trọng tuyệt đối đội trưởng dù hay tranh luận về kỷ luật. |
| **Monika ↔ Glory** | `tôi – cô` / `tôi – Glory` | `tôi – cô` / `tôi – Monika` | Điềm đạm, ăn ý chuyên nghiệp. |
| **Dietrich ↔ Blitz** | `tôi – cậu` / gọi **`nhóc`** (*kid*) | `tôi – ông` / `tôi – ông chú` | Ông chú kỳ cựu hay cà khịa gã decker trẻ măng mồm mép. |
| **Dietrich ↔ Eiger** | `tôi – cô` / `tôi – Eiger` | `tôi – ông` / `tôi – Dietrich` | Hay đấu khẩu giữa tinh thần vô chính phủ và kỷ luật quân đội, nhưng nể trọng nhau. |
| **Dietrich ↔ Glory** | `tôi – cô` / `tôi – Glory` | `tôi – ông` / `tôi – Dietrich` | Dietrich quan tâm nhẹ nhàng; Glory giữ chừng mực tôn trọng. |
| **Eiger ↔ Blitz** | `tôi – cậu` *(khinh khỉnh/nghiêm khắc)* | `tôi – cô` / `tôi – chị đại` *(khi nịnh)* | Eiger ghét thói ba hoa của Blitz; Blitz hơi rét uy lực của nữ Troll KSK. |
| **Eiger ↔ Glory** | `tôi – cô` | `tôi – cô` | Hai nữ chiến binh ít lời, tôn trọng sự lạnh lùng chuyên nghiệp của nhau. |
| **Glory ↔ Blitz** | `tôi – cậu` | `tôi – cô` | Glory thản nhiên trước trò đùa của Blitz; Blitz hơi rờn rợn đôi vuốt thép của Glory. |

---

### 5.2. Nhân Vật Cốt Lõi Tại Kreuzbasar (`haven` & `a3_haven`)

| Nhân vật (Protobuf Ground Truth) | Giọng | Thân thiện (`_m` / `_f`) | Trung lập (`_m` / `_f`) | Thù địch (`_m` / `_f`) | Chiều `PC → NPC` | Đặc trưng giọng văn & Xưng hô |
| :--- | :---: | :--- | :--- | :--- | :--- | :--- |
| **Paul Amsel**<br>*(Môi giới & Chủ nhà của đội — Đàn ông trung niên/lớn tuổi đeo kính gọng thép)* | T3 | **Nam:** `tôi – cậu` / `tôi – $(l.name)`<br>**Nữ:** `tôi – cô` / `tôi – $(l.name)` | **Nam:** `tôi – cậu`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(nghiêm nghị thất vọng)*<br>**Nữ:** `tôi – cô` *(nghiêm nghị)* | `tôi – ông` / `tôi – Herr Amsel` | Trầm tĩnh, chuẩn mực, điềm đạm kiểu quý ông cố vấn thế giới ngầm. Không bao giờ văng tục bừa bãi; đau đớn kìm nén trước cái chết của Monika. |
| **Luca Duerr**<br>*(Môi giới cấp cao của The Lodge)* | T3 | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(lạnh như băng, đe dọa ngầm)*<br>**Nữ:** `tôi – cô` *(lạnh băng)* | `tôi – anh` / `tôi – ông` *(ưu tiên **`tôi – anh`** ngang tầm thương vụ)* | Lịch thiệp sắc lẹm, chuyên nghiệp, coi mọi phi vụ là giao dịch quyền lực. Dùng giọng dụ dỗ khéo léo, khi bất mãn nói ngắn và lạnh. |
| **Alice**<br>*(Môi giới tin tình báo Ma Trận qua máy thùng U-Bahn)* | T3 | **Nam:** `tôi – anh` / gọi **`bạn hiền`** (*friend*)<br>**Nữ:** `tôi – cô` / gọi **`bạn hiền`** | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(cắt kết nối lạnh lùng)*<br>**Nữ:** `tôi – cô` | `tôi – cô` / `tôi – Alice` | Phảng phất chất phim trinh thám noir cổ điển, lạnh lùng, tính toán từng đồng Tân Yên, nhưng có chữ tín (*"a deal's a deal"*) và cảnh báo chân thành khi bị APEX truy vết. |
| **Dante**<br>*(Chú chó cũ của Monika)* | T2 (GM) | *(Không thoại — chỉ lời dẫn `{{GM}}`)* | *(Trung tính — gọi là **`nó`**)* | *(Không thù địch với PC)* | Gọi **`Dante`** / **`mày`** *(âu yếm)* hoặc **`cậu nhóc`** | Giữ sắc thái cảm động, thông minh, trung thành với Monika và PC. |
| **Dr. Ezkibel**<br>*(Bác sĩ phẫu thuật cấy ghép phòng khám Triage)* | T2–T3 | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(cắt hợp đồng phũ phàng)*<br>**Nữ:** `tôi – cô` | `tôi – bác sĩ` / `tôi – ông` | Thực dụng, mê mẫu thí nghiệm cấy ghép, hơi tham lam nhưng sòng phẳng (*"No hard feelings - it's just business."*). **Cấm gọi là `vị bác sĩ`.** |
| **Aljernon (Half-Dream)**<br>*(Pháp sư / Chủ tiệm bùa chú huyền bí)* | T4 | **Nam:** `tôi – anh` *(giao tiếp thường)*; chuyển giọng huyền ngôn gọi **`kẻ đồ long`** / **`$(l.race)`** khi tiên tri về Cổ Long<br>**Nữ:** `tôi – cô` *(giao tiếp thường)*; chuyển giọng huyền ngôn như trên | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(xa cách, cảnh cáo)*<br>**Nữ:** `tôi – cô` | `tôi – ông` / `tôi – Aljernon` | Ngữ điệu siêu thực, đôi lúc tự gọi mình ngôi thứ ba (*Aljernon Half-Dream*), nhìn xuyên thời gian. **Được phép dùng `vị` khi nhắc tới Cổ Long & Vật tổ.** |
| **Absinthe**<br>*(Nữ Tiên trẻ mắt xanh lục bán hàng tại tiệm Aljernon)* | T4 | **Nam:** `tôi – anh` *(giữ nét mộng mị xa xăm)*<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – cô` | Mơ màng, nhẹ bẫng, thôi miên kỳ ảo như trôi giữa biển ấm. |
| **Altuğ Burakgazi**<br>*(Chủ quán cà phê gốc Thổ – Đức, sau làm Môi giới)* | T2 | **Nam:** `tôi – ngài` *(hoa mỹ bông đùa: **"Bậc Thầy Hỗn Loạn"**, **"efendim"**)* / `tôi – anh`<br>**Nữ:** `tôi – phu nhân` / `tôi – cô` *(**"Nữ Hoàng Hỗn Loạn"**, **"efendim"**)* | **Nam:** `tôi – anh` / `efendim`<br>**Nữ:** `tôi – cô` / `efendim` | **Nam:** `tôi – anh` *(châm biếm cay độc)*<br>**Nữ:** `tôi – cô` | `tôi – ông` / `tôi – Altuğ` | Cực kỳ hoa mỹ, kịch tính, khéo léo thương trường, luôn giữ **`efendim`** và **`Herr`** đúng gốc Thổ – Đức. Đấu khẩu cực duyên với Jan Goldschmidt. |
| **Kami**<br>*(Nữ pha chế kiêm tai mắt thu thập tin đồn cho Altuğ)* | T1–T2 | **Nam:** `tôi – anh` / `tôi – bồ`<br>**Nữ:** `tôi – cô` / `tôi – bồ` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(sắc sảo)*<br>**Nữ:** `tôi – cô` | `tôi – cô` / `tôi – Kami` | Nhanh nhẹn, láu lỉnh, phong thái bụi bặm tự tin (vờ chạm vành mũ chào). |
| **Samuel Beckenbauer**<br>*(Người đứng đầu khu tạm trú cứu trợ Kreuzbasar)* | T2–T3 | **Nam:** `tôi – cậu` / `tôi – anh` + **`Freund`**<br>**Nữ:** `tôi – cô` + **`Freundin`** | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(đau lòng, trách móc)*<br>**Nữ:** `tôi – cô` | `tôi – ông` / `tôi – Samuel` | Nhân hậu, tận tụy, mang nặng nỗi lo cho người tị nạn và tình nguyện viên (Silke). Hay dùng `$(l.freund)` (`Freund` ở `_m` / `Freundin` ở `_f`). |
| **Mogens**<br>*(Ông Johnson lịch lãm ngồi quán cà phê)* | T3 | **Nam:** `tôi – anh` / gọi **`bạn hiền`** (*friend*)<br>**Nữ:** `tôi – cô` / gọi **`bạn hiền`** | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(cảnh cáo lạnh)*<br>**Nữ:** `tôi – cô` | `tôi – ông` / `tôi – anh` *(chốt **`tôi – ông`**)* | Bóng bẩy, kín kẽ, luôn nhắc *"quy tắc của ông chủ tôi"*. |
| **Gunari Mettbach**<br>*(Chủ tiệm súng kỳ cựu Kreuzbasar)* | T1 | **Nam:** `tôi – cậu` / `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – ông` | Thẳng tính, cộc cằn, máu lửa bảo vệ Kiez (mất cháu gái trong cuộc tập kích Act 3 — giữ nguyên giọng thề báo thù gay gắt). |
| **Jan Goldschmidt**<br>*(Khách quen vạm vỡ, giọng ồm ồm tại quán Altuğ)* | T2 | **Nam:** `tôi – anh bạn` / **`Freund`**<br>**Nữ:** `tôi – cô bạn` / **`Freundin`** | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – ông` | Hào sảng, cười vang sảng khoái, thích trêu chọc Altuğ. |
| **Maliit Holyey**<br>*(Nữ Người Lùn cựu tay đánh thuê ngầm, chủ tiệm Data Haven)* | T2–T3 | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – bà` / `tôi – cô` *(chốt **`tôi – cô`**)* | Gọn gàng, thực tế, nói năng dứt khoát kiểu dân chuyên công nghệ đã giải nghệ nhưng vẫn đủ bản lĩnh cầm súng bảo vệ khu phố. |
| **Schrotty Buchman**<br>*(Ông lão thợ phế liệu & linh kiện drone)* | T1–T2 | **Nam:** `lão – cậu` / `tôi – cậu`<br>**Nữ:** `lão – cô` / `tôi – cô` *(ưu tiên **`tôi – cậu / cô`**)* | **Nam:** `tôi – cậu`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – ông` / `tôi – lão` *(chốt **`tôi – ông`**)* | Cộc lốc mà tốt bụng, lấm lem dầu mỡ, đôi lúc chêm tiếng Đức (*vielleicht*). |
| **Lucky Strike**<br>*(Nữ lính đánh thuê xăm mạch phát sáng ở quán)* | T1–T2 | **Nam:** `tôi – anh` / gọi **`nhà vô địch`** (*champ*)<br>**Nữ:** `tôi – cô` / gọi **`nhà vô địch`** | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – cô` | Ngầu, bất cần, điếu thuốc trên môi, thái độ ngang hàng dân đánh thuê. |
| **Aleksi Laine**<br>*(Ông lão Troll cựu binh đi nạng & chân giả đời cũ)* | T2 | **Nam:** `tôi – cậu` *(kiểu lão làng)*<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – cậu`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – ông` | Mệt mỏi, từng trải, tự giễu mình là *"đống sắt vụn cũ kỹ đang rỉ sét"*. |
| **Simmy**<br>*(Cô gái trẻ nghiện chip BTL)* | T2 | **Nam:** `em – anh` / `tôi – anh`<br>**Nữ:** `em – chị` / `tôi – cô` *(chốt **`tôi – anh / cô`** bơ phờ)* | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – cô` / `tôi – em` *(chốt **`tôi – cô`**)* | Mê sảng, rời rạc, kẹt giữa đời thực và ảo giác *Maria / Mẹ Bề Trên*. |
| **Zaak Flash**<br>*(Pháp sư đường phố hay lo âu)* | T1–T2 | **Nam:** `tôi – anh bạn` / **`Freund`**<br>**Nữ:** `tôi – cô bạn` / **`Freundin`** | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – anh` / `tôi – cậu` *(chốt **`tôi – cậu`**)* | Hay giật mình, nói nhiều, hay khoe mẽ hơi ngố về phép thuật của mình. |
| **David**<br>*(Cậu bé đường phố tuổi thiếu niên ở Kreuzbasar)* | T1–T2 | **Nam:** `cháu – chú` / `em – anh` *(chốt **`em – anh`** vì PC trẻ linh hoạt)*<br>**Nữ:** `em – chị` | **Nam:** `em – anh`<br>**Nữ:** `em – chị` | *(Không có)* | `tôi – nhóc` / `anh – em` (`_m`), `chị – em` (`_f`) *(chốt **`tôi – nhóc`** trung lập dễ khớp)* | Ngây thơ pha chai sạn của trẻ đường phố; rất quý Monika. |
| **Seffi**<br>*(Dân đường phố Kreuzbasar)* | T1 | **Nam:** `tôi – bồ` / `tôi – anh`<br>**Nữ:** `tôi – bồ` / `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | *(Không có)* | `tôi – cậu` / `tôi – cô` | Suồng sã, ngắn gọn kiểu *"Hoi, có chuyện gì mới không?"*. |
| **Schockwellenreiter Informer**<br>*(Giọng bẻ tiếng qua bốt điện thoại công cộng)* | T3 | *(Vô nhân xưng / `chúng tôi – anh` [Nam], `chúng tôi – cô` [Nữ])* | `chúng tôi – anh` (`_m`) / `chúng tôi – cô` (`_f`) | *(Cắt đường dây)* | `tôi – các người` | Đều đều, giấu danh tính, khẩu hiệu *"TỰ DO. BÌNH ĐẲNG. THÔNG TIN."* |

---

### 5.3. Phản Diện, Thế Lực Lớn & Nhân Vật Chiến Dịch Chính

| Nhân vật (Protobuf Ground Truth) | Giọng | Thân thiện / Xã giao (`_m` / `_f`) | Trung lập (`_m` / `_f`) | Thù địch / `HOSTILITY_FLIP` (`_m` / `_f`) | Chiều `PC → NPC` | Đặc trưng giọng văn & Xưng hô |
| :--- | :---: | :--- | :--- | :--- | :--- | :--- |
| **Lofwyr / Hans Brackhaus**<br>*(Cổ Long Vàng, CEO Saeder-Krupp trong lốt quý ông vest Ý trên tàu U-Bahn)* | T3–T4 | **Nam:** `tôi – anh` *(lịch thiệp như nhung nhưng áp lực ngầm)*<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(đe dọa điềm đạm rợn gáy — KHÔNG bao giờ hạ cấp xuống `tao – mày`!)*<br>**Nữ:** `tôi – cô` | `tôi – ông` / `tôi – ngài` *(khi PC thận trọng kính nể)* | Nhấm nháp từng âm tiết chậm rãi, sang trọng, sắc lẹm, ẩn uy áp sinh vật quyền năng nhất địa cầu. **Cấm để Lofwyr chửi tục hay mất phong thái quý tộc.** |
| **Feuerschwinge (Firewing)**<br>*(Cổ Long bị giam cầm trong thân xác người gầy guộc dưới Harfeld Manor)* | T4 | **Nam:** `ta – ngươi` *(đau đớn, cầu xin, rồi biết ơn cổ xưa)*<br>**Nữ:** `ta – ngươi` | **Nam:** `ta – ngươi` / gọi **`$(l.race)`**<br>**Nữ:** `ta – ngươi` / gọi **`$(l.race)`** | **Nam:** `ta – ngươi` *(gầm thét cuồng nộ của Cổ Long)*<br>**Nữ:** `ta – ngươi` | `tôi – bà` / `tôi – ngươi` *(thương cảm dùng **`tôi – bà`** hoặc **`tôi – Feuerschwinge`**; đối đầu dùng **`tôi – ngươi`**)* | Lúc đầu đứt quãng, khản đặc như ổ khóa gỉ sét (*"Cứu... làm ơn... thả ta ra..."*), khi hồi phục ký ức lại trào dâng ngôn ngữ huyền bí, bi tráng, vừa đau thương vừa kinh hoàng. |
| **APEX**<br>*(Trí tuệ Nhân tạo đào thoát của Saeder-Krupp)* | T3–T4 | **Khi giả Monika:** `tôi – cậu` / gọi **`tay cừ`** (*ace*)<br>**Bản chất thật (thương lượng):** `tôi – anh` (`_m`) / `tôi – cô` (`_f`) | `tôi – anh` (`_m`)<br>`tôi – cô` (`_f`) | `ta – ngươi` / `ta – các ngươi` *(lạnh băng, tuyệt đối vô cảm khi đe dọa/lật mặt)* | `tôi – ngươi` / `tôi – mi` *(hoặc `tôi – APEX`)* | Tương phản cực mạnh giữa vẻ ngọt ngào giả tạo đội lốt Monika và sự lạnh lùng tính toán tuyệt đối của một thực thể số siêu việt. |
| **Dr. Adrian Vauclair**<br>*(Nhà khoa học già nghiện thuốc lá, cha đẻ Dragonfall & Panacea)* | T3 | **Nam:** `tôi – anh` *(trầm lắng, hối hận khi nhận ra sai lầm)*<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(gắt gỏng, khinh miệt trí tuệ)* / `tao – mày` *(chỉ khi vỡ trận)*<br>**Nữ:** `tôi – cô` | `tôi – ông` / `tôi – Tiến sĩ` | Già nua, kiệt quệ, kiêu ngạo kiểu trí thức cuồng tín rồi sụp đổ khi nhận ra công thức *Panacea* sẽ diệt vong cả loài người. |
| **Audran**<br>*(Chỉ huy lính đánh thuê Ork sẹo chằng chịt, cánh tay phải của Vauclair)* | T1 | *(Không có — địch thủ xuyên suốt)* | **Nam:** `tao – mày` / `tôi – anh` *(khinh khỉnh)*<br>**Nữ:** `tao – mày` / `tôi – cô` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – ngươi` / `tao – mày` *(trong đối đầu sinh tử)* | Cứng đầu, cuồng tín vào lý tưởng lật đổ rồng và tập đoàn, chửi thẳng mặt không nể nang ngay cả khi hấp hối. |
| **Maxim**<br>*(Thủ lĩnh buôn lậu Tiên dính líu Humanis — False Flag)* | T1–T2 | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – anh` → `tao – mày` *(khi giao chiến)* | Lươn lẹo, tính toán kiểu dân buôn lậu thế giới ngầm. |
| **The Company Man**<br>*(Đặc vụ Tiên gốc Á cấy ghép cơ bắp của Herr Fuchs — Loose Ends)* | T3 | *(Không có — chỉ lạnh lùng trên cơ)* | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(khinh miệt lạnh tanh)* → `tao – mày` *(khi nổ súng)*<br>**Nữ:** `tôi – cô` → `tao – mày` | `tôi – anh` / `tôi – gã` → `tao – mày` *(nếu trở mặt cứu Enstad)* | Kiêu ngạo, đe dọa lịch sự đầy sát khí (*"Nếu anh còn chút liêm sỉ nghề nghiệp nào..."*). **Cấm gọi là `vị đại diện`.** |
| **Frau Müller**<br>*(Quản lý cấp cao Aztechnology gốc Aztlaner — Bloodline)* | T3 | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(sắc lạnh tập đoàn)*<br>**Nữ:** `tôi – cô` | `tôi – bà` / `tôi – Frau Müller` | Sang trọng, kìm nén tuyệt vọng bên dưới lớp vỏ quý bà tập đoàn chuẩn mực. |
| **Harrow**<br>*(Thủ lĩnh giáo phái The Adversary tại Feuerstelle — Glory's Mission)* | T3–T4 | *(Vờ quyến rũ/từ ái rợn người: `ta – ngươi` hoặc `tôi – anh/cô`)* | **Nam:** `ta – ngươi` / `tôi – anh`<br>**Nữ:** `ta – ngươi` / `tôi – cô` | **Nam:** `ta – ngươi`<br>**Nữ:** `ta – ngươi` | `tôi – ngươi` / `tao – mày` | Đẹp trai ma mị, thao túng tâm lý tinh vi, tàn độc bệnh hoạn — gọi Glory bằng giọng sở hữu trịch thượng. |
| **Meat Grinder**<br>*(Trùm băng đảng truy nợ Blitz — Settling Debts)* | T1 | *(Không có)* | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – ông` / `tao – mày` *(khi cứng rắn)* | Thô bạo, hăm dọa cắt ngón tay, đậm chất xã hội đen Berlin. |
| **Emilie**<br>*(Tình cũ tài năng của Blitz — Settling Debts)* | T2–T3 | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tôi – anh` *(sắc lạnh)*<br>**Nữ:** `tôi – cô` | `tôi – cô` | Sắc sảo, độc lập, lọc lõi (dân chơi hai mang giữa S-K và Schockwellenreiter). |
| **The Engineer**<br>*(Cựu đồng đội KSK của Eiger theo giáo phái Winternight)* | T1–T3 | *(Không có)* | **Nam:** `tôi – anh` / `tao – mày`<br>**Nữ:** `tôi – cô` / `tao – mày` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – ngươi` / `tao – mày` | Lạnh lẽo, cuồng tín tận thế, ngoan cố ngay cả khi bị tra khảo. |
| **Stahl**<br>*(Thủ lĩnh Humanis Policlub Berlin — False Flag)* | T1–T3 | *(Chỉ xã giao giả tạo nếu PC là Người: `tôi – anh / cô`)* | **Nam:** `tôi – anh` *(nếu Người)* / `tao – mày` *(nếu Á nhân)*<br>**Nữ:** `tôi – cô` / `tao – mày` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – ông` / `tao – mày` | Kích động, phân biệt chủng tộc cực đoan, miệt thị thẳng thừng Ork/Troll/Elf/Dwarf. |
| **Enstad**<br>*(Kỹ sư Drone bị săn đuổi — Loose Ends)* | T1–T2 | **Nam:** `tôi – anh bạn` / `tôi – bồ`<br>**Nữ:** `tôi – cô bạn` / `tôi – bồ` | **Nam:** `tôi – anh`<br>**Nữ:** `tôi – cô` | **Nam:** `tao – mày`<br>**Nữ:** `tao – mày` | `tôi – anh` → `tao – mày` | Sợ hãi nhưng ranh ma, sẵn sàng mặc cả trả tiền lẫn thiết bị để giữ mạng. |

### 5.4. Quy Tắc Cho Các Nhóm NPC Phổ Thông & Lời Dẫn `{{GM}}`
- **Dân thường, thương nhân, bác sĩ, tình nguyện viên trung lập:** Khóa ổn định `tôi – anh` (`_m`) / `tôi – cô` (`_f`) (người già có thể gọi `cậu / cô`, trẻ em gọi `anh / chị`). Không bao giờ trượt sang `mày – tao` nếu không có `HOSTILITY_FLIP`.
- **Côn đồ băng đảng (*Schwarze Herzen*, *Drogenkippe*), *Humanis*, lính đánh thuê đối địch:** Dùng `tao – mày` hoặc `tụi tao – mày` dứt khoát, thô ráp khi giao tranh/uy hiếp.
- **Lính bảo vệ tập đoàn (*CorpSec*), *Knight Errant*, *Polizei*:** Khi kiểm tra hành chính dùng `tôi – anh / cô` lạnh lùng, dứt khoát; khi báo động chiến đấu chuyển `tao – mày` hoặc mệnh lệnh quân sự cụt lủn (*"Đứng yên!"*, *"Bỏ vũ khí xuống!"*).
- **Lời dẫn `{{GM}}` (Người dẫn chuyện):** Luôn xưng ngôi thứ hai là **`bạn`** (thống nhất với UI), dùng văn phong điện ảnh, súc tích, giàu cảm giác vật lý (*ánh đèn huỳnh quang nhấp nháy, mùi mưa axit, tiếng rè của máy liên lạc*).

---

## 6. Quy Trình 7 Cổng Kiểm Định QA (Bắt Buộc Trước Khi Đóng Gói `.sdvh`)

1. **Cổng 1 — Toàn vẹn Read-Only:** `scripts/verify_readonly.py --check` trả về mã thoát `0` (`0` tệp bị sửa/thêm/xóa trong `d:\Shadowrun Dragonfall`).
2. **Cổng 2 — Toàn vẹn Mã & Định dạng:** `100%` khóa `convo|...`, `100%` cặp thẻ `{{GM}}...{{/GM}}` (và `0` dấu `[{{GM}}` / `{{GM}}[` lồng ngoặc kép), `100%` `{{CC}}...{{/CC}}`, `100%` biến `$(...)`, `{0}`, `%s`, `\n`; `0` dấu `—`/`–`/`…`/`«`/`»`.
3. **Cổng 3 — Chuẩn Mã Hóa & Chính Tả:** `100%` UTF-8 NFC dựng sẵn; `0` lỗi bỏ dấu kiểu cũ (`hoá, thuỷ, toà, khoá`); `0` chuỗi cấm (`chết tiệt`, `quái gì`, `cái quái`, `quái nào`, nhãn kỹ thuật nạp bộ nhớ, từ kiếm hiệp).
4. **Cổng 4 — Kỷ Luật Song Bản & Hồ Sơ `shadowrun_sixth_world`:** `0` chú thích `(English)` trong văn xuôi `Bản 100`; `0` lặp nghĩa song ngữ trong `Bản 50`; `0` tiếng lóng Shadowrun (*chummer, drek, frag, slot, wiz...*) bị bỏ sót chưa dịch; `0` vi phạm chính sách `vị`/`viên` (cấm tuyệt đối trước tập đoàn/cảnh sát/runner/bác sĩ/dân thường).
5. **Cổng 5 — Khóa Xưng Hô 4 Chiều & `HOSTILITY_FLIP`:** `100%` dòng `needs_gender_split` tách chuẩn `_m` ≠ `_f` tự nhiên; `0` lỗi đảo ngược `$(s.*)`/`$(l.*)` trong `responseText`; `0` nhảy đại từ vô cớ sang `mày – tao` ở Kreuzbasar hay các nút không có `HOSTILITY_FLIP`.
6. **Cổng 6 — Độ Dài & Nhịp Thoại:** Trung bình toàn bộ hội thoại nằm gọn trong ngưỡng **`~1.05×–1.13×`** độ dài tiếng Anh gốc; không cắt xén ý nghĩa, không dài dòng làm tràn khung NGUI.
7. **Cổng 7 — Đồng Bộ Thuật Ngữ & Đóng Gói:** Khớp 100% các mốc canon trong `THU_VIEN_THUAT_NGU.json` và `TRA_CUU_THUAT_NGU_SRDF.xlsx`; vượt qua `verify_harmony_targets.py`, `verify_fonts.py` và `pack_sdvh.py --verify` + bài kiểm tra nạp C# roundtrip.

---

## 7. Chuẩn Thuật Ngữ Kiểm Toán v1.0.3 (Wiki & Protobuf `/grill-me`)

Bản kiểm toán `v1.0.3` rà soát toàn bộ `651` mục từ (`12` danh mục) đối chiếu trực tiếp với `shadowrun-series.fandom.com`, `shadowrun.fandom.com` và chuỗi Protobuf gốc (`strings_shared.json`, `conversations.json`), giữ nguyên toàn bộ `14` mốc canon khóa cứng, `35/35` *Street Slang*, `16/16` *Berlin German Flavor*, tên riêng nhân vật/tập đoàn và các lựa chọn thiết kế chủ đích (`Cyberdeck -> Bàn phím Mạng`, `IC/Black IC -> Băng Bảo vệ/Băng Đen`, `Physical Adept -> Võ giả Khí công`), đồng thời chuẩn hóa các nhóm thuật ngữ then chốt sau để người chơi Việt Nam ~20 tuổi đọc phát hiểu ngay đúng lore & cơ chế:

- **Chỉ số, Kỹ năng & Ứng xử:**
  - `Etiquette` → **`Ứng xử Xã hội`** (cùng 9 nhánh **`Ứng xử: ...`**; bỏ `"Nghi thức"` dễ nhầm thành lễ nghi).
  - `Chi Casting` → **`Thi triển Nội khí`** (song song với `Thi triển Phép thuật`, bao hàm cả tuyệt kỹ phòng thủ/di chuyển như `Mystic Armor`, `Stride` → **`Sải bước Thần tốc`**, `Quick Strike` → **`Đòn Chớp nhoáng`**, `Celestial Mana Fist` → **`Quyền Ma lực Tối thượng`**).
  - `Shaman` → **`Shaman`** (giữ nguyên ở cả `Bản 100` và `Bản 50` tương tự `Drone`/`Ninja`, thay vì dịch Hán–Việt; theo đó `Toxic Shaman` → **`Shaman Độc tố`**, `Fenris Shaman` → **`Shaman Sói Fenris`**).
  - `Conjuring` → **`Chú thuật Shaman`**, `Conjurer` → **`Chú thuật sư`** (phân biệt rõ với `Spirit Summoning` → `Triệu hồi Tinh linh`).
  - `Biotech` → **`Y sinh`**, `ESP Control` → **`Điều khiển ESP`**.
  - `Shotgun` → **`Súng Đạn chùm`** (đồng bộ 5 mẫu `Benelli Raffaello`, `Defiance T-250`, `Enfield AS-7`, `Mossberg CMDT`, `Remington 990`; riêng `Street Sweeper` giữ tên lóng `Súng Quét Phố` với ghi chú súng đạn chùm tự chế).
- **Lore, Phe phái & Nhân vật Berlin (`Bản 100` & `Bản 50` sạch):**
  - `Communion` → **`Hội Hợp Nhất`** khi chỉ tập thể/giáo phái (`the Communion`), **`sự Hợp Nhất`** / **`Hợp Nhất`** khi chỉ trạng thái kết nối tâm trí (`without Communion` / `rapture of Communion` trong `a3_ApexRising_s1`); `Communionist` → **`Tín đồ Hợp Nhất`**; `Brother Parson` → **`Giáo huynh Parson`** (`vi50`: `Communion`, `Communionist`, `Brother Parson`).
  - `Doom` → **`Độc chất Doom`** (vũ khí sinh học–phóng xạ Bismuth-212 bắn hạ *Feuerschwinge*, không dịch là *"Tận Diệt"*).
  - `Hardline` → **`Đường dây Vật lý`**, `Abomination` → **`Quái linh Dị giới`**, `Metaplanes` → **`Cõi Siêu giới`** (`vi50`: `Metaplanes`), `Trid` → **`Truyền hình 3D`**, `Simulacrum` → **`Bản sao Mô phỏng`**, `Panacea` → **`Thần dược Panacea`**, `Loose Ends` → **`Dọn Sạch Đầu mối`**.
  - **Đính chính thực tế Protobuf:** `Lobatchevski` giữ nguyên tên băng mafia Nga **`Lobatchevski`** (không phải *"Cơ sở Lobatchevski"*); `Schattennest` là khu phố do băng *Rammbock* giữ và *Lobatchevski* nhòm ngó nơi *The Engineer* ẩn náu (không phải *Winternight*); `Ghost Rat` là biệt danh dân buôn lậu/nhặt phế liệu vùng phóng xạ SOX (không phải chuột đột biến); `CSMDS` viết tắt của *Cross-Species Muscular Decay Syndrome*; `Disciples of the Cleaning Fire` bổ sung alias `Disciples of Cleansing Fire`.
  - **Khôi phục chuẩn `Bản 50` thuần tiếng Anh:** `Arbeiters`, `Magnifikers`, `Demon Lord Karabork`, `Heart of Feuerstelle`, `Horrors`, `Astral Form`.
- **Cơ chế Chiến thuật, Ma Trận, Phép thuật, Cyberware, Thuốc & Drone:**
  - `Spray and Pray` → **`Xả đạn Cầu may`**, `Blaster IC` → **`Băng Phá nổ`**, `Killjoy` → **`Chương trình Cắt lượt Mạng`** (-1/-2 AP mục tiêu đơn), `Sniffer` → **`Chương trình Định vị Mục tiêu`** (+15/20/25% Độ Chính xác), `Firewall` (tạo 4–5 ô lửa trên sàn gây -25/-50 IP khi địch đi qua).
  - `Hydro Daggers` → **`Dao găm Nước`**, `Powerbolt` → **`Tia Xung lực`**, `Acid Stream` → **`Luồng Axit`**, `Acid Bolt` → **`Tia Axit`**, `Acid Burst` → **`Vụ nổ Axit`**, `Silence` → **`Câm lặng`**.
  - `Wired Reflexes` → **`Mạch Phản xạ Thần kinh`** (+1 Di chuyển, né đòn đầu mỗi lượt trong 3 lượt; không cộng AP trong Dragonfall), `BrightLight System` → **`Đèn Chớp Nhãn cầu`**, `Gyro Weapon Mount` → **`Giá Súng Chống giật Con quay`**, `Self Repair Protocol` (giao thức tự sửa cho Drone như *Panzerdrohne*).
  - `Wolfhound` → **`Drone Hỗ trợ Wolfhound`**, `Hyper` → **`Thuốc Tăng chuẩn Hyper`** (+6% Chính xác, +3 sát thương nhận vào), `Flash` → **`Thuốc Bứt tốc Flash`** (+2 Di chuyển, +2 AP), `Jolt` → **`Thuốc Kích trí Jolt`** (+1 AP, +1 Trí tuệ).
  - Toàn bộ chi tiết đối chiếu 651 mục từ nằm tại [`BAO_CAO_KIEM_TOAN_THUAT_NGU_PRE_PROPAGATION.md`](./BAO_CAO_KIEM_TOAN_THUAT_NGU_PRE_PROPAGATION.md).
