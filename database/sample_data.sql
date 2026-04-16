SET FOREIGN_KEY_CHECKS = 0;

-- ============================================================
-- 1. ACCOUNT_TYPE
-- ============================================================
INSERT INTO account_type (type_name, description) VALUES
('Tiền mặt', 'Tiền mặt giữ trong ví'),
('Tài khoản ngân hàng', 'Tài khoản thanh toán tại các ngân hàng'),
('Thẻ tín dụng', 'Xài trước trả sau'),
('Ví điện tử', 'Momo, ZaloPay, ViettelPay...'),
('Sổ tiết kiệm', 'Tiền gửi tiết kiệm sinh lời'),
('Đầu tư', 'Chứng khoán, Crypto, Vàng...');

-- ============================================================
-- 2. BUDGET (Các mức ngân sách)
-- ============================================================
INSERT INTO budget (limit_amount, period) VALUES
(5000000, 'monthly'),   -- 5 triệu / tháng
(10000000, 'monthly'),  -- 10 triệu / tháng
(2000000, 'weekly'),    -- 2 triệu / tuần
(500000, 'daily'),      -- 500k / ngày
(50000000, 'yearly'),   -- 50 triệu / năm
(15000000, 'monthly');  -- 15 triệu / tháng

-- ============================================================
-- 3. USER (Người dùng thực tế)
-- ============================================================
INSERT INTO `user` (username, email, password, avatar, user_phone) VALUES
('Nguyễn Bùi Nguyễn', 'nguyen@gmail.com', 'hashed_pwd_123', 'avatar_a.jpg', '0901234567'),
('Trần Thị C', 'thi@gmail.com', 'hashed_pwd_123', 'avatar_b.jpg', '0912345678'),
('Nguyễn Anh Quân', 'quan@gmail.com', 'hashed_pwd_123', 'avatar_c.jpg', '0987654321'),
('Phạm Thị Lan', 'lan@gmail.com', 'hashed_pwd_123', NULL, '0933445566'),
('Nguyễn Tấn Phát', 'phat@gmail.com', 'hashed_pwd_123', 'avatar_e.jpg', NULL),
('Nguyễn Duy Mạnh', 'manh@gmail.com', 'hashed_pwd_123', 'avatar_f.jpg', '0977112233');

-- ============================================================
-- 4. GROUP (Các nhóm chi tiêu chung)
-- ============================================================
INSERT INTO `group` (group_name, description) VALUES
('Phòng trọ sinh viên', 'Nhóm chia tiền nhà, điện nước hàng tháng'),
('Du lịch Đà Lạt 2026', 'Chuyến đi chơi team tháng 5'),
('Ăn trưa công ty', 'Hội mỏ khoét công ty cắn xé nhau hàng ngày'),
('Quỹ Gia đình', 'Chi tiêu chung của hai vợ chồng'),
('Đội bóng sân 7', 'Quỹ duy trì đội bóng cuối tuần'),
('Dự án Freelance', 'Nhóm làm chung dự án outsource');

-- ============================================================
-- 5. USER_GROUP (Thành viên trong nhóm)
-- ============================================================
INSERT INTO user_group (user_id, group_id) VALUES
-- Nhóm 1 (Phòng trọ): A, B, C
(1, 1), (2, 1), (3, 1),
-- Nhóm 2 (Đà Lạt): A, C, D, E
(1, 2), (3, 2), (4, 2), (5, 2),
-- Nhóm 3 (Ăn trưa): B, D, F
(2, 3), (4, 3), (6, 3),
-- Nhóm 4 (Gia đình): A, B (Giả sử A và B là vợ chồng)
(1, 4), (2, 4);

