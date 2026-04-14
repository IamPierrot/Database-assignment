-- TODO: CAU 1 - Tao bang va du lieu mau (de lam sau)
-- [A] Tao TAT CA bang du lieu da thiet ke (2 diem)
-- TODO: Liet ke day du cac bang theo thiet ke BTL1
-- TODO: Tao PRIMARY KEY cho tung bang
-- TODO: Tao FOREIGN KEY giua cac bang
-- TODO: Them cac rang buoc du lieu (NOT NULL, UNIQUE, CHECK, DEFAULT, ...)
-- TODO: Them cac rang buoc ngu nghia theo de bai
-- TODO: Chi dung TRIGGER cho cac rang buoc KHONG the kiem tra trong CREATE TABLE
-- TODO: Cac rang buoc co the viet bang CHECK/constraint trong CREATE TABLE thi KHONG dung TRIGGER
SET
    FOREIGN_KEY_CHECKS = 0;

-- ============================================================
-- 1. ACCOUNT_TYPE
-- ============================================================
CREATE TABLE
    ACCOUNT_TYPE (
        acc_type_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        type_name VARCHAR(100) NOT NULL,
        description TEXT,
        CONSTRAINT UQ_ACCOUNT_TYPE_Name UNIQUE (type_name)
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 2. BUDGET
-- ============================================================
CREATE TABLE
    BUDGET (
        budget_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        limit_amount DECIMAL(18, 2) NOT NULL,
        period VARCHAR(10) NOT NULL,
        CONSTRAINT CHK_BUDGET_Limit CHECK (limit_amount > 0),
        CONSTRAINT CHK_BUDGET_Period CHECK (
            period IN ('daily', 'weekly', 'monthly', 'yearly')
        )
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 3. CATEGORY
-- ============================================================
CREATE TABLE
    CATEGORY (
        category_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        category_name VARCHAR(100) NOT NULL,
        icon VARCHAR(255),
        budget_id INT DEFAULT NULL,
        CONSTRAINT UQ_CATEGORY_Name UNIQUE (category_name),
        CONSTRAINT FK_CATEGORY_BUDGET FOREIGN KEY (budget_id) REFERENCES BUDGET (budget_id) ON UPDATE CASCADE ON DELETE SET NULL
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 4. CATEGORY_TYPE
-- ============================================================
CREATE TABLE
    CATEGORY_TYPE (
        cate_type_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        type_name VARCHAR(100) NOT NULL,
        description TEXT,
        category_id INT NOT NULL,
        CONSTRAINT UQ_CATEGORY_TYPE_Name UNIQUE (type_name),
        CONSTRAINT FK_CATTYPE_CATEGORY FOREIGN KEY (category_id) REFERENCES CATEGORY (category_id) ON UPDATE CASCADE ON DELETE CASCADE
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 5. USER
-- ============================================================
CREATE TABLE
    `USER` (
        user_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        username VARCHAR(100) NOT NULL,
        email VARCHAR(255) NOT NULL,
        password VARCHAR(255) NOT NULL,
        avatar VARCHAR(500) DEFAULT NULL,
        user_phone VARCHAR(20) DEFAULT NULL,
        CONSTRAINT UQ_USER_Email UNIQUE (email),
        CONSTRAINT UQ_USER_Username UNIQUE (username),
        CONSTRAINT CHK_USER_Email CHECK (email LIKE '%@%.%'),
        CONSTRAINT CHK_USER_Phone CHECK (
            user_phone IS NULL
            OR user_phone REGEXP '^[0-9+\\-\\ ]+$'
        )
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 6. GROUP
-- ============================================================
CREATE TABLE
    `GROUP` (
        group_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        group_name VARCHAR(100) NOT NULL,
        description TEXT,
        CONSTRAINT UQ_GROUP_Name UNIQUE (group_name)
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 7. USER_GROUP  (M:N -- Member_of)
-- ============================================================
CREATE TABLE
    USER_GROUP (
        user_id INT NOT NULL,
        group_id INT NOT NULL,
        joined_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
        PRIMARY KEY (user_id, group_id),
        CONSTRAINT FK_UG_USER FOREIGN KEY (user_id) REFERENCES `USER` (user_id) ON UPDATE CASCADE ON DELETE CASCADE,
        CONSTRAINT FK_UG_GROUP FOREIGN KEY (group_id) REFERENCES `GROUP` (group_id) ON UPDATE CASCADE ON DELETE CASCADE
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 8. EXPENSE
-- ============================================================
CREATE TABLE
    EXPENSE (
        expense_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        title VARCHAR(255) NOT NULL,
        note TEXT,
        date DATE NOT NULL DEFAULT (CURRENT_DATE),
        total_amount DECIMAL(18, 2) NOT NULL,
        group_id INT NOT NULL,
        payer_id INT NOT NULL,
        CONSTRAINT CHK_EXPENSE_Amount CHECK (total_amount > 0),
        CONSTRAINT FK_EXPENSE_GROUP FOREIGN KEY (group_id) REFERENCES `GROUP` (group_id) ON UPDATE CASCADE ON DELETE CASCADE,
        CONSTRAINT FK_EXPENSE_PAYER FOREIGN KEY (payer_id) REFERENCES `USER` (user_id) ON UPDATE CASCADE ON DELETE RESTRICT
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 9. EXPENSE_SPLIT  (M:N -- Split: User splits Expense)
-- ============================================================
CREATE TABLE
    EXPENSE_SPLIT (
        expense_id INT NOT NULL,
        user_id INT NOT NULL,
        amount DECIMAL(18, 2) NOT NULL,
        PRIMARY KEY (expense_id, user_id),
        CONSTRAINT CHK_SPLIT_Amount CHECK (amount > 0),
        CONSTRAINT FK_SPLIT_EXPENSE FOREIGN KEY (expense_id) REFERENCES EXPENSE (expense_id) ON UPDATE CASCADE ON DELETE CASCADE,
        CONSTRAINT FK_SPLIT_USER FOREIGN KEY (user_id) REFERENCES `USER` (user_id) ON UPDATE CASCADE ON DELETE RESTRICT
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 10. DEBT  (Made: Expense 1:N Debt)
-- ============================================================
CREATE TABLE
    DEBT (
        debt_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        name VARCHAR(255) NOT NULL,
        amount DECIMAL(18, 2) NOT NULL,
        expense_id INT NOT NULL,
        creditor_id INT NOT NULL,
        debtor_id INT NOT NULL,
        CONSTRAINT CHK_DEBT_Amount CHECK (amount > 0),
        CONSTRAINT CHK_DEBT_Parties CHECK (creditor_id <> debtor_id),
        CONSTRAINT FK_DEBT_EXPENSE FOREIGN KEY (expense_id) REFERENCES EXPENSE (expense_id) ON UPDATE CASCADE ON DELETE CASCADE,
        CONSTRAINT FK_DEBT_CREDITOR FOREIGN KEY (creditor_id) REFERENCES `USER` (user_id) ON UPDATE CASCADE ON DELETE RESTRICT,
        CONSTRAINT FK_DEBT_DEBTOR FOREIGN KEY (debtor_id) REFERENCES `USER` (user_id) ON UPDATE CASCADE ON DELETE RESTRICT
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 11. SETTLEMENT  (Pay_off: Debt 1:N Settlement)
-- ============================================================
CREATE TABLE
    SETTLEMENT (
        settlement_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        date DATE NOT NULL DEFAULT (CURRENT_DATE),
        amount DECIMAL(18, 2) NOT NULL,
        note TEXT,
        debt_id INT NOT NULL,
        CONSTRAINT CHK_SETTLEMENT_Amount CHECK (amount > 0),
        CONSTRAINT FK_SETTLEMENT_DEBT FOREIGN KEY (debt_id) REFERENCES DEBT (debt_id) ON UPDATE CASCADE ON DELETE CASCADE
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 12. ACCOUNT
-- ============================================================
CREATE TABLE
    ACCOUNT (
        account_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        account_name VARCHAR(100) NOT NULL,
        balance DECIMAL(18, 2) NOT NULL DEFAULT 0.00,
        user_id INT NOT NULL,
        acc_type_id INT NOT NULL,
        CONSTRAINT UQ_ACCOUNT_Name_User UNIQUE (user_id, account_name),
        CONSTRAINT CHK_ACCOUNT_Balance CHECK (balance >= 0),
        CONSTRAINT FK_ACCOUNT_USER FOREIGN KEY (user_id) REFERENCES `USER` (user_id) ON UPDATE CASCADE ON DELETE CASCADE,
        CONSTRAINT FK_ACCOUNT_TYPE FOREIGN KEY (acc_type_id) REFERENCES ACCOUNT_TYPE (acc_type_id) ON UPDATE CASCADE ON DELETE RESTRICT
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 13. TRANSACTION
--     Subtype disjoint: Income Transaction / Expense Transaction
--     trans_type lam discriminator ('income'|'expense')
-- ============================================================
CREATE TABLE
    `TRANSACTION` (
        transaction_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
        note TEXT,
        amount DECIMAL(18, 2) NOT NULL,
        date DATE NOT NULL DEFAULT (CURRENT_DATE),
        trans_type VARCHAR(10) NOT NULL,
        account_id INT NOT NULL,
        CONSTRAINT CHK_TRANS_Amount CHECK (amount > 0),
        CONSTRAINT CHK_TRANS_Type CHECK (trans_type IN ('income', 'expense')),
        CONSTRAINT FK_TRANS_ACCOUNT FOREIGN KEY (account_id) REFERENCES ACCOUNT (account_id) ON UPDATE CASCADE ON DELETE CASCADE
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

-- ============================================================
-- 14. TRANSACTION_CATEGORY_TYPE  (M:N -- Assign)
-- ============================================================
CREATE TABLE
    TRANSACTION_CATEGORY_TYPE (
        transaction_id INT NOT NULL,
        cate_type_id INT NOT NULL,
        PRIMARY KEY (transaction_id, cate_type_id),
        CONSTRAINT FK_TCT_TRANS FOREIGN KEY (transaction_id) REFERENCES `TRANSACTION` (transaction_id) ON UPDATE CASCADE ON DELETE CASCADE,
        CONSTRAINT FK_TCT_CATETYPE FOREIGN KEY (cate_type_id) REFERENCES CATEGORY_TYPE (cate_type_id) ON UPDATE CASCADE ON DELETE CASCADE
    ) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4;

SET
    FOREIGN_KEY_CHECKS = 1;

-- ============================================================
-- TRIGGER 1:
-- Rang buoc: Nguoi tra (payer_id) phai la thanh vien cua Group
-- chua Expense do.
-- ============================================================
CREATE TRIGGER TRG_PAYER_IN_GROUP BEFORE INSERT ON EXPENSE FOR EACH ROW BEGIN IF NOT EXISTS (
    SELECT
        1
    FROM
        USER_GROUP
    WHERE
        user_id = NEW.payer_id
        AND group_id = NEW.group_id
) THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Nguoi tra (payer) phai la thanh vien cua Group nay';

END IF;

END;

CREATE TRIGGER TRG_PAYER_IN_GROUP_UPD BEFORE
UPDATE ON EXPENSE FOR EACH ROW BEGIN IF NOT EXISTS (
    SELECT
        1
    FROM
        USER_GROUP
    WHERE
        user_id = NEW.payer_id
        AND group_id = NEW.group_id
) THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Nguoi tra (payer) phai la thanh vien cua Group nay';

END IF;

END;

-- ============================================================
-- TRIGGER 2:
-- Rang buoc: Nguoi split (EXPENSE_SPLIT.user_id) phai la
-- thanh vien cua Group chua Expense do.
-- ============================================================
CREATE TRIGGER TRG_SPLIT_USER_IN_GROUP BEFORE INSERT ON EXPENSE_SPLIT FOR EACH ROW BEGIN DECLARE v_group_id INT;

SELECT
    group_id INTO v_group_id
FROM
    EXPENSE
WHERE
    expense_id = NEW.expense_id;

IF NOT EXISTS (
    SELECT
        1
    FROM
        USER_GROUP
    WHERE
        user_id = NEW.user_id
        AND group_id = v_group_id
) THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Nguoi split (split participant) phai la thanh vien cua Group nay!';

END IF;

END;

CREATE TRIGGER TRG_SPLIT_USER_IN_GROUP_UPD BEFORE
UPDATE ON EXPENSE_SPLIT FOR EACH ROW BEGIN DECLARE v_group_id INT;

SELECT
    group_id INTO v_group_id
FROM
    EXPENSE
WHERE
    expense_id = NEW.expense_id;

IF NOT EXISTS (
    SELECT
        1
    FROM
        USER_GROUP
    WHERE
        user_id = NEW.user_id
        AND group_id = v_group_id
) THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'nguoi split (split participant) phai la thanh vien cua Group nay!';

END IF;

END;

-- ============================================================
-- TRIGGER 3:
-- Rang buoc: Tong so tien da split phai bang total_amount
-- cua Expense tuong ung (kiem tra sau moi INSERT/UPDATE).
-- ============================================================
CREATE TRIGGER TRG_CHECK_SPLIT_TOTAL AFTER INSERT ON EXPENSE_SPLIT FOR EACH ROW BEGIN DECLARE v_total DECIMAL(18, 2);

DECLARE v_split_sum DECIMAL(18, 2);

SELECT
    total_amount INTO v_total
FROM
    EXPENSE
WHERE
    expense_id = NEW.expense_id;

SELECT
    SUM(amount) INTO v_split_sum
FROM
    EXPENSE_SPLIT
WHERE
    expense_id = NEW.expense_id;

IF ABS(v_total - v_split_sum) > 0.01 THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Tong chia se (split amounts) phai bang Expense.total_amount.';

END IF;

END;

CREATE TRIGGER TRG_CHECK_SPLIT_TOTAL_UPD AFTER
UPDATE ON EXPENSE_SPLIT FOR EACH ROW BEGIN DECLARE v_total DECIMAL(18, 2);

DECLARE v_split_sum DECIMAL(18, 2);

SELECT
    total_amount INTO v_total
FROM
    EXPENSE
WHERE
    expense_id = NEW.expense_id;

SELECT
    SUM(amount) INTO v_split_sum
FROM
    EXPENSE_SPLIT
WHERE
    expense_id = NEW.expense_id;

IF ABS(v_total - v_split_sum) > 0.01 THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Tong chia se (split amounts) phai bang Expense.total_amount.';

END IF;

END;

-- ============================================================
-- TRIGGER 4:
-- Rang buoc: Tong so tien da thanh toan (SETTLEMENT) cho mot
-- Debt khong duoc vuot qua Debt.amount.
-- ============================================================
CREATE TRIGGER TRG_CHECK_SETTLEMENT_OVERFLOW AFTER INSERT ON SETTLEMENT FOR EACH ROW BEGIN DECLARE v_debt_amount DECIMAL(18, 2);

DECLARE v_settled_total DECIMAL(18, 2);

SELECT
    amount INTO v_debt_amount
FROM
    DEBT
WHERE
    debt_id = NEW.debt_id;

SELECT
    SUM(amount) INTO v_settled_total
FROM
    SETTLEMENT
WHERE
    debt_id = NEW.debt_id;

IF v_settled_total > v_debt_amount THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Tong so tien da thanh toan khong duoc vuot qua Debt.amount.';

END IF;

END;

CREATE TRIGGER TRG_CHECK_SETTLEMENT_OVERFLOW_UPD AFTER
UPDATE ON SETTLEMENT FOR EACH ROW BEGIN DECLARE v_debt_amount DECIMAL(18, 2);

DECLARE v_settled_total DECIMAL(18, 2);

SELECT
    amount INTO v_debt_amount
FROM
    DEBT
WHERE
    debt_id = NEW.debt_id;

SELECT
    SUM(amount) INTO v_settled_total
FROM
    SETTLEMENT
WHERE
    debt_id = NEW.debt_id;

IF v_settled_total > v_debt_amount THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Tong so tien da thanh toan khong duoc vuot qua Debt.amount.';

END IF;

END;

-- ============================================================
-- TRIGGER 5:
-- Rang buoc: Khi them TRANSACTION moi, cap nhat balance cua
-- Account tuong ung. Neu la 'expense' thi kiem tra balance du.
-- ============================================================
CREATE TRIGGER TRG_UPDATE_BALANCE_INS BEFORE INSERT ON `TRANSACTION` FOR EACH ROW BEGIN DECLARE v_balance DECIMAL(18, 2);

SELECT
    balance INTO v_balance
FROM
    ACCOUNT
WHERE
    account_id = NEW.account_id;

IF NEW.trans_type = 'expense'
AND v_balance < NEW.amount THEN SIGNAL SQLSTATE '45000'
SET
    message_text = 'Account khong du tien de thuc hien giao dich nay.';

END IF;

END;

-- Trigger 6: Cap nhat balance sau khi them giao dich moi
CREATE TRIGGER TRG_UPDATE_BALANCE_AFTER AFTER INSERT ON `TRANSACTION` FOR EACH ROW BEGIN IF NEW.trans_type = 'income' THEN
UPDATE ACCOUNT
SET
    balance = balance + NEW.amount
WHERE
    account_id = NEW.account_id;

ELSEIF NEW.trans_type = 'expense' THEN
UPDATE ACCOUNT
SET
    balance = balance - NEW.amount
WHERE
    account_id = NEW.account_id;

END IF;

END;

-- ============================================================
-- [B] Tao du lieu mau co y nghia (1 diem)
-- TODO: Chen du lieu cho TAT CA bang
-- TODO: Moi bang co it nhat 5 dong
-- TODO: Du lieu phai hop le voi toan bo PK/FK/CHECK/UNIQUE
-- TODO: Du lieu co tinh thuc te, co lien ket giua cac bang
-- [C] Tu kiem tra truoc khi nop
-- TODO: Chay script tu dau den cuoi khong loi
-- TODO: Kiem tra trigger hoat dong dung truong hop
-- TODO: Kiem tra so dong moi bang >= 5
-- TODO: Chup/ghi log ket qua query minh chung (neu can)