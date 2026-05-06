# Tóm tắt SQL và câu hỏi demo

## 1. Tổng quan các file SQL

### `cau_1.sql`

- Tạo schema dữ liệu cho hệ thống quản lý chi tiêu nhóm và cá nhân.
- Các bảng chính:
    - `user`: lưu thông tin người dùng, bao gồm username, email, password, avatar, phone.
    - `account_type`: định nghĩa loại tài khoản (`cash`, `bank`, `credit_card`, `e_wallet`, `other`).
    - `budget`: lưu giới hạn ngân sách theo chu kỳ (`daily`, `weekly`, `monthly`, `yearly`).
    - `category` và `category_type`: quản lý danh mục chi tiêu và nhãn chi tiết.
    - `group` và `user_group`: quản lý nhóm và quan hệ M:N giữa user và group.
    - `expense` và `expense_split`: chi tiêu chung nhóm và cách chia tiền giữa các thành viên.
    - `debt` và `settlement`: quản lý công nợ và thanh toán nợ.
    - `account`: tài khoản của user, số dư, loại tài khoản.
    - `transaction`: giao dịch thu/chi cá nhân.
    - `transaction_category_type`: gán giao dịch với loại danh mục chi tiết.
- Ràng buộc dữ liệu:
    - `PRIMARY KEY`, `UNIQUE`, `CHECK`, `FOREIGN KEY`.
    - `ON UPDATE CASCADE`, `ON DELETE CASCADE`, `ON DELETE SET NULL`, `ON DELETE RESTRICT`.
    - `CHECK` dùng để kiểm tra giá trị email, phone, số tiền, loại giao dịch, chu kỳ ngân sách.
- Trigger:
    - `TRG_SPLIT_USER_IN_GROUP`: chỉ cho split nếu user là thành viên nhóm.
    - `TRG_SPLIT_USER_IN_GROUP_UPD`: kiểm tra tương tự khi update `expense_split`.
    - `TRG_SPLIT_TOTAL_WITHIN_LIMIT`: đảm bảo tổng split không vượt quá tổng expense.
    - `TRG_SPLIT_TOTAL_WITHIN_LIMIT_UPD`: xác thực lại khi cập nhật split.

### `cau_2-(1,2).sql`

- Chứa stored procedure CRUD và validation nghiệp vụ.
- Procedure chính:
    - `sp_InsertUser(...)`: kiểm tra username, email, phone, mật khẩu, dữ liệu không trùng.
    - `sp_UpdatePassword(...)`: xác nhận mật khẩu cũ, validate mật khẩu mới, không giống mật khẩu cũ.
    - `sp_UpdateUserAvatar(...)`: cập nhật avatar.
    - `sp_UpdateUserContact(...)`: cập nhật email và phone với validate.
    - `sp_DeleteUser(...)`: kiểm tra nợ còn lại, xóa dữ liệu liên quan theo thứ tự.
- Mục tiêu:
    - Đưa logic kiểm tra vào database.
    - Trả lỗi cụ thể bằng `SIGNAL SQLSTATE '45000'`.
    - Giảm nguy cơ dữ liệu bẩn khi backend gọi.

### `cau_2-(3,4).sql`

- Chứa stored procedure báo cáo và function tính toán.
- Procedure:
    - `sp_GetUserExpenseSplitsByGroupAndDate(...)`: lấy chi tiết split theo người dùng, nhóm, khoảng thời gian.
    - `sp_ThongKeCongNoTheoChuNo(...)`: thống kê công nợ theo chủ nợ, bao gồm tổng nợ, đã trả, còn lại.
- Function:
    - `calTotalSpendByUser(p_user_id)`: dùng cursor để lấy tổng chi tiêu từ `expense_split`.
    - `calUserRemainingDept(p_user_id)`: dùng cursor để tính nợ còn lại từ `debt` và `settlement`.
- Kỹ thuật tiêu biểu:
    - `JOIN`, `GROUP BY`, `HAVING`, `ORDER BY`.
    - `CURSOR` và loop trong function.

### `sample_data.sql`

- Dữ liệu demo cho toàn bộ hệ thống.
- Mục đích dùng thử và thuyết trình:
    - tạo user và nhóm.
    - tạo tài khoản và phân loại tài khoản.
    - tạo giao dịch thu/chi.
    - tạo chi tiêu nhóm, chia split.
    - tạo công nợ và thanh toán.
- Dữ liệu mẫu giúp minh hoạ luồng từ tạo dữ liệu tới báo cáo.

### `server_procedures.sql`

- Chứa procedure phục vụ backend ASP.NET.
- Các procedure quản lý:
    - `sp_GetAccountsByUser`, `sp_GetAccountById`, `sp_InsertAccount`, `sp_UpdateAccount`, `sp_DeleteAccount`.
    - `sp_GetTransactionsByUser`, `sp_GetTransactionById`, `sp_InsertTransaction`, `sp_UpdateTransaction`, `sp_DeleteTransaction`.
