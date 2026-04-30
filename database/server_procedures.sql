-- ============================================================
-- Application procedures used by the ASP.NET server
-- ============================================================

DROP PROCEDURE IF EXISTS sp_GetAccountsByUser;
DROP PROCEDURE IF EXISTS sp_GetAccountById;
DROP PROCEDURE IF EXISTS sp_InsertAccount;
DROP PROCEDURE IF EXISTS sp_UpdateAccount;
DROP PROCEDURE IF EXISTS sp_DeleteAccount;

DROP PROCEDURE IF EXISTS sp_GetTransactionsByUser;
DROP PROCEDURE IF EXISTS sp_GetTransactionById;
DROP PROCEDURE IF EXISTS sp_InsertTransaction;
DROP PROCEDURE IF EXISTS sp_UpdateTransaction;
DROP PROCEDURE IF EXISTS sp_DeleteTransaction;

DELIMITER $$

CREATE PROCEDURE sp_GetAccountsByUser(
    IN p_user_id INT
)
BEGIN
    SELECT a.account_id,
           a.account_name,
           a.balance,
           a.user_id,
           a.acc_type_id,
           at.type_name,
           at.description AS acc_type_description
    FROM account a
    INNER JOIN account_type at ON a.acc_type_id = at.acc_type_id
    WHERE a.user_id = p_user_id
    ORDER BY account_id DESC;
END$$

CREATE PROCEDURE sp_GetAccountById(
    IN p_user_id INT,
    IN p_account_id INT
)
BEGIN
        SELECT a.account_id,
                     a.account_name,
                     a.balance,
                     a.user_id,
                     a.acc_type_id,
                     at.type_name,
                     at.description AS acc_type_description
        FROM account a
        INNER JOIN account_type at ON a.acc_type_id = at.acc_type_id
        WHERE a.user_id = p_user_id
            AND a.account_id = p_account_id
    LIMIT 1;
END$$

CREATE PROCEDURE sp_InsertAccount(
    IN p_user_id INT,
    IN p_account_name VARCHAR(100),
    IN p_acc_type_id INT
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM `user` WHERE user_id = p_user_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy người dùng.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM account
        WHERE user_id = p_user_id
          AND account_name = TRIM(p_account_name)
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Tên tài khoản đã tồn tại.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM account_type WHERE acc_type_id = p_acc_type_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Loại tài khoản không tồn tại.';
    END IF;

    INSERT INTO account (account_name, balance, user_id, acc_type_id)
    VALUES (TRIM(p_account_name), 0.00, p_user_id, p_acc_type_id);

    SELECT LAST_INSERT_ID() AS account_id;
END$$

CREATE PROCEDURE sp_UpdateAccount(
    IN p_user_id INT,
    IN p_account_id INT,
    IN p_account_name VARCHAR(100),
    IN p_acc_type_id INT
)
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM account
        WHERE account_id = p_account_id
          AND user_id = p_user_id
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy tài khoản.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM account
        WHERE user_id = p_user_id
          AND account_name = TRIM(p_account_name)
          AND account_id <> p_account_id
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Tên tài khoản đã tồn tại.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM account_type WHERE acc_type_id = p_acc_type_id) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Loại tài khoản không tồn tại.';
    END IF;

    UPDATE account
    SET account_name = TRIM(p_account_name),
        acc_type_id = p_acc_type_id
    WHERE account_id = p_account_id
      AND user_id = p_user_id;

    SELECT ROW_COUNT() AS affected_rows;
END$$

CREATE PROCEDURE sp_DeleteAccount(
    IN p_user_id INT,
    IN p_account_id INT
)
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM account
        WHERE account_id = p_account_id
          AND user_id = p_user_id
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy tài khoản.';
    END IF;

    DELETE FROM account
    WHERE account_id = p_account_id
      AND user_id = p_user_id;

    SELECT ROW_COUNT() AS affected_rows;
END$$

CREATE PROCEDURE sp_GetTransactionsByUser(
    IN p_user_id INT
)
BEGIN
    SELECT t.transaction_id, t.note, t.amount, t.date, t.trans_type, t.account_id
    FROM `transaction` t
    INNER JOIN account a ON t.account_id = a.account_id
    WHERE a.user_id = p_user_id
    ORDER BY t.date DESC, t.transaction_id DESC;
END$$
CALL sp_GetTransactionsByUser(1);
select *
from budget;
select * from category;
select * from category_type;
select *from transaction;
select  * from transaction_category_type;
CREATE PROCEDURE sp_GetTransactionById(
    IN p_user_id INT,
    IN p_transaction_id INT
)
BEGIN
    SELECT t.transaction_id, t.note, t.amount, t.date, t.trans_type, t.account_id
    FROM `transaction` t
    INNER JOIN account a ON t.account_id = a.account_id
    WHERE t.transaction_id = p_transaction_id
      AND a.user_id = p_user_id
    LIMIT 1;
