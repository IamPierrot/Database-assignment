-- TODO: CAU 2.3 + 2.4 (Thu tuc truy van + Ham)

-- =====================================================
-- [2.3 - 1 diem] Viet 2 thu tuc CHI de hien thi du lieu
-- =====================================================

-- TODO: Thu tuc 1 - Query tu 2 bang tro len
-- TODO: Co JOIN, WHERE, ORDER BY
-- TODO: Tham so dau vao la gia tri trong WHERE
-- TODO: Dat ten thu tuc va tham so ro nghia
-- TODO: Chuan bi lenh CALL minh hoa

-- TODO: Thu tuc 2 - Query aggregate
-- TODO: Co aggregate function, GROUP BY, HAVING, WHERE, ORDER BY
-- TODO: Lien ket tu 2 bang tro len
-- TODO: Tham so dau vao cho WHERE va/hoac HAVING
-- TODO: Co it nhat 1 thu tuc lay du lieu lien quan bang da dung o cau 2.1
-- TODO: Chuan bi lenh CALL minh hoa


-- =====================================================
-- [2.4 - 1 diem] Viet 2 ham
-- =====================================================

-- TODO: Ham 1
-- TODO: Co tham so dau vao va validate tham so
-- TODO: Co IF va/hoac LOOP de tinh toan
-- TODO: Co truy van lay du lieu phuc vu tinh toan
-- TODO: Co su dung con tro (cursor)
-- TODO: Chuan bi lenh SELECT goi ham minh hoa
DELIMITER $$

CREATE FUNCTION calTotalSpendByUser(p_user_id INT)
RETURNS DECIMAL(18,2)
DETERMINISTIC
BEGIN
    DECLARE done INT DEFAULT 0;
    DECLARE v_amount DECIMAL(18,2);
    DECLARE total DECIMAL(18,2) DEFAULT 0;

    DECLARE cur CURSOR FOR
        SELECT amount
        FROM expense_split
        WHERE user_id = p_user_id;

    DECLARE CONTINUE HANDLER FOR NOT FOUND SET done = 1;

    -- kiểm tra input
    IF p_user_id IS NULL THEN
        RETURN 0;
    END IF;

    OPEN cur;

    read_loop: LOOP
        FETCH cur INTO v_amount;
        IF done THEN
            LEAVE read_loop;
        END IF;

        SET total = total + v_amount;
    END LOOP;

    CLOSE cur;

    RETURN total;
END$$

DELIMITER ;
-- TODO: Ham 2
-- TODO: Co tham so dau vao va validate tham so
-- TODO: Co IF va/hoac LOOP de tinh toan
-- TODO: Co truy van lay du lieu phuc vu tinh toan
-- TODO: Co su dung con tro (cursor)
-- TODO: Chuan bi lenh SELECT goi ham minh hoa
DELIMITER $$

CREATE FUNCTION calUserRemainingDept(p_user_id INT)
RETURNS DECIMAL(18,2)
DETERMINISTIC
BEGIN
    DECLARE done INT DEFAULT 0;
    DECLARE v_debt_id INT;
    DECLARE v_debt_amount DECIMAL(18,2);
    DECLARE v_paid DECIMAL(18,2);
    DECLARE total_remaining DECIMAL(18,2) DEFAULT 0;

    DECLARE cur CURSOR FOR
        SELECT debt_id, amount
        FROM debt
        WHERE debtor_id = p_user_id;

    DECLARE CONTINUE HANDLER FOR NOT FOUND SET done = 1;

    -- check input
    IF p_user_id IS NULL THEN
        RETURN 0;
    END IF;

    OPEN cur;

    read_loop: LOOP
        FETCH cur INTO v_debt_id, v_debt_amount;
        IF done THEN
            LEAVE read_loop;
        END IF;

        -- tính tổng đã trả
        SELECT IFNULL(SUM(amount),0)
        INTO v_paid
        FROM settlement
        WHERE debt_id = v_debt_id;

        -- IF logic
        IF v_debt_amount > v_paid THEN
            SET total_remaining = total_remaining + (v_debt_amount - v_paid);
        END IF;

    END LOOP;

    CLOSE cur;

    RETURN total_remaining;
END$$
DELIMITER ;
DELIMITER $$

CREATE PROCEDURE sp_calTotalSpendByUser(IN uid INT)
BEGIN
    SELECT calTotalSpendByUser(uid) AS total_spent;
END$$

DELIMITER ;
DELIMITER $$

CREATE PROCEDURE sp_calUserRemainingDept(IN uid INT)
BEGIN
    SELECT calUserRemainingDept(uid) AS remaining_debt;
END$$

DELIMITER ;
CALL sp_calTotalSpendByUser(1);
CALL sp_calUserRemainingDept(2);
-- =====================================================
-- [CASE]
-- =====================================================

-- REAL DATA
SELECT calTotalSpendByUser(1) AS total_spent_user1;
SELECT calUserRemainingDept(2) AS debt_user2;
CALL sp_calTotalSpendByUser(1);
CALL sp_calUserRemainingDept(2);
-- 0
SELECT calTotalSpendByUser(999);
SELECT calUserRemainingDept(999);
CALL sp_calTotalSpendByUser(999);
CALL sp_calUserRemainingDept(999);
SELECT calTotalSpendByUser(NULL);
SELECT calUserRemainingDept(NULL);
CALL sp_calTotalSpendByUser(NULL);
CALL sp_calUserRemainingDept(NULL);

-- =====================================================
-- [Checklist bao cao]
-- =====================================================

-- TODO: Chuan bi du lieu minh hoa cho 2 thu tuc va 2 ham
-- TODO: Chuan bi cac truong hop dau vao hop le/khong hop le
-- TODO: Chuan bi script chay lai toan bo phan 2.3 va 2.4