- Tính năng:
    - Validate dữ liệu trước khi insert/update/delete.
    - Giới hạn truy cập theo `user_id`.
    - Trả lỗi rõ ràng cho backend.

## 2. Điểm cần nhấn mạnh khi thuyết trình

- Kiến trúc dữ liệu rõ ràng, cấu trúc hoá quan hệ M:N và 1:N.
- Phân tách `category` - `category_type` để dễ mở rộng.
- Dùng `expense_split` để lưu chi phí chia nhỏ thay vì gộp trong `expense`.
- Dùng `debt` và `settlement` để mô tả quy trình vay mượn và trả nợ.
- Stored procedure được dùng để kiểm tra nghiệp vụ và trả lỗi sớm.
- Trigger đảm bảo dữ liệu chi tiêu nhóm không sai lệch.

## 3. Các câu hỏi demo nên chuẩn bị

### Về mô hình dữ liệu

- Tại sao tách `category` và `category_type`?
- Tại sao cần `user_group` thay vì lưu trực tiếp trong `user`?
- Vì sao `expense` và `expense_split` phải tách riêng?
- Vì sao `debt` và `settlement` không gộp trong `expense_split`?

### Về ràng buộc và kiểm soát dữ liệu

- `CHECK` constraint có hoạt động tốt trên MySQL không?
- Khi nào dùng trigger thay vì `CHECK`?
- Tại sao có `SET FOREIGN_KEY_CHECKS = 0` khi load data?
- Hành vi `ON DELETE CASCADE / SET NULL / RESTRICT` được dùng ở đâu và vì sao?

### Về stored procedure và function

- Stored procedure khác với xử lý trong backend như thế nào?
- Tại sao dùng `SIGNAL SQLSTATE '45000'`?
- Có thể tối ưu query `sp_ThongKeCongNoTheoChuNo` bằng index nào?
- Có thể thay `CURSOR` trong function bằng `SUM(...)` được không?

### Về tính năng demo

- Hệ thống tính số dư `account.balance` ra sao khi insert transaction?
- Nếu tổng `expense_split` vượt hoặc thiếu `expense.total_amount` thì sao?
- Khi xóa user, hệ thống xử lý dữ liệu liên quan như thế nào?
- Có quy tắc nào để đảm bảo `creditor_id <> debtor_id` không?

### Về bảo mật và workflow

- Lỗi validate được trả ở tầng nào?
- Procedure có kiểm tra `user_id` và quyền truy cập không?
- Có dùng transaction SQL (BEGIN/COMMIT/ROLLBACK) trong procedure không?
- Tại sao API cần JWT / `Authorization` header?

## 4. Mẫu câu trả lời nhanh

### Mô hình dữ liệu

- Tách `category` và `category_type` vì `category` là nhóm chi tiêu chung, còn `category_type` là nhãn chi tiết trong nhóm đó.
- `user_group` dùng để lưu quan hệ M:N giữa user và group, giúp linh hoạt khi một người dùng thuộc nhiều nhóm.
- `expense_split` lưu phần tiền mỗi người phải trả, còn `expense` lưu tổng chi phí chung.
- `debt` lưu nghĩa vụ trả tiền, `settlement` lưu lịch sử thanh toán.

### Ràng buộc và trigger

- MySQL 8 hỗ trợ `CHECK`, nhưng trigger vẫn cần khi logic phức tạp hoặc cần thông báo lỗi rõ hơn.
- `SET FOREIGN_KEY_CHECKS = 0` giúp load dữ liệu mẫu mà không gặp lỗi phụ thuộc thứ tự insert.
- `ON DELETE CASCADE` tự động xóa bản ghi con, `RESTRICT` ngăn xóa nếu còn liên kết quan trọng.
- `CHECK` chỉ giới hạn giá trị cột, trigger dùng để kiểm tra logic nghiệp vụ như tổng split và quyền thành viên.

### Procedure và function

- Procedure chạy trong database, giảm round-trip và bắt lỗi sớm. Backend vẫn dùng để điều phối và hiển thị kết quả.
- `SIGNAL` dừng thao tác ngay và trả thông báo lỗi rõ ràng cho ứng dụng.
- `sp_ThongKeCongNoTheoChuNo` có thể thêm index trên `debt(creditor_id)`, `debt(debtor_id)`, `expense(date)`, `settlement(debt_id)`.
- `CURSOR` được dùng để minh hoạ vòng lặp và logic từng bản ghi. Trong thực tế có thể dùng `SUM(...)` nếu chỉ cần tổng hợp đơn giản.

### Demo tính năng

- Khi insert transaction `expense`, hệ thống sẽ trừ vào `account.balance`; với `income` thì cộng vào.
- Nếu tổng split không bằng tổng expense, trigger/logic cần báo lỗi để tránh sai số.
- Xóa user cần xóa theo thứ tự bảng con trước bảng cha để giữ integrity.
- Quy tắc `creditor_id <> debtor_id` nên được kiểm tra ở procedure hoặc constraint.

