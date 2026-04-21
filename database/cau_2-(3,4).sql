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

DROP PROCEDURE IF EXISTS sp_GetUserExpenseSplitsByGroupAndDate;
DROP PROCEDURE IF EXISTS sp_ThongKeCongNoTheoChuNo;

DELIMITER $$

CREATE PROCEDURE sp_GetUserExpenseSplitsByGroupAndDate(
    IN p_user_id INT,
    IN p_group_id INT,
    IN p_from_date DATE,
    IN p_to_date DATE
)
BEGIN
    SELECT
        u.user_id,
        u.username,
        g.group_id,
        g.group_name,
        e.expense_id,
        e.title AS expense_title,
        e.date AS expense_date,
        e.total_amount,
        payer.username AS payer_name,
        es.amount AS split_amount
    FROM expense_split es
    JOIN expense e ON es.expense_id = e.expense_id
    JOIN `group` g ON e.group_id = g.group_id
    JOIN `user` u ON es.user_id = u.user_id
    JOIN `user` payer ON e.payer_id = payer.user_id
    WHERE es.user_id = p_user_id
      AND e.group_id = p_group_id
      AND e.date BETWEEN p_from_date AND p_to_date
    ORDER BY e.date DESC, es.amount DESC, e.expense_id ASC;
END$$

CREATE PROCEDURE sp_ThongKeCongNoTheoChuNo(
    IN p_creditor_id INT,
    IN p_min_remaining_amount DECIMAL(18,2),
    IN p_from_date DATE,
    IN p_to_date DATE
)
BEGIN
    SELECT
        d.creditor_id,
        creditor.username AS creditor_name,
        d.debtor_id,
        debtor.username AS debtor_name,
        COUNT(d.debt_id) AS total_debt_records,
        SUM(d.amount) AS total_original_amount,
        IFNULL(SUM(sp.total_paid), 0) AS total_paid_amount,
        SUM(d.amount) - IFNULL(SUM(sp.total_paid), 0) AS total_remaining_amount
    FROM debt d
    JOIN `user` creditor ON d.creditor_id = creditor.user_id
    JOIN `user` debtor ON d.debtor_id = debtor.user_id
    LEFT JOIN (
        SELECT debt_id, SUM(amount) AS total_paid
        FROM settlement
        GROUP BY debt_id
    ) sp ON d.debt_id = sp.debt_id
    WHERE d.creditor_id = p_creditor_id
      AND EXISTS (
          SELECT 1
          FROM expense e
          WHERE e.expense_id = d.expense_id
            AND e.date BETWEEN p_from_date AND p_to_date
      )
    GROUP BY d.creditor_id, creditor.username, d.debtor_id, debtor.username
    HAVING SUM(d.amount) - IFNULL(SUM(sp.total_paid), 0) >= p_min_remaining_amount
    ORDER BY total_remaining_amount DESC, debtor_name ASC;
END$$

DELIMITER ;

-- Minh hoa goi thu tuc 2.3
CALL sp_GetUserExpenseSplitsByGroupAndDate(1, 2, '2026-04-01', '2026-04-30');
CALL sp_GetUserExpenseSplitsByGroupAndDate(2, 1, '2026-04-01', '2026-04-30');

CALL sp_ThongKeCongNoTheoChuNo(1, 100000, '2026-04-01', '2026-04-30');
CALL sp_ThongKeCongNoTheoChuNo(2, 1, '2026-04-01', '2026-04-30');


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
-- =====================================================
-- [CASE]
-- =====================================================

-- REAL DATA
SELECT calTotalSpendByUser(1) AS total_spent_user1;
SELECT calUserRemainingDept(2) AS debt_user2;
-- 0
SELECT calTotalSpendByUser(999);
SELECT calUserRemainingDept(999);
SELECT calTotalSpendByUser(NULL);
SELECT calUserRemainingDept(NULL);

-- =====================================================
-- [Checklist bao cao]
-- =====================================================

-- TODO: Chuan bi du lieu minh hoa cho 2 thu tuc va 2 ham
-- TODO: Chuan bi cac truong hop dau vao hop le/khong hop le
-- TODO: Chuan bi script chay lai toan bo phan 2.3 va 2.4