-- ============================================================
-- 6. CATEGORY (Danh mục chi tiêu cá nhân)
-- ============================================================
INSERT INTO category (category_name, icon, budget_id, user_id) VALUES
('Ăn uống', 'food_icon.png', 2, 1),      -- User 1: Ăn uống (Ngân sách 10tr/tháng)
('Di chuyển', 'car_icon.png', 1, 1),      -- User 1: Di chuyển (Ngân sách 5tr/tháng)
('Nhà cửa', 'home_icon.png', 6, 1),       -- User 1: Nhà cửa
('Giải trí', 'movie_icon.png', NULL, 1),  -- User 1: Giải trí (Không đặt ngân sách)
('Ăn uống', 'food_icon.png', 1, 2),       -- User 2: Ăn uống (Ngân sách 5tr/tháng)
('Mua sắm', 'cart_icon.png', NULL, 2),    -- User 2: Mua sắm
('Sức khoẻ', 'health_icon.png', NULL, 3), -- User 3: Sức khoẻ
('Giáo dục', 'book_icon.png', 5, 4),      -- User 4: Giáo dục (Ngân sách 15tr/tháng)
('Ăn uống', 'food_icon.png', NULL, 4);    -- User 4: Ăn uống
-- ============================================================
-- 7. CATEGORY_TYPE (Chi tiết danh mục)
-- ============================================================
INSERT INTO category_type (type_name, description, category_id) VALUES
('Ăn sáng', 'Phở, bún, xôi...', 1),        -- Thuộc 'Ăn uống' của User 1
('Ăn trưa', 'Cơm văn phòng', 1),           -- Thuộc 'Ăn uống' của User 1
('Cafe', 'Trà sữa, cafe bạn bè', 1),       -- Thuộc 'Ăn uống' của User 1
('Đổ xăng', 'Đổ xăng xe máy', 2),          -- Thuộc 'Di chuyển' của User 1
('Grab/Taxi', 'Đi xe công nghệ', 2),       -- Thuộc 'Di chuyển' của User 1
('Tiền thuê nhà', 'Đóng hằng tháng', 3),   -- Thuộc 'Nhà cửa' của User 1
('Điện nước', 'Hoá đơn điện nước', 3),     -- Thuộc 'Nhà cửa' của User 1
('Ăn trưa', 'Cơm công ty', 5),             -- Thuộc 'Ăn uống' của User 2
('Ăn vặt', 'Bánh tráng trộn, chè', 5),     -- Thuộc 'Ăn uống' của User 2
('Quần áo', 'Mua đồ Shopee', 6),           -- Thuộc 'Mua sắm' của User 2
('Khám bệnh', 'Tiền khám định kỳ', 7),     -- Thuộc 'Sức khoẻ' của User 3
('Học phí Tiếng Anh', 'Đóng tại trung tâm', 8), -- Thuộc 'Giáo dục' của User 4
('Cho ny', 'Mua đồ ăn cho ny', 9); -- Thuộc 'Ăn uống' của User 4
-- ============================================================
-- 8. ACCOUNT (Tài khoản của người dùng)
-- Mặc định balance = 0, sẽ được cộng tự động qua trigger Transaction
-- ============================================================
INSERT INTO account (account_name, balance, user_id, acc_type_id) VALUES
('Ví tiền mặt A', 0, 1, 1),       -- Cash (User 1)
('Vietcombank A', 0, 1, 2),       -- Bank (User 1)
('Momo A', 0, 1, 4),              -- Wallet (User 1)
('Ví tiền mặt B', 0, 2, 1),       -- Cash (User 2)
('Techcombank B', 0, 2, 2),       -- Bank (User 2)
('Thẻ tín dụng VIB', 0, 2, 3),    -- Credit (User 2)
('MB Bank C', 0, 3, 2),           -- Bank (User 3)
('ZaloPay D', 0, 4, 4),           -- Wallet (User 4)
('Ví tiền mặt', 0, 4, 4);           -- Wallet (User 4)

-- ============================================================
-- 9. TRANSACTION (Giao dịch thu/chi cá nhân)
-- Khi insert 'income', trigger tự động cộng balance.
-- ============================================================
-- BƯỚC 1: Cấp tiền (Income) để tài khoản có số dư (Vượt qua Trigger kiểm tra số dư)
INSERT INTO `transaction` (note, amount, date, trans_type, account_id) VALUES
('Nhận lương tháng 4', 25000000, '2026-04-05', 'income', 2), -- VCB User 1 + 25tr
('Nạp tiền vào ví', 2000000, '2026-04-06', 'income', 3),     -- Momo User 1 + 2tr
('Rút tiền mặt', 3000000, '2026-04-06', 'income', 1),        -- Cash User 1 + 3tr
('Nhận lương tháng 4', 18000000, '2026-04-05', 'income', 5), -- TCB User 2 + 18tr
('Bố mẹ cho thêm', 5000000, '2026-04-10', 'income', 7),      -- MB User 3 + 5tr
('Được lì xì', 500000, '2026-04-05', 'income', 9);           -- Cash User 4 + 500k