END$$

CREATE PROCEDURE sp_InsertTransaction(
    IN p_user_id INT,
    IN p_note TEXT,
    IN p_amount DECIMAL(18,2),
    IN p_date DATE,
    IN p_trans_type VARCHAR(10),
    IN p_account_id INT
)
BEGIN
    DECLARE v_balance DECIMAL(18,2);

    IF p_amount <= 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Số tiền phải lớn hơn 0.';
    END IF;

    IF p_trans_type NOT IN ('income', 'expense') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Loại giao dịch không hợp lệ.';
    END IF;

    SELECT balance INTO v_balance
    FROM account
    WHERE account_id = p_account_id
      AND user_id = p_user_id
    LIMIT 1;

    IF v_balance IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy tài khoản.';
    END IF;

    IF p_trans_type = 'expense' AND v_balance < p_amount THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Khong du tien';
    END IF;

    INSERT INTO `transaction` (note, amount, date, trans_type, account_id)
    VALUES (NULLIF(TRIM(p_note), ''), p_amount, COALESCE(p_date, CURRENT_DATE), p_trans_type, p_account_id);

    SELECT LAST_INSERT_ID() AS transaction_id;
END$$

CREATE PROCEDURE sp_UpdateTransaction(
    IN p_user_id INT,
    IN p_transaction_id INT,
    IN p_note TEXT,
    IN p_amount DECIMAL(18,2),
    IN p_date DATE,
    IN p_trans_type VARCHAR(10),
    IN p_account_id INT
)
BEGIN
    DECLARE v_old_account_id INT;
    DECLARE v_old_amount DECIMAL(18,2);
    DECLARE v_old_trans_type VARCHAR(10);
    DECLARE v_old_account_balance DECIMAL(18,2);
    DECLARE v_new_account_balance DECIMAL(18,2);
    DECLARE v_old_effect DECIMAL(18,2);
    DECLARE v_new_effect DECIMAL(18,2);
    DECLARE v_same_account_balance DECIMAL(18,2);

    IF p_amount <= 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Số tiền phải lớn hơn 0.';
    END IF;

    IF p_trans_type NOT IN ('income', 'expense') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi Validate: Loại giao dịch không hợp lệ.';
    END IF;

    SELECT t.account_id, t.amount, t.trans_type
    INTO v_old_account_id, v_old_amount, v_old_trans_type
    FROM `transaction` t
    INNER JOIN account a ON t.account_id = a.account_id
    WHERE t.transaction_id = p_transaction_id
      AND a.user_id = p_user_id
    LIMIT 1;

    IF v_old_account_id IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy giao dịch.';
    END IF;

    SELECT balance INTO v_old_account_balance
    FROM account
    WHERE account_id = v_old_account_id
      AND user_id = p_user_id
    LIMIT 1;

    SELECT balance INTO v_new_account_balance
    FROM account
    WHERE account_id = p_account_id
      AND user_id = p_user_id
    LIMIT 1;

    IF v_new_account_balance IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy tài khoản.';
    END IF;

    SET v_old_effect = IF(v_old_trans_type = 'income', v_old_amount, -v_old_amount);
    SET v_new_effect = IF(p_trans_type = 'income', p_amount, -p_amount);

    IF v_old_account_id = p_account_id THEN
        SET v_same_account_balance = v_old_account_balance - v_old_effect + v_new_effect;
        IF v_same_account_balance < 0 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Khong du tien';
        END IF;
    ELSE
        IF v_old_account_balance - v_old_effect < 0 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Khong du tien';
        END IF;

        IF v_new_account_balance + v_new_effect < 0 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Khong du tien';
        END IF;
    END IF;

    UPDATE `transaction`
    SET note = NULLIF(TRIM(p_note), ''),
        amount = p_amount,
        date = COALESCE(p_date, CURRENT_DATE),
        trans_type = p_trans_type,
        account_id = p_account_id
    WHERE transaction_id = p_transaction_id;

    SELECT ROW_COUNT() AS affected_rows;
END$$

CREATE PROCEDURE sp_DeleteTransaction(
    IN p_user_id INT,
    IN p_transaction_id INT
)
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM `transaction` t
        INNER JOIN account a ON t.account_id = a.account_id
        WHERE t.transaction_id = p_transaction_id
          AND a.user_id = p_user_id
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Lỗi: Không tìm thấy giao dịch.';
    END IF;

    DELETE t
    FROM `transaction` t
    INNER JOIN account a ON t.account_id = a.account_id
    WHERE t.transaction_id = p_transaction_id
      AND a.user_id = p_user_id;

    SELECT ROW_COUNT() AS affected_rows;
END$$

DELIMITER ;