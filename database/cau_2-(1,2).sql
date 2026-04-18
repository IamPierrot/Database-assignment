-- TODO: CAU 2.1 + 2.2 (Thu tuc + Trigger)

-- =====================================================
-- [2.1 - 1 diem] Viet thu tuc INSERT / UPDATE / DELETE
-- Cho MỘT bang du lieu (chung bang)
-- =====================================================

-- TODO: Chon bang muc tieu cho 3 thu tuc CRUD
-- TODO: Liet ke cac rang buoc can validate truoc khi thao tac
-- TODO: Dinh nghia thong bao loi cu the cho tung loi validate

-- TODO: Tao thu tuc INSERT
-- TODO: Validate du lieu dau vao (vi du: format email, so dien thoai, gia tri > 0, ...)
-- TODO: SIGNAL thong bao loi ro nghia neu du lieu sai
-- TODO: Chen du lieu neu hop le

-- TODO: Tao thu tuc UPDATE
-- TODO: Kiem tra ban ghi ton tai truoc khi sua
-- TODO: Validate du lieu moi truoc khi cap nhat
-- TODO: SIGNAL thong bao loi cu the neu vi pham
-- TODO: Cap nhat du lieu neu hop le

-- TODO: Tao thu tuc DELETE
-- TODO: Xac dinh muc dich xoa du lieu (ly do nghiep vu)
-- TODO: Xac dinh dieu kien DUOC xoa
-- TODO: Xac dinh dieu kien KHONG DUOC xoa
-- TODO: Kiem tra rang buoc lien quan truoc khi xoa
-- TODO: SIGNAL thong bao loi cu the neu khong du dieu kien xoa
-- TODO: Xoa du lieu neu hop le

-- TODO: Du lieu + lenh CALL minh hoa cho 3 thu tuc
-- TODO: Minh hoa ca truong hop thanh cong va that bai (bao loi)

DELIMITER $$

CREATE PROCEDURE sp_InsertUser(
    IN p_username VARCHAR(100),
    IN p_email VARCHAR(255),
    IN p_password VARCHAR(255),
    IN p_phone VARCHAR(20),
    IN p_avatar VARCHAR(500) -- Có thể có hoặc không nếu không thì truyền vào NULL rồi cho user update sau
)
BEGIN
    DECLARE v_clean_user VARCHAR(100);
    DECLARE v_clean_email VARCHAR(255);
    DECLARE v_clean_phone VARCHAR(20);

    SET v_clean_user = TRIM(p_username);
    SET v_clean_email = TRIM(p_email);
    SET v_clean_phone = TRIM(p_phone);


    IF v_clean_user NOT REGEXP '^[a-zA-Z0-9_ ]+$' THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi Validate: Username chỉ được chứa chữ cái không dấu, số, dấu gạch dưới (_) và khoảng trắng.';
    END IF;

    IF LENGTH(v_clean_user) < 2 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Username phải có ít nhất 2 ký tự.';
    END IF;

    IF EXISTS (SELECT 1 FROM `user` WHERE username = v_clean_user) THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi Validate: Username này đã có người sử dụng. Vui lòng chọn tên khác!';
    END IF;

    IF EXISTS (SELECT 1 FROM `user` WHERE email = v_clean_email) THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi Validate: Email này đã được đăng ký cho một tài khoản khác!';
    END IF;

    IF v_clean_email NOT LIKE '%@%.%' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Định dạng Email không hợp lệ.';
    END IF;

    IF LENGTH(v_clean_phone) < 10 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Số điện thoại phải có ít nhất 10 kí tự.';
    END IF;

    IF v_clean_phone NOT REGEXP '^[0-9]+$' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Chỉ được nhập số.';
    END IF;

    IF EXISTS (SELECT 1 FROM `user` WHERE user_phone = v_clean_phone) THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi Validate: Số điện thoại này đã được đăng ký cho một tài khoản khác!';
    END IF;

    IF LENGTH(p_password) < 6 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Mật khẩu phải chứa ít nhất 6 kí tự .';
    END IF;

    IF NOT REGEXP_LIKE(p_password, '[A-Z]', 'c')
       OR NOT REGEXP_LIKE(p_password, '[a-z]', 'c')
       OR p_password NOT REGEXP '[0-9]'
       OR p_password NOT REGEXP '[^a-zA-Z0-9]'
    THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi Validate: Mật khẩu quá yếu! Vui lòng bao gồm ít nhất 1 chữ hoa, 1 chữ thường, 1 số và 1 ký tự đặc biệt.';
    END IF;

    INSERT INTO `user` (username, email, password, user_phone, avatar)
    VALUES (v_clean_user, v_clean_email, p_password, v_clean_phone, p_avatar);

END$$

CREATE PROCEDURE sp_UpdatePassword(
    IN p_user_id INT,
    IN p_new_password VARCHAR(255)
)
BEGIN
    DECLARE v_current_password VARCHAR(255);

    SELECT password INTO v_current_password FROM `user` WHERE user_id = p_user_id;

    IF v_current_password IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy người dùng qua Id.';
    END IF;

    IF p_new_password = v_current_password THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi Validate: Mật khẩu mới không được giống với mật khẩu hiện tại!';
    END IF;

    IF LENGTH(p_new_password) < 6 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Mật khẩu phải có ít nhất 6 ký tự.';
    END IF;

    IF NOT REGEXP_LIKE(p_new_password, '[A-Z]', 'c')
       OR NOT REGEXP_LIKE(p_new_password, '[a-z]', 'c')
       OR p_new_password NOT REGEXP '[0-9]'
       OR p_new_password NOT REGEXP '[^a-zA-Z0-9]'
    THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi Validate: Mật khẩu phải chứa ít nhất 1 chữ HOA, 1 chữ thường, 1 số và 1 ký tự đặc biệt (VD: @, #, !,...).';
    END IF;

    UPDATE `user` SET password = p_new_password WHERE user_id = p_user_id;

END$$

CREATE PROCEDURE sp_UpdateUserAvatar(
    IN p_user_id INT,
    IN p_new_avatar VARCHAR(500) -- Truyền NULL để xóa ảnh hiện tại
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM `user` WHERE user_id = p_user_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy người dùng để cập nhật ảnh.';
    END IF;

    UPDATE `user` SET avatar = p_new_avatar WHERE user_id = p_user_id;
END$$

CREATE PROCEDURE sp_UpdateUserContact(
    IN p_user_id INT,
    IN p_email VARCHAR(255),
    IN p_phone VARCHAR(10)
)
BEGIN
    DECLARE v_clean_email VARCHAR(255);
    DECLARE v_clean_phone VARCHAR(10);

    SET v_clean_email = TRIM(p_email);
    SET v_clean_phone = TRIM(p_phone);

    IF NOT EXISTS (SELECT 1 FROM `user` WHERE user_id = p_user_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy người dùng.';
    END IF;

    IF v_clean_email NOT LIKE '%@%.%' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Định dạng Email không hợp lệ.';
    END IF;

    IF v_clean_phone NOT REGEXP '^[0-9]{10,}$' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Số điện thoại phải là số và có ít nhất 10 chữ số.';
    END IF;

    IF EXISTS (SELECT 1 FROM `user` WHERE email = v_clean_email AND user_id <> p_user_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Email này đã được một người dùng khác sử dụng.';
    END IF;

    IF EXISTS (SELECT 1 FROM `user` WHERE user_phone = v_clean_phone AND user_id <> p_user_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Số điện thoại này đã được một người dùng khác sử dụng.';
    END IF;

    UPDATE `user` SET email = v_clean_email, user_phone = v_clean_phone WHERE user_id = p_user_id;

END$$

DELIMITER $$

CREATE PROCEDURE sp_DeleteUser(
    IN p_user_id INT
)
BEGIN
    DECLARE v_remaining_debt DECIMAL(18,2) DEFAULT 0;

    -- 1. KIỂM TRA TỒN TẠI
    IF NOT EXISTS (SELECT 1 FROM `user` WHERE user_id = p_user_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy người dùng.';
    END IF;

    -- 2. KIỂM TRA SÒNG PHẲNG (Nợ nần)
    SELECT IFNULL(SUM(d.amount - IFNULL(s.total_paid, 0)), 0) INTO v_remaining_debt
    FROM debt d
    LEFT JOIN (
        SELECT debt_id, SUM(amount) as total_paid
        FROM settlement GROUP BY debt_id
    ) s ON d.debt_id = s.debt_id
    WHERE d.creditor_id = p_user_id OR d.debtor_id = p_user_id;

    IF v_remaining_debt > 0.01 THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Lỗi: Người dùng vẫn còn nợ chưa thanh toán, không thể xóa tài khoản.';
    END IF;

    -- ============================================================
    -- 3. BẮT ĐẦU XÓA THEO THỨ TỰ (Từ bảng con đến bảng cha)
    -- ============================================================

    -- Bước 3.1: Xóa liên kết Giao dịch & Danh mục (transaction_category_type)
    -- Cần xóa cái này trước vì nó phụ thuộc vào Transaction
    DELETE tct FROM transaction_category_type tct
    JOIN `transaction` t ON tct.transaction_id = t.transaction_id
    JOIN account a ON t.account_id = a.account_id
    WHERE a.user_id = p_user_id;

    -- Bước 3.2: Xóa Giao dịch (transaction)
    DELETE t FROM `transaction` t
    JOIN account a ON t.account_id = a.account_id
    WHERE a.user_id = p_user_id;

    -- Bước 3.3: Xóa Tài khoản (account)
    DELETE FROM account WHERE user_id = p_user_id;

    -- Bước 3.4: Xóa Loại danh mục chi tiết (category_type)
    DELETE ct FROM category_type ct
    JOIN category c ON ct.category_id = c.category_id
    WHERE c.user_id = p_user_id;

    -- Bước 3.5: Xóa Danh mục chính (category)
    DELETE FROM category WHERE user_id = p_user_id;

    -- Bước 3.6: Xóa các khoản Nợ & Thanh toán nợ (debt & settlement)
    -- Xóa settlement trước để dọn đường cho debt
    DELETE s FROM settlement s
    JOIN debt d ON s.debt_id = d.debt_id
    WHERE d.creditor_id = p_user_id OR d.debtor_id = p_user_id;

    DELETE FROM debt WHERE creditor_id = p_user_id OR debtor_id = p_user_id;

    -- Bước 3.7: Xóa Hóa đơn nhóm & Split (expense & expense_split)
    DELETE FROM expense_split WHERE user_id = p_user_id;
    DELETE FROM expense WHERE payer_id = p_user_id;

    -- Bước 3.8: Xóa liên kết nhóm (user_group)
    DELETE FROM user_group WHERE user_id = p_user_id;

    -- ============================================================
    -- 4. CUỐI CÙNG: XÓA NGƯỜI DÙNG
    -- ============================================================
    DELETE FROM `user` WHERE user_id = p_user_id;

END$$

DELIMITER ;

-- Minh họa

-- -----------------------------------------------------
-- TRƯỜNG HỢP THẤT BẠI: Username chứa ký tự đặc biệt (@)
-- -----------------------------------------------------
CALL sp_InsertUser('nguyen@van', 'van@gmail.com', 'Pass@123', '0901234567', NULL);

-- -----------------------------------------------------
-- TRƯỜNG HỢP THẤT BẠI: Mật khẩu quá yếu (không có chữ hoa)
-- -----------------------------------------------------
CALL sp_InsertUser('binh_tran', 'binh@gmail.com', 'binh@123', '0901234568', NULL);

-- -----------------------------------------------------
-- TRƯỜNG HỢP THÀNH CÔNG
-- -----------------------------------------------------
CALL sp_InsertUser('minh_quan', 'quan123@gmail.com', 'Quan@2026', '0988111222', NULL);
SELECT * FROM user where username = 'minh_quan';

-- -----------------------------------------------------
-- TRƯỜNG HỢP THẤT BẠI: Cập nhật Email đã bị người khác sử dụng
-- -----------------------------------------------------
CALL sp_UpdateUserContact(2, 'quan@gmail.com', '0977123456');
-- -----------------------------------------------------
-- TRƯỜNG HỢP THÀNH CÔNG: Cập nhật số điện thoại mới
-- -----------------------------------------------------
SELECT * FROM user WHERE user_id = 3;
CALL sp_UpdateUserContact(3, 'quan@gmail.com', '0111222333'); -- Không đổi email thì truyền email hiện tại vào.
SELECT * FROM user WHERE user_id = 3;

-- -----------------------------------------------------
-- TRƯỜNG HỢP THẤT BẠI: User 2 còn nợ tiền User 1
-- -----------------------------------------------------
CALL sp_DeleteUser(2);

-- -----------------------------------------------------
-- TRƯỜNG HỢP THÀNH CÔNG:
-- -----------------------------------------------------
SELECT * FROM user;
CALL sp_DeleteUser(7);
SELECT * FROM user;

-- =====================================================
-- [2.2.1 - 0.5 diem] Trigger kiem tra rang buoc nghiep vu
-- =====================================================

-- TODO: Mo ta 1 rang buoc nghiep vu CHI co the kiem tra bang trigger
-- TODO: Liet ke cac thao tac DML co the vi pham (INSERT/UPDATE/DELETE)
-- TODO: Tao trigger truoc/sau cho tung thao tac can kiem tra
-- TODO: SIGNAL thong bao loi cu the khi vi pham rang buoc

-- TODO: Du lieu + lenh minh hoa test trigger 2.2.1
-- TODO: Truong hop hop le
-- TODO: Truong hop vi pham (bao loi dung thong diep)


-- =====================================================
-- [2.2.2 - 0.5 diem] Trigger tinh thuoc tinh dan xuat
-- =====================================================

-- TODO: Chon 1 thuoc tinh dan xuat can duoc cap nhat tu dong
-- TODO: Xac dinh nguon du lieu de tinh thuoc tinh dan xuat
-- TODO: Liet ke cac thao tac DML lam thay doi gia tri dan xuat
-- TODO: Tao trigger dam bao thu tu tinh dung neu phu thuoc thuoc tinh dan xuat khac
-- TODO: Khong gia su san gia tri trung gian neu chua tinh

-- TODO: Du lieu + lenh minh hoa test trigger 2.2.2
-- TODO: Test INSERT
-- TODO: Test UPDATE
-- TODO: Test DELETE (neu co anh huong)


-- =====================================================
-- [Checklist bao cao]
-- =====================================================

-- TODO: Chuan bi script chay lai tu dau den cuoi
-- TODO: Chuan bi script goi thu tuc va trigger test
-- TODO: Chuan bi du lieu minh hoa de trinh bay