-- BƯỚC 2: Chi tiêu (Expense) - Trigger sẽ tự động trừ số dư
INSERT INTO `transaction` (note, amount, date, trans_type, account_id) VALUES
('Ăn bát phở đầu ngõ', 50000, '2026-04-10', 'expense', 1),   -- User 1 chi tiền mặt
('Đổ xăng', 80000, '2026-04-11', 'expense', 1),              -- User 1 chi tiền mặt
('Thanh toán tiền nhà', 4500000, '2026-04-12', 'expense', 2),-- User 1 chi Bank
('Uống trà sữa', 60000, '2026-04-13', 'expense', 3),         -- User 1 chi Momo
('Mua áo thun Shopee', 250000, '2026-04-14', 'expense', 5),  -- User 2 chi Bank
('Mua bánh tráng', 30000, '2026-04-15', 'expense', 9);       -- User 4 chi tiền mặt

-- ============================================================
-- 10. TRANSACTION_CATEGORY_TYPE (Gán nhãn chi tiết cho giao dịch)
-- Ràng buộc: User của account phải trùng user của category_type
-- ============================================================
INSERT INTO transaction_category_type (transaction_id, cate_type_id) VALUES
(7, 1),  -- Giao dịch 7 (User 1 ăn phở) -> Nhãn 'Ăn sáng' (cate_type_id 1 của User 1)
(8, 4),  -- Giao dịch 8 (User 1 đổ xăng) -> Nhãn 'Đổ xăng' (cate_type_id 4 của User 1)
(9, 6),  -- Giao dịch 9 (User 1 trả tiền nhà) -> Nhãn 'Tiền thuê nhà' (cate_type_id 6 của User 1)
(10, 3),  -- Giao dịch 10 (User 1 uống trà sữa) -> Nhãn 'Cafe' (cate_type_id 3 của User 1)
(11, 10),-- Giao dịch 11 (User 2 mua áo) -> Nhãn 'Quần áo' (cate_type_id 10 của User 2)
(12, 13); -- Giao dịch 12 (User 2 ăn vặt) -> Nhãn 'Ăn vặt' (cate_type_id 9 của User 2)
-- ============================================================
-- 11. EXPENSE (Chi tiêu chung nhóm - Splitwise feature)
-- Ràng buộc: payer phải thuộc group_id
-- ============================================================
INSERT INTO expense (title, note, date, total_amount, group_id, payer_id) VALUES
('Tiền điện tháng 3', 'Hoá đơn điện EVN', '2026-04-05', 900000.00, 1, 1),       -- User 1 trả cho Nhóm 1 (Trọ)
('Tiền nước', 'Thu tiền nước toà nhà', '2026-04-06', 150000.00, 1, 2),          -- User 2 trả cho Nhóm 1 (Trọ)
('Vé xe đi Đà Lạt', 'Vé xe giường nằm 4 người', '2026-04-10', 1600000.00, 2, 3),-- User 3 trả cho Nhóm 2 (Đà Lạt)
('Ăn lẩu mắm', 'Lẩu mắm tối thứ 7', '2026-04-11', 800000.00, 2, 1),             -- User 1 trả cho Nhóm 2 (Đà Lạt)
('Cơm sườn', 'Đặt Now ship tận nơi', '2026-04-15', 210000.00, 3, 2),            -- User 2 trả cho Nhóm 3 (Ăn trưa)
('Sửa đường ống nước', 'Thợ sửa ống', '2026-04-16', 300000.00, 4, 1);           -- User 1 trả cho Nhóm 4 (Gia đình)

-- ============================================================
-- 12. EXPENSE_SPLIT (Chia tiền hoá đơn)
-- TẠM THỜI DROP TRIGGER CHECK_SPLIT_TOTAL ĐỂ INSERT DỮ LIỆU SEED VÌ KHI INSERT NGƯỜI ĐẦU TIÊN VÀO BẢNG CHƯA ĐỦ TOTAL NÊN SẼ LỖI KHÔNG INSERT ĐƯỢC MẤY NGƯỜI SAU
-- ============================================================
DROP TRIGGER IF EXISTS TRG_CHECK_SPLIT_TOTAL;
DROP TRIGGER IF EXISTS TRG_CHECK_SPLIT_TOTAL_UPD;

-- Expense 1 (Điện 900k, chia đều 3 người A,B,C)
INSERT INTO expense_split (expense_id, user_id, amount) VALUES
(1, 1, 300000),
(1, 2, 300000),
(1, 3, 300000),

-- Expense 2 (Nước 150k, chia đều 3 người A,B,C)
(2, 1, 50000),
(2, 2, 50000),
(2, 3, 50000),

-- Expense 3 (Vé xe 1.6tr, 4 người A,C,D,E mỗi người 400k)
(3, 1, 400000),
(3, 3, 400000),
(3, 4, 400000),
(3, 5, 400000),