## 5. Gợi ý demo nhanh

- Mở `cau_1.sql` giải thích schema và mối quan hệ.
- Mở `sample_data.sql` để minh hoạ dữ liệu thực tế.
- Mở `server_procedures.sql` giải thích cách backend gọi procedure.
- Mở `cau_2-(3,4).sql` để trình bày báo cáo và function thống kê.
- Đưa ví dụ `CALL` cụ thể để cho người nghe thấy flow thực tế.

## 6. Kịch bản demo

### 6.1. Demo 1: Giới thiệu cấu trúc database

1. Mở `cau_1.sql`.
2. Giải thích nhanh từng nhóm bảng:
    - `user`, `account`, `account_type` cho phần tài khoản cá nhân.
    - `group`, `user_group`, `expense`, `expense_split` cho phần chi tiêu nhóm.
    - `debt`, `settlement` cho phần công nợ.
    - `transaction`, `transaction_category_type` cho phần thu/chi cá nhân.
3. Nêu rõ các ràng buộc chính: `UNIQUE`, `CHECK`, `FOREIGN KEY`, `ON DELETE/UPDATE`.
4. Nêu vai trò của trigger trong việc bảo vệ tính nhất quán.

### 6.2. Demo 2: Chạy dữ liệu mẫu và minh hoạ luồng

1. Mở `sample_data.sql`.
2. Giải thích dữ liệu mẫu đã có:
    - user và nhóm.
    - tài khoản và loại tài khoản.
    - giao dịch thu/chi.
    - chi tiêu nhóm và chia split.
    - công nợ và thanh toán.
3. Nếu cần, chạy nhanh một số SELECT để show dữ liệu:
    - `SELECT * FROM user LIMIT 5;`
    - `SELECT * FROM \\`group\\` LIMIT 5;`
    - `SELECT * FROM expense LIMIT 5;`
    - `SELECT * FROM expense_split LIMIT 5;`

### 6.3. Demo 3: Trình bày procedure nghiệp vụ

1. Mở `cau_2-(1,2).sql`.
2. Chọn 2 procedure chính trình bày:
    - `sp_InsertUser(...)`: nêu validate username, email, phone, password.
    - `sp_DeleteUser(...)`: nêu cách xóa theo thứ tự bảng con trước bảng cha và kiểm tra nợ còn lại.
3. Giải thích tại sao sử dụng `SIGNAL SQLSTATE '45000'`.
4. Show các lệnh gọi mẫu:
    - `CALL sp_InsertUser('trang', 'trang@gmail.com', 'Pass@123!', '0987654321', NULL);`
    - `CALL sp_UpdatePassword(1, 'OldPass@123', 'NewPass@123!');`
    - `CALL sp_DeleteUser(1);`

### 6.4. Demo 4: Báo cáo và function thống kê

1. Mở `cau_2-(3,4).sql`.
2. Giải thích mục đích:
    - `sp_GetUserExpenseSplitsByGroupAndDate` để xem chi phí chia theo nhóm và thời gian.
    - `sp_ThongKeCongNoTheoChuNo` để xem công nợ theo chủ nợ.
    - `calTotalSpendByUser` và `calUserRemainingDept` để minh hoạ tính toán bằng cursor.
3. Show ví dụ gọi:
    - `CALL sp_GetUserExpenseSplitsByGroupAndDate(1, 2, '2026-04-01', '2026-04-30');`
    - `CALL sp_ThongKeCongNoTheoChuNo(1, 100000, '2026-04-01', '2026-04-30');`
    - `SELECT calTotalSpendByUser(1);`
    - `SELECT calUserRemainingDept(2);`

### 6.5. Demo 5: Kết nối backend và API

1. Mở `server_procedures.sql`.
2. Giải thích các procedure backend thường dùng:
    - `sp_GetAccountsByUser`, `sp_InsertAccount`, `sp_UpdateAccount`, `sp_DeleteAccount`.
    - `sp_GetTransactionsByUser`, `sp_InsertTransaction`, `sp_UpdateTransaction`, `sp_DeleteTransaction`.
3. Nêu rõ: backend gọi SQL procedure để giảm logic ở application layer và giữ nguyên tắc bảo mật theo `user_id`.
4. Nếu có thời gian, giải thích thêm cách `Authorization`/JWT xác thực trước khi gọi procedure.

### 6.6. Lời kết demo

- Kết luận bằng cách nhắc lại: “SQL ở đây không chỉ tạo bảng, mà xử lý nghiệp vụ, kiểm tra dữ liệu, và trả lỗi rõ cho backend”.
- Nhắc lại 3 điểm chính:
    1. Schema có cấu trúc rõ ràng.
    2. Procedure/trigger bảo vệ dữ liệu.
    3. Dữ liệu mẫu và câu hỏi báo cáo sẵn sàng cho demo.
