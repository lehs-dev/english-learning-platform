# Tự học EStudy · Đối chiếu trải nghiệm

Khảo sát [AIO English](https://aioenglish.com/) ngày 18/12/2026 qua trình duyệt tích hợp của Codex, trên trang đã chạy JavaScript. Mốc EStudy để so sánh là `c89f305d` và phần Guest đang làm dở. [API v2](API-V2.md) và [quy tắc nghiệp vụ](../contracts/EStudy.Api.v2.md) quyết định dữ liệu dùng được. Số lượng, giờ học và điểm dưới đây là ảnh chụp một phiên, không dùng làm hằng số cho EStudy.

## Quan sát trực tiếp trên AIO

### Khách và lần đầu vào học

- Trên desktop, thanh đầu trang có thương hiệu bên trái, liên kết và hai nút tài khoản bên phải. Nền giấy ngà có hạt nhẹ, tiêu đề đậm màu mực gần đen, vệt đánh dấu vàng. Tiêu đề hiện dần từng chữ. Hai cột gồm giới thiệu và sổ học thử xanh nhạt có gáy, kẹp, nhân vật hướng dẫn và bóng giấy. Dưới là một dải số liệu, mục lục kỹ năng đổi bản xem trước, phương pháp và FAQ. Ở khung hẹp, hai hành động tài khoản vẫn ở trên, giới thiệu và bài thử xếp dọc. Phím tắt đổi thành nút ngắn.
- Đã bấm chơi thử, gõ sai, dùng Backspace, Ctrl, Alt và Enter. Trong lúc gõ, chữ nằm dưới nghĩa Việt. Nộp sai giữ câu để sửa. Đúng hiện phiên âm trên từ và nhãn từ loại phía dưới. Enter lần nữa chuyển bước. Thanh điều khiển còn có Ctrl+Alt để làm lại và mũi tên. Con số câu mẫu trên bìa không tương ứng một bước cho mỗi lần nhập. Một câu có cả bước từ, cụm từ và câu.
- Đã đưa chuột lên Đăng ký và mở. Trang đổi địa chỉ rồi trình duyệt sử dụng phiên Google và đưa thẳng đến thiết lập lần đầu. Không kịp xác nhận form email, chuyển động hover cụ thể, lỗi đăng nhập hoặc đăng ký thủ công của AIO. Không thử đăng xuất hay tạo tài khoản thứ hai. Đánh dấu lỗi, nút hiện mật khẩu và focus mô tả cho EStudy bên dưới là thiết kế riêng.
- Thiết lập AIO có sáu bước nằm ngang trong giấy xanh, lựa chọn trên giấy kẻ ô vàng và khối nút riêng ở chân. Khi chưa chọn trình độ, nút tiếp tục bị khóa. Radio trình độ chia hai cột, có diễn giải và nhãn CEFR. Sau mục tiêu là giọng kèm IPA, thời lượng kèm ước tính thay đổi theo lựa chọn, bước riêng tư và tóm tắt. Có thể hoãn AI. Trang chủ mở hướng dẫn 1/6 có thể bỏ qua. Thiết lập EStudy chỉ có ba đầu vào lập lịch.

### Trang chủ và lộ trình

- Menu giấy bo tròn bên trái, icon màu riêng từng môn, nền mục chọn đậm hơn. Nhóm học tách nhóm lộ trình và xã hội. Có vùng tài khoản, cài đặt, chuỗi và XP tháng. Số đo DOM tại một kích thước desktop gồm liên kết khoảng 196 × 42 px, góc 13 px, Nunito 14 px, màu chữ #46434f. Tiêu đề kế hoạch dùng Bricolage Grotesque 21 px, cao dòng khoảng 24 px, màu #1d1c27. Nút chuyển bước thiết lập khoảng 168 × 48 px. Số đo theo CSS, ảnh trình duyệt có hệ số thu phóng riêng.
- Lời chào → ngày, chuỗi, bảy mốc tuần và điểm danh trên một hàng → thẻ kỹ năng có băng dính, minh họa ở góc và lưới chấm nhẹ → kế hoạch trên giấy vàng → tiến độ lộ trình. Ước lượng từ ảnh, các mảng giấy cách nhau khoảng 12–20 px, bo 14–22 px. Kế hoạch nêu môn trước, tên bài sau, có nhãn tiếp theo và số phút. Học ngoài lịch có thể đổi XP và thời gian trong ngày trong khi số bài trong kế hoạch vẫn 0/4.
- Màn lộ trình có lối đi tiếp trên cùng, cấp và phần trăm, số bài, số từ và ước tính. Bên dưới là chương hiện tại, từng hàng có loại, bài và nhãn tiếp theo, kèm mục lục chương. Đã mở bộ chọn A1–C1 rồi hủy vì đổi cấp sẽ đổi hồ sơ. Đã theo nhãn tiếp theo đến bài ngữ pháp. Bài luyện nâng cao yêu cầu xong hướng dẫn trước.

### Gõ câu

- Mở lộ trình A1 trong danh sách A1–C1 và bộ theo chủ đề Du lịch. Chương bung thành các bài có trạng thái. Hộp chọn tách cách luyện và độ khó. Mặc định có ba mức, tương ứng có đủ từ, mảnh câu, câu hoàn chỉnh hoặc rút dần các bước. Nghe viết và nghe nói chỉ cho mức câu hoàn chỉnh. Khi chuyển từ cơ bản sang nâng cao có ghi chú về tiến độ.
- Trong bài, sidebar nhường chỗ cho menu, đường dẫn, tiêu đề, vị trí và số đã làm, đồng hồ, tạm dừng, cài đặt, toàn màn hình. Phía dưới có combo và độ chính xác, vùng câu lớn, thanh điều khiển và mục lục. Ô gõ chiếm gần trọn chiều rộng, đo được cao khoảng 45 px, Quicksand 16,5 px. Cụm từ được tô theo khối, đường màu phía dưới chia từ loại, IPA nằm phía trên. Khi chọn một từ, bảng tra hiện trạng thái đang tải rồi trả IPA, từ loại và nghĩa ngắn cùng liên kết chi tiết.
- Đã nghe mẫu bằng nút, gõ sai, sửa, dùng Alt, Backspace và Enter. Có thể nhảy thẳng đến một mảnh câu từ mục lục, gõ câu hoàn chỉnh rồi đổi chế độ. Sai không tự chuyển, làm lại đúng không xóa lần sai khỏi độ chính xác. Câu đồng nghĩa khác mẫu vẫn có thể bị từ chối. Trong nghe viết, nghĩa ẩn, có vùng phát lại, nhập và kiểm tra. Nghe nói thay ô nhập bằng nút ghi và nghe lại. Đã mở mẫu và phát lại. Tạm dừng có hành động trở lại.
- Hoàn tất một bài chủ đề 30 câu. Sau Enter cuối, số liệu hiện theo nhịp, có hiệu ứng giấy màu, thẻ từ vào kho, độ chính xác 83%, combo 21 và +30 XP. Nút bài tiếp nổi bật, có làm lại và về danh sách. Tránh suy điểm từ các con số này.

### Từ vựng và ngữ pháp

- Oxford 3000 A1–B2 và phần mở rộng Oxford 5000 B2–C1 có số từ riêng, tab cấp và chủ đề có tử số/mẫu số. Đã mở chủ đề ở A1 và B2. Trong học sâu, phân loại năm từ bằng phím số, chép từ, nhập sai rồi sửa. Khi đúng có ví dụ song ngữ trước khi tự chuyển. Sau năm bước chép là chọn nghĩa trong bốn lựa chọn đánh số. Thoát giữa vòng có cảnh báo.
- Thẻ nhanh hiển thị từ và chiều học. Space lật để xem IPA, từ loại, giải thích song ngữ và ví dụ. Chọn mức 1–4 sau khi lật. Thử một thẻ rồi kết thúc, tổng kết có số từ, thời gian, XP và lịch ôn ngày mai.
- Kho riêng ban đầu trống. Sau khi học, kho ôn hiển thị 54 từ ở cấp đầu và chưa có từ đến hạn. Hộp thông tin giải thích năm cấp. Đã vào luyện trước hạn bằng lật thẻ, trắc nghiệm, gõ từ theo nghĩa có câu khuyết, nghe viết có gợi ý chữ cái và trộn ngẫu nhiên. Tổng kết ghi 0 XP và giữ lịch. Chưa có lượt đúng hạn để kiểm chứng.
- Ngữ pháp có tab theo lộ trình A1–C2 và 51 mục cốt lõi. Bài cốt lõi có mục lục chương và quy tắc, tổng quan, ví dụ có loa, hướng dẫn làm mẫu hiện lần lượt, rồi câu hỏi. Enter đi tiếp. Đã thử gợi ý, chọn sai rồi chọn lại, điền từ và nhập phần còn thiếu khi đổi chủ ngữ. Khi sai hiện gợi ý cạnh câu, khi đúng giải thích lý do và cho đi tiếp. Chưa làm hai bài thi khóa sau hướng dẫn.

### Từ điển và phát âm

- Gõ một phần từ hiện danh sách Anh kèm nghĩa Việt. Enter mở kết quả. Đã tra “study”, bấm loa US và UK, xem biến thể, nhóm nghĩa, họ từ và cụm từ. Động từ bất quy tắc lọc được bằng dạng quá khứ. Đã tra “went”, mở tiền tố un- và hậu tố -ness. Nhóm phụ tố có số từ theo nghĩa và cặp từ gốc, từ tạo thành.
- Bảng IPA thay đổi số âm theo giọng, có nhóm độ khó và loại âm. Đã chuyển UK và US, mở /iː/, thử nghe mẫu và cặp dễ lẫn, đi qua ba cặp rồi chọn đáp án nghe. Trước khi phát, lựa chọn bị khóa. Sau đó có kết quả và nút nghe cả hai. Màn luyện cụm có mẫu, ghi tối đa 30 giây, chọn micro và nghe lại bị khóa khi chưa ghi.
- Đã kích hoạt phát và quan sát trạng thái qua giao diện. Công cụ không xác nhận chất lượng âm nghe được. Không thu âm thật trên website bên ngoài vì chưa xác minh được nơi xử lý bản thu. Kiểm tra micro mô phỏng của EStudy là việc riêng.

### Đọc, dịch, báo và video

- Dịch từng câu gồm tổng đã dịch, đúng, chuỗi, chủ đề và cấp, đề ở giữa, vùng nhập, ba lượt gợi ý và thanh phím. Đã lấy một gợi ý, dịch Việt → Anh, nộp Enter và nhận đúng, đáp án, cấu trúc ngữ pháp và biến thể. Không tương tác với người khác.
- Dịch đoạn lọc cấp và chủ đề rồi chọn giữa chỉ đọc và hai chiều. Đã đọc bài A1, chuyển sang chỉ tiếng Anh, mở Anh → Việt, gõ thử. Có đếm từ, ký tự và thông báo tự lưu xuất hiện sau khi gõ. Chưa xác minh nơi lưu, chưa gửi AI chấm và chưa thử chiều ngược trên cùng đoạn đang dở. Báo song ngữ có tìm, lọc nguồn/chủ đề, cỡ chữ, từ và cụm từ. Đã mở bài, chuyển từ chỉ tiếng Anh sang song ngữ.
- Đã lọc video A1–A2, chọn bài A2 ngắn. Trong cùng trang có bốn nút, player với mốc và tốc độ, vùng bài và danh sách phụ đề theo thời gian. Dictation che mẫu và ghi nhận câu đúng đầu tiên 1/15. Shadowing có mẫu, giới hạn 30 giây, nghe lại. Đã phát mẫu. Quiz có số đã chọn trên nút nộp, đã làm đủ 5/5, thấy giải thích và lối xem đoạn. Trong Subtitles, bấm mốc 00:03 đưa player và câu về đúng vị trí.

## Ánh xạ thiết kế EStudy

Bảng nêu các lựa chọn thiết kế cho EStudy theo hợp đồng. Phần dưới mô tả những hành vi đã triển khai và các giới hạn. Tên thành phần chỉ đến cây ứng dụng v2 trong `src/features` và `src/shared`.

| AIO đã quan sát | EStudy ở mốc gốc | Thay đổi hoặc giữ lại | Thành phần | operationId |
| --- | --- | --- | --- | --- |
| Bài thử trên trang | Gõ câu cục bộ | Từ → cụm → câu, nghe mẫu cục bộ, bật tắt chú giải, sửa sai rồi đi tiếp | LandingPage, Trial, WordGuide, InkInput, SkillArt | Không gọi API học |
| Đăng nhập qua Google | Form tài khoản và chuyển hướng | Popup ưu tiên email. Google chờ cấu hình. Lỗi gắn với ô sai, báo bận khi gửi | AccessDialog, Access, AccessOwl, Status | register, login, startGoogleSignIn, finishGoogleSignIn, registerGoogle, linkGoogle, getSession, confirmEmail, resendConfirmation, forgotPassword, resetPassword |
| Thiết lập nhiều bước | Ba lựa chọn | Giữ đúng trình độ, mục tiêu, phút học do máy chủ cho phép | Goals | getPlanningOptions, createPlan |
| Chuỗi, lịch và XP | Sidebar nhỏ, avatar, kế hoạch, điểm | Giữ thông tin máy chủ, dẫn đến nhiệm vụ đang chờ, tách thời lượng dự kiến | Notebook, Rail, Today, Task, Xp | getDay, checkIn, listTasks, getXp |
| Cấp và chương | Lộ trình và liên kết từng chế độ | Giữ thứ tự phát hành và hành động tiếp theo, không tự tăng cấp | Library, Skills | listTopics, listPaths, getPath, listLessons, listLessonProgress |
| Gõ, nghe chép, sửa sai | Một ô chung và danh sách nút phần | Vùng gõ, phát lại, mục lục gọn, đối chiếu sau nộp, lịch sử theo khối | Study, AnswerPanel, InkInput, MarkedAnswer, LessonMedia | startAttempt, getAttempt, actOnAttempt, getAttemptAsset |
| Nói nhại và bảng âm | Player và recorder | Tách mẫu với bản thu cục bộ, xử lý lỗi và giải phóng micro | Pronunciation, SoundGuide, LessonMedia, Recorder | getPreferences, listSounds, getDictionaryAudio, getAttemptAsset |
| Học sâu, lật, kiểm tra | Nghĩa trong details | Lật bằng Space, ghi nhớ bằng cách tự gõ, quiz theo phiên và chờ kết quả | VocabularyPath, FlipCard, StudyCard, InkInput, AnswerPanel | getVocabularyProgress, getPath, getAttempt, actOnAttempt, searchDictionary, getWord |
| Ôn cách quãng | Danh sách bộ, mở nghĩa rồi chọn | Lật trước, tự đánh giá bốn mức, lấy lịch từ dịch vụ | Decks, Cards, DueCard, FlipCard, SaveWord | listDecks, createDeck, listCards, saveCard, removeCard, reviewCard, pauseCard |
| Lý thuyết và thực hành | Markdown và radio | Chia rõ phần đọc, chọn bằng số, phản hồi theo quyền của lượt học | Document, AnswerPanel | getPath, getAttempt, actOnAttempt |
| Tra khi học | Rời trang để tra | Tìm nhanh bằng từ được phép xem, gợi ý có bàn phím, giữ chỗ hiện tại | Dictionary, WordSearch, LessonLookup | searchDictionary, getWord, getDictionaryAudio, listIrregularVerbs, listAffixes, getAffixWords |
| Dịch và báo | Input một dòng, chi tiết và hai cột | Vùng dịch nhiều dòng, đếm cục bộ, hai chiều theo mode. Đổi kiểu đọc trong cùng lượt | AnswerPanel, Reading | getAttempt, actOnAttempt |
| Bốn kiểu luyện video | Player và quiz tách rời | Giữ video khi sang câu hỏi, tốc độ, phát lại, mốc theo dữ liệu | Study, LessonMedia | listLessons, getAttempt, getAttemptAsset, actOnAttempt |
| Kết quả sau bài | Điểm, XP và liên kết về | Biên nhận, xem lại, luyện sai và nhiệm vụ tiếp theo từ lịch | Study, Xp | actOnAttempt, getAttempt, getDay, getXp, startAttempt |
| Tạm dừng | Khóa thiết bị v2 | Giữ phiên thiết bị, bỏ dữ liệu gõ dở khi rời trang | Device, Study | claimStudyDevice, transferStudyDevice, releaseStudyDevice, subscribeEvents |

## Thiết kế đã áp dụng trong EStudy

Đây là đặc tả của giao diện trong `client/`. Màu và kích thước lấy từ CSS của EStudy. Những quan sát về AIO ở trên chỉ là tham khảo. Ảnh chụp tự động dùng dữ liệu mock EStudy, không chứa tài khoản hoặc ảnh AIO.

### Khung nhìn và phân cấp

- Trang khách đưa minh họa tàu và sổ thử lên cạnh lời giới thiệu. Sáu bước dùng học liệu riêng trong `trialContent.js` và âm thanh tổng hợp cục bộ. Thẻ từ có IPA, chữ chính 19 px, từ loại và dấu ✓ hoặc !. Xanh ghi nhận từ khớp, màu đào đánh dấu chỗ cần sửa. Thanh tiến độ đổi trong 250 ms. Khi khớp từ, dấu tích hiện trong 270 ms. Khi nộp đúng, con tàu nhích về trước. Khi sai, ô nhập lắc nhẹ và hiện gợi ý sửa. Tắt các hiệu ứng này khi người dùng chọn giảm chuyển động.
- Popup tài khoản dùng hộp thoại gốc của trình duyệt, rộng tối đa 474 px. Phía sau vẫn là màn đang xem, làm mờ 7 px. Tiêu đề 30 px trên desktop và 25 px trên điện thoại, nền chấm xanh ngọc khi đăng nhập và tím nhạt khi tạo tài khoản. Nút gửi email và mật khẩu đứng trước nút Google đang tắt. Các trường cao tối thiểu 46 px trên desktop và 44 px ở màn hẹp. Nếu màn hình thấp, cuộn bên trong popup.
- Mở trong 320 ms, chuyển chiều cao giữa hai form trong 245 ms và đóng trong 150 ms. Cú đọc sách giơ cánh che mắt khi focus nằm ở ô mật khẩu ẩn. Khi bật hiện mật khẩu, cú hạ cánh xuống. Vòng focus xanh 3 px đổi sang đỏ khi có lỗi. Đưa focus về ô sai đầu tiên, báo lỗi ngay dưới ô đó. Nút gửi báo trạng thái đang xử lý và khóa trong lúc chờ.
- Esc, nút đóng và nhấp vào nền mờ đưa người dùng về chỗ vừa mở popup. Tab di chuyển trong hộp thoại. Đổi form giữ email trong bộ nhớ của popup và bỏ mật khẩu. Đóng popup giữ nguyên bước thử, nội dung đang gõ và vị trí cuộn trên trang khách. Không ghi thông tin form vào bộ nhớ trình duyệt. Xác minh email, đặt lại mật khẩu và quên mật khẩu dùng cùng khung. Onboarding lấy lựa chọn từ API.
- Sidebar 178 px, cách vùng chính 15 px, phần dưới chứa avatar mở Cài đặt, chuỗi, XP và Đăng xuất. Từ 820 px trở xuống chuyển sang thanh điều hướng trên cùng. Tám thẻ kỹ năng xếp theo lưới 8, 4 hoặc 2 cột. Bảng kế hoạch đếm các nhiệm vụ có `completedAttemptId` trong số nhiệm vụ còn hiệu lực. Cả trang chủ và lộ trình đều dùng nhiệm vụ chờ đầu tiên theo `sortNo`. Ưu tiên chương chứa bài đó khi chưa chọn chương. Mở cấp khác để xem không cập nhật mục tiêu.
- Trong bài, hàng quay lại, loại lượt học và tra từ nằm trên tiêu đề. Bên dưới là vị trí, mục lục, giấy làm bài, điều khiển tạm dừng và chuyển phần. Tối đa sáu phần dùng nút, từ bảy phần dùng danh sách thả xuống. Thanh vị trí cho biết đang ở đâu, không phải tỷ lệ đạt. Khu vực học màu `#fffefa`, bo 18 px, dòng kẻ cách 32 px. Nội dung nhập rộng tối đa 840 px, ô gõ cao tối thiểu 56 px. Bản dịch và video dùng bố cục hai cột lần lượt từ 1040 px và 1150 px.
- Giấy xanh lam `#cfe4f4` cho gõ và nghe chép, tím `#e2d8f6` cho thẻ từ, đào `#f9dcc7` cho lý thuyết và câu hỏi, xanh bạc hà `#ceeada` cho đọc và dịch, xanh ngọc `#c9e9e8` cho nghe nói, hồng `#f7d5df` cho video. Khi chuyển phần, giấy trượt theo hướng đi tới hoặc quay lại, quãng đường 20 px trong 320 ms. Thanh vị trí di chuyển trong 360 ms. Dấu tích được vẽ khi có kết quả đúng. Khi sai, từ cần bỏ và từ còn thiếu hiện theo thứ tự. Thẻ xoay hai mặt trong 480 ms, giữ cùng tâm và điểm focus. Người dùng có thể tắt chuyển động bằng tùy chọn giảm chuyển động của thiết bị. Trên màn hình hẹp, nguồn nằm trên ô dịch, video nằm trên câu hỏi và nút hành động cao tối thiểu 40 px.

### Phản hồi theo từng ký tự và lật thẻ

Các nhịp chuyển động dưới đây là thiết kế riêng của EStudy. Phần quan sát AIO ghi ở trên là cơ sở đối chiếu. Chưa đo thời lượng hiệu ứng theo từng ký tự của AIO.

- Ô gõ giữ con trỏ, vùng chọn, dán và cuộn ngang của input gốc. Chữ mới nhô lên trong 180 ms, một vệt mực nhỏ mờ dần trong 460 ms. Khi xóa, chấm mực nhấc khỏi vị trí vừa xóa. Lúc bộ gõ đang ghép ký tự, khi dùng chế độ tương phản bắt buộc, với chuỗi dài hơn 200 ký tự hoặc chữ ngoài tập tiếng Anh được hỗ trợ, ô gõ hiển thị chữ gốc. Trình đọc màn hình bỏ qua lớp hiệu ứng.
- Khi chưa có mẫu, chỉ có chuyển động và số từ. Khi đã được xem mẫu, chữ khớp màu xanh, chữ khác có nền đào và gạch chân, dấu tam giác chỉ chỗ thiếu. Đối chiếu theo khoảng cách chỉnh sửa với phần đầu của mẫu để một chữ thừa hoặc thiếu không làm sai màu tất cả chữ kế tiếp. Việc đối chiếu bỏ qua hoa thường, một số khác biệt dấu nháy và dấu câu cuối. Đây là trợ giúp khi viết. Chỉ kết quả trả về từ L03 mới xác nhận đúng sai trong lượt học.
- Câu đã nộp sai có nhịp lắc nhẹ. Enter ở nút sửa đưa con trỏ đến lỗi đầu tiên nếu có mẫu ngắn phù hợp. Gõ đè, dùng Backspace hoặc đặt lại con trỏ bằng tay. Với câu đúng, từng từ nhô lên lần lượt khi có chức năng tra từ. Chuyển câu sau khi nhận phản hồi điều hướng. Không giữ bản gõ dở giữa các phần, khi rời bài hoặc tạm dừng. Không gọi Reveal tự động.
- Mặt trước của thẻ có từ tiếng Anh trên giấy tím, mặt sau có nghĩa tiếng Việt trên giấy xanh bạc hà. Khi được phép tra cứu và mã nghĩa trùng khớp, lần lật đầu mở phiên âm, từ loại, ví dụ và nút lưu. Nút phát chỉ hiện khi có âm mẫu. Học sâu đặt ô viết bên cạnh thẻ từ 1040 px, phía dưới ở màn hẹp. Ôn đến hạn dùng cùng kiểu lật, chỉ hiện bốn mức đánh giá khi mở mặt sau.
- Mọi hiệu ứng mới đều tôn trọng tùy chọn giảm chuyển động của hệ điều hành. Màu và ký hiệu đối chiếu vẫn dùng được khi tắt chuyển động.

### Thao tác, phản hồi và giới hạn dữ liệu

| Ngữ cảnh | Thao tác | Kết quả trên EStudy |
| --- | --- | --- |
| Bài thử | Enter để bắt đầu, kiểm tra, rồi chuyển bước. F2 nghe lại, F4 bật tắt mẫu khi ô gõ có focus | Có thể sửa bằng Backspace, chọn từng từ, xem gợi ý hoặc bỏ qua. Tổng kết cục bộ, không tạo lượt hay XP. |
| Gõ và nghe chép | Enter nộp. F2 phát lại mẫu nếu có. Nút 0,75× đổi tốc độ | Không hiện bản đích trước khi được phép. Khi nghe chép cũng ẩn nghĩa. Sau khi máy chủ trả sai, đặt focus vào Sửa câu trả lời. Enter lần nữa để sửa tại chỗ. Chỉ so sánh ký tự và từ nếu đã nhận mẫu. Khi đúng và có phần tiếp, Enter chuyển phần. |
| Tra từ | Gõ, đợi 220 ms, dùng ↑ ↓ và Enter hoặc chọn bằng chuột. Escape đóng danh sách trước rồi đóng hộp tra | Hộp tra trong bài cho xem IPA, nghĩa, ví dụ và lưu vào bộ từ. Chỉ gửi từ được chọn hoặc nội dung ô tra. Đóng hộp giữ nguyên vị trí và nội dung đang gõ trong bộ nhớ. |
| Thẻ và học sâu | Space khi thẻ có focus, gõ từ để nhớ, Enter hiện lại từ. Bấm Đã xem thẻ để gửi Progress | Khi tự viết, thẻ che từ. Enter để so sánh cục bộ và sửa, Viết lại để thử từ đầu. Gõ thử và lật thẻ không gửi Progress. Ôn đến hạn dùng Space rồi 1–4 tương ứng Quên, Khó, Nhớ, Dễ. V12 quyết định lịch và XP. |
| Ngữ pháp và trắc nghiệm | Đọc bài Markdown, dùng phím 1–9 chọn đáp án trong nhóm, Enter nộp | Hiện lựa chọn vừa nộp và phản hồi nếu có quyền. Test ẩn tra từ, gợi ý, lời giải, điểm và đúng sai đến khi hoàn tất. Khi nộp xong bài kiểm tra, đọc lại L02. |
| Dịch câu, đoạn và báo | Enter xuống dòng, Ctrl+Enter nộp | Đếm từ và ký tự tại máy. Chiều dịch lấy từ lượt học. Trong Read, có thể mở từng nghĩa, đọc song song, chỉ hiện tiếng Anh và phóng chữ. Đổi kiểu đọc không gửi L03. |
| Luyện âm và nói nhại | Nghe mẫu, bấm ghi, dừng, nghe lại | Nếu mã âm khớp bảng IPA theo giọng đã chọn thì hiện hướng dẫn. Đồng hồ chạy trong lúc ghi. Khi từ chối micro, vẫn nghe mẫu được. Thu hồi URL blob và dừng micro khi ra khỏi màn. |
| Video | Phát, tua, nghe chậm và chuyển sang quiz | Giữ nguyên player khi mở câu hỏi kế tiếp của video tự học. F2 quay về mốc đầu, dừng tại mốc cuối nếu có. Chỉ dùng các chế độ dịch vụ trả về. |
| Tạm dừng, kết thúc | Tạm dừng rồi Tiếp tục học. Chủ động bấm Hoàn thành khi máy chủ cho phép | Bỏ phần gõ chưa nộp. Sau Complete, hiển thị biên nhận, điểm, XP, phần đã ghi nhận và nhiệm vụ khác nếu có. Luyện câu sai dùng lượt Practice. Không tự hoàn tất khi đến phần cuối. |

### Khi thiếu dữ liệu hoặc gặp lỗi

`Remote` hiển thị trạng thái tải và cho thử lại. `Status` báo lệnh đang chạy, kết quả hoặc lỗi. Chờ phản hồi trước khi mở lại nút gửi. Nếu mất phản hồi, lỗi máy chủ hoặc xung đột phiên bản, tải lại lượt để lấy trạng thái đã xác nhận. Tách thông báo không có kết quả tra, chưa có âm mẫu, chưa có thẻ đến hạn, không có bài trong ngày và lỗi micro. Không suy ra phiên âm, ví dụ hay đáp án khi thiếu dữ liệu.

### Điểm nên giữ và phần chưa triển khai

Nên giữ cách đưa thao tác tiếp theo đến gần câu vừa làm, tách lời giải khỏi đề và cho phép tra từ tại chỗ. Bài dài cần mục lục gọn, chỉ báo đã nộp khác đúng và sai, và hỗ trợ bàn phím mà vẫn có nút chạm. Nếu cần thêm phụ đề đồng bộ, chấm phát âm, ghép từ loại hoặc phân tích bản dịch, cần thiết kế dữ liệu và quyền truy cập trước khi đưa vào giao diện.

## Giới hạn của hợp đồng v2

- Dùng giấy pastel, minh họa EStudy và chữ đọc rõ. Dùng nhãn kèm màu cho trạng thái đã nộp, sai, đúng. Tránh chiếm phần đầu trang bằng mọi nút của bài dài. Trên điện thoại ưu tiên vùng nhập và nút chạm. Không lấy tài nguyên, CSS, bài tập hay ảnh AIO vào ứng dụng.
- Không tạo combo, ước tính ngày đạt trình độ, bài thi nâng cấp, tự chuyển điểm hay tự thêm từ vào kho từ số câu đã làm. P04 chỉ cho biết chế độ khả dụng. Không có trục độ khó riêng cho bài gõ, phân tích ngữ pháp từng từ hay dịch do AI chấm. V01/V14 có thể thiếu từ hoặc IPA. L02 không bảo đảm mọi video có phụ đề, âm thanh từng câu hoặc mốc. Không thêm mode video ngoài Standard và Quiz.
- L02 chỉ có nội dung được phép. L03 nhận Answer, Hint, Reveal, Navigate, Progress, Pause, Resume và Complete riêng. Không suy ra đáp án từ bài khác, không cho xem gợi ý và lời giải trong Test. Đợi kết quả sau Complete. Chỉ có canComplete và biên nhận máy chủ quyết định hoàn tất và thưởng. Đọc thay dịch có thể không tính vào lịch. Câu gõ dở chỉ nằm tại màn hình. Tự lưu bản dịch của AIO không phù hợp với EStudy.
- Loading cần báo đang lấy nội dung, lỗi cho thử lại, hết thẻ đến hạn nói rõ lý do. Khi mở bài ở máy khác phải xử lý chuyển quyền theo L06–L08. Không tải bản thu lên, không dựa vào micro để mở khóa học. Không cho rằng ôn trước hạn của AIO tương đương reviewCard. Không tự tính khoảng ôn.