-- Expense 4 (Lẩu 800k, chia theo tỷ lệ khác nhau)
(4, 1, 200000),
(4, 3, 300000),
(4, 4, 150000),
(4, 5, 150000),

-- Expense 5 (Cơm sườn 210k, 3 người B,D,F mỗi người 70k)
(5, 2, 70000),
(5, 4, 70000),
(5, 6, 70000),

-- Expense 6 (Sửa ống nước 300k, A và B mỗi người chịu một nửa)
(6, 1, 150000),
(6, 2, 150000);

-- KHÔI PHỤC LẠI TRIGGER CHO BẠN
DELIMITER $$
CREATE TRIGGER TRG_CHECK_SPLIT_TOTAL
AFTER INSERT ON expense_split
FOR EACH ROW
BEGIN
    DECLARE v_total DECIMAL(18,2);
    DECLARE v_split_sum DECIMAL(18,2);

    SELECT total_amount INTO v_total FROM expense WHERE expense_id = NEW.expense_id;
    SELECT IFNULL(SUM(amount),0) INTO v_split_sum FROM expense_split WHERE expense_id = NEW.expense_id;

    IF ABS(v_total - v_split_sum) > 0.01 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Tong split phai bang total_amount';
    END IF;
END$$

CREATE TRIGGER TRG_CHECK_SPLIT_TOTAL_UPD
AFTER UPDATE ON expense_split
FOR EACH ROW
BEGIN
    DECLARE v_total DECIMAL(18,2);
    DECLARE v_split_sum DECIMAL(18,2);

    SELECT total_amount INTO v_total FROM expense WHERE expense_id = NEW.expense_id;
    SELECT IFNULL(SUM(amount),0) INTO v_split_sum FROM expense_split WHERE expense_id = NEW.expense_id;

    IF ABS(v_total - v_split_sum) > 0.01 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Tong split phai bang total_amount';
    END IF;
END$$
DELIMITER ;

-- ============================================================
-- 13. DEBT (Ghi nhận nợ sinh ra từ Expense)
-- Ràng buộc: creditor_id != debtor_id
-- ============================================================
INSERT INTO debt (name, amount, expense_id, creditor_id, debtor_id) VALUES
-- Từ Expense 1 (User 1 trả 900k, User 2 và 3 nợ User 1 mỗi người 300k)
('Nợ tiền điện T3', 300000.00, 1, 1, 2),
('Nợ tiền điện T3', 300000.00, 1, 1, 3),

-- Từ Expense 2 (User 2 trả 150k, User 1 và 3 nợ User 2 mỗi người 50k)
('Nợ tiền nước T3', 50000.00, 2, 2, 1),
('Nợ tiền nước T3', 50000.00, 2, 2, 3),

-- Từ Expense 3 (User 3 trả 1.6tr, User 1, 4, 5 nợ User 3 mỗi người 400k)
('Nợ vé xe Đà Lạt', 400000.00, 3, 3, 1),
('Nợ vé xe Đà Lạt', 400000.00, 3, 3, 4),
('Nợ vé xe Đà Lạt', 400000.00, 3, 3, 5),

-- Từ Expense 5 (User 2 trả 210k, User 4, 6 nợ User 2 mỗi người 70k)
('Nợ tiền cơm sườn', 70000.00, 5, 2, 4),
('Nợ tiền cơm sườn', 70000.00, 5, 2, 6);

-- ============================================================
-- 14. SETTLEMENT (Thanh toán nợ)
-- ============================================================
INSERT INTO settlement (date, amount, note, debt_id) VALUES
-- User 2 trả một nửa nợ tiền điện cho User 1 (Nợ 300k, trả trước 150k)
('2026-04-06', 150000.00, 'CK trả trước 1 nửa', 1),
-- User 3 trả đứt nợ tiền điện cho User 1
('2026-04-07', 300000.00, 'Cầm tiền mặt nha', 2),
-- User 1 trả nợ tiền nước cho User 2
('2026-04-08', 50000.00, 'Trả nước T3', 3),
-- User 1 trả tiền vé xe Đà Lạt cho User 3
('2026-04-11', 400000.00, 'Momo nhé', 5),
-- User 4 trả 70k tiền cơm sườn cho User 2
('2026-04-16', 70000.00, 'Trả tiền cơm trưa', 8),
-- User 2 tiếp tục trả nốt 150k tiền điện cho User 1 (Clear nợ)
('2026-04-16', 150000.00, 'Trả nốt tiền điện', 1);

SET FOREIGN_KEY_CHECKS = 1;