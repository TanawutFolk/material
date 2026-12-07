-- ============================================================================
-- เลิกใช้เครื่องมือ "Vernier Caliper" เปลี่ยนจุดวัดที่ใช้อยู่ไปเป็น "Caliper" แล้วลบออกจาก master
-- ============================================================================
-- ตารางที่ผูกกับชนิดเครื่องมือ (info_equipment_type.Equipment_Type) มี 4 ที่
--   info_regular_equipment.EQUIPMENT_TYPE
--   info_dimension_equipment.EQUIPMENT_TYPE
--   info_function_equipment.EQUIPMENT_TYPE
--   info_equipment_serial.EQUIPMENT_TYPE_ID   (S/N ของเครื่องมือชนิดนั้น)
-- ผลตรวจย้อนหลัง (db_regular_data / db_dimension_data / db_function_data) เก็บ EQUIPMENT_SERIAL_ID
-- ไม่ได้เก็บชนิดเครื่องมือ สคริปต์นี้จึงไม่แตะผลตรวจย้อนหลัง
-- ไม่มี foreign key / trigger / view ที่อ้างถึงสองตารางนี้
--
-- ผลตรวจใน DB ทดสอบ qa_system_tanawut_packing (26 พ.ย. 2026)
--   Vernier Caliper = Equipment_Type 9 , Caliper = 4
--   Vernier Caliper ไม่มี S/N เลย ส่วน Caliper มี 3 ตัว (151855352, B16272968, B23055688)
--   จุดวัดที่ใช้ Vernier Caliper มี 4 จุด อยู่ใน info_dimension_equipment ทั้งหมด
--     RCOMM002-SHI จุด 1, 2 และ RCOMM003-SHI จุด 1, 2
--   หลังเปลี่ยนเป็น Caliper ผู้ตรวจจะเลือก S/N ของ Caliper ได้ (ตอนนี้ Vernier ไม่มี S/N ให้เลือก)
--
-- ความปลอดภัย
--   หา id จากชื่อ ไม่ฝังเลข 9 / 4 เพราะ DB จริงอาจไม่ตรงกับ DB ทดสอบ
--   ถ้าชื่อใดชื่อหนึ่งหาไม่เจอหรือเจอมากกว่า 1 แถว ทุกคำสั่งจะไม่ทำอะไรเลย
--   ถ้า Vernier Caliper ยังมี S/N อยู่ จะเปลี่ยนจุดวัดให้ แต่ "ไม่ลบ" ชนิดเครื่องมือ
--     (ผลตรวจเก่าอาจอ้าง S/N พวกนั้นอยู่ ต้องตัดสินใจก่อนว่าจะย้าย S/N ไป Caliper หรือไม่)
--   ตาราง backup (info_regular_equipment_backup*) ไม่แก้ แค่โชว์ใน BEFORE
--   รันซ้ำได้ : รอบสองจะหา Vernier Caliper ไม่เจอแล้ว ทุกคำสั่งไม่ทำอะไร
--
-- วิธีรัน : เลือก DB ก่อน แล้วรันทั้งไฟล์ใน connection เดียว (ใช้ temporary table)
-- ============================================================================

-- USE `qa_system_tanawut_packing`;
-- USE `qa_system`;

SELECT DATABASE() AS `running_on`;

-- MySQL Workbench เปิด safe update ไว้ จะไม่ยอม UPDATE ด้วยคอลัมน์ที่ไม่ใช่ key ปิดชั่วคราวแล้วคืนค่าตอนจบ
SET @old_safe_updates = @@SQL_SAFE_UPDATES;
SET SQL_SAFE_UPDATES = 0;

SET @vernier = (SELECT IF(COUNT(*) = 1, MIN(`Equipment_Type`), NULL)
                FROM `info_equipment_type` WHERE TRIM(`Equipment_Name`) = 'Vernier Caliper');
SET @caliper = (SELECT IF(COUNT(*) = 1, MIN(`Equipment_Type`), NULL)
                FROM `info_equipment_type` WHERE TRIM(`Equipment_Name`) = 'Caliper');

-- ---------------------------------------------------------------------------
-- BEFORE
-- ---------------------------------------------------------------------------
SELECT @vernier AS `vernier_type_id`, @caliper AS `caliper_type_id`,
       IF(@vernier IS NULL OR @caliper IS NULL,
          'หยุด : หา Vernier Caliper หรือ Caliper ไม่เจอ (หรือเจอซ้ำ) คำสั่งด้านล่างจะไม่ทำอะไร',
          'พร้อมรัน') AS `check`;

SELECT `Equipment_Type`, `Equipment_Name`, `UpdateTime`
FROM `info_equipment_type`
WHERE TRIM(`Equipment_Name`) IN ('Vernier Caliper', 'Caliper');

SELECT s.`ID`, s.`EQUIPMENT_TYPE_ID`, s.`EQUIPMENT_SERIAL`, t.`Equipment_Name`
FROM `info_equipment_serial` s
JOIN `info_equipment_type` t ON t.`Equipment_Type` = s.`EQUIPMENT_TYPE_ID`
WHERE s.`EQUIPMENT_TYPE_ID` IN (@vernier, @caliper)
ORDER BY s.`EQUIPMENT_TYPE_ID`, s.`ID`;

-- จุดวัดที่จะถูกเปลี่ยน (เก็บไว้ใช้โชว์ใน AFTER)
DROP TEMPORARY TABLE IF EXISTS `tmp_vernier_points`;
CREATE TEMPORARY TABLE `tmp_vernier_points` AS
SELECT 'info_regular_equipment' AS `tbl`, `M_CODE`, `POINT_ORDER`, `POINT_NAME`
FROM `info_regular_equipment` WHERE `EQUIPMENT_TYPE` = @vernier AND @caliper IS NOT NULL
UNION ALL
SELECT 'info_dimension_equipment', `M_CODE`, `POINT_ORDER`, `POINT_NAME`
FROM `info_dimension_equipment` WHERE `EQUIPMENT_TYPE` = @vernier AND @caliper IS NOT NULL
UNION ALL
SELECT 'info_function_equipment', `M_CODE`, `POINT_ORDER`, `POINT_NAME`
FROM `info_function_equipment` WHERE `EQUIPMENT_TYPE` = @vernier AND @caliper IS NOT NULL;

SELECT * FROM `tmp_vernier_points` ORDER BY `tbl`, `M_CODE`, `POINT_ORDER`;

-- ผลตรวจย้อนหลังที่อ้าง S/N ของ Vernier Caliper (ถ้ามี จะไม่ลบชนิดเครื่องมือ)
SELECT 'db_regular_data' AS `tbl`, COUNT(*) AS `rows_using_vernier_serial`
FROM `db_regular_data` d JOIN `info_equipment_serial` s ON s.`ID` = d.`EQUIPMENT_SERIAL_ID`
WHERE s.`EQUIPMENT_TYPE_ID` = @vernier
UNION ALL
SELECT 'db_dimension_data', COUNT(*)
FROM `db_dimension_data` d JOIN `info_equipment_serial` s ON s.`ID` = d.`EQUIPMENT_SERIAL_ID`
WHERE s.`EQUIPMENT_TYPE_ID` = @vernier
UNION ALL
SELECT 'db_function_data', COUNT(*)
FROM `db_function_data` d JOIN `info_equipment_serial` s ON s.`ID` = d.`EQUIPMENT_SERIAL_ID`
WHERE s.`EQUIPMENT_TYPE_ID` = @vernier;

-- ตาราง backup (ไม่แก้)
SELECT 'info_regular_equipment_backup' AS `tbl`, COUNT(*) AS `rows_using_vernier`
FROM `info_regular_equipment_backup` WHERE `EQUIPMENT_TYPE` = @vernier
UNION ALL
SELECT 'info_regular_equipment_backup_2', COUNT(*)
FROM `info_regular_equipment_backup_2` WHERE `EQUIPMENT_TYPE` = @vernier;

-- ---------------------------------------------------------------------------
-- CHANGE
-- ---------------------------------------------------------------------------
START TRANSACTION;

UPDATE `info_regular_equipment`
SET `EQUIPMENT_TYPE` = @caliper
WHERE `EQUIPMENT_TYPE` = @vernier AND @caliper IS NOT NULL;

UPDATE `info_dimension_equipment`
SET `EQUIPMENT_TYPE` = @caliper
WHERE `EQUIPMENT_TYPE` = @vernier AND @caliper IS NOT NULL;

UPDATE `info_function_equipment`
SET `EQUIPMENT_TYPE` = @caliper
WHERE `EQUIPMENT_TYPE` = @vernier AND @caliper IS NOT NULL;

-- ลบชนิดเครื่องมือ เฉพาะเมื่อไม่มี S/N และไม่มีจุดวัดไหนใช้อยู่แล้ว
DELETE FROM `info_equipment_type`
WHERE `Equipment_Type` = @vernier
  AND @caliper IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM `info_equipment_serial` s WHERE s.`EQUIPMENT_TYPE_ID` = @vernier)
  AND NOT EXISTS (SELECT 1 FROM `info_regular_equipment` r WHERE r.`EQUIPMENT_TYPE` = @vernier)
  AND NOT EXISTS (SELECT 1 FROM `info_dimension_equipment` m WHERE m.`EQUIPMENT_TYPE` = @vernier)
  AND NOT EXISTS (SELECT 1 FROM `info_function_equipment` f WHERE f.`EQUIPMENT_TYPE` = @vernier);

COMMIT;

-- ---------------------------------------------------------------------------
-- AFTER
-- ---------------------------------------------------------------------------
SELECT `Equipment_Type`, `Equipment_Name`, `UpdateTime`
FROM `info_equipment_type`
WHERE TRIM(`Equipment_Name`) IN ('Vernier Caliper', 'Caliper');

SELECT IF(EXISTS (SELECT 1 FROM `info_equipment_type` WHERE TRIM(`Equipment_Name`) = 'Vernier Caliper'),
          IF(EXISTS (SELECT 1 FROM `info_equipment_serial` WHERE `EQUIPMENT_TYPE_ID` = @vernier),
             'ยังไม่ลบ : Vernier Caliper ยังมี S/N อยู่ ต้องตัดสินใจเรื่อง S/N ก่อน',
             'ยังไม่ลบ : ตรวจดูผลด้านบน'),
          'ลบ Vernier Caliper แล้ว') AS `result`;

-- จุดวัดที่เปลี่ยนแล้ว ควรเป็น Caliper ทุกแถว
SELECT p.`tbl`, p.`M_CODE`, p.`POINT_ORDER`, p.`POINT_NAME`,
       COALESCE(r.`EQUIPMENT_TYPE`, m.`EQUIPMENT_TYPE`, f.`EQUIPMENT_TYPE`) AS `EQUIPMENT_TYPE_NOW`,
       t.`Equipment_Name` AS `Equipment_Name_NOW`
FROM `tmp_vernier_points` p
LEFT JOIN `info_regular_equipment` r
       ON p.`tbl` = 'info_regular_equipment' AND r.`M_CODE` = p.`M_CODE` AND r.`POINT_ORDER` = p.`POINT_ORDER`
LEFT JOIN `info_dimension_equipment` m
       ON p.`tbl` = 'info_dimension_equipment' AND m.`M_CODE` = p.`M_CODE` AND m.`POINT_ORDER` = p.`POINT_ORDER`
LEFT JOIN `info_function_equipment` f
       ON p.`tbl` = 'info_function_equipment' AND f.`M_CODE` = p.`M_CODE` AND f.`POINT_ORDER` = p.`POINT_ORDER`
LEFT JOIN `info_equipment_type` t
       ON t.`Equipment_Type` = COALESCE(r.`EQUIPMENT_TYPE`, m.`EQUIPMENT_TYPE`, f.`EQUIPMENT_TYPE`)
ORDER BY p.`tbl`, p.`M_CODE`, p.`POINT_ORDER`;

-- ต้องเป็น 0 ทุกแถว
SELECT 'info_regular_equipment' AS `tbl`, COUNT(*) AS `still_vernier`
FROM `info_regular_equipment` WHERE `EQUIPMENT_TYPE` = @vernier
UNION ALL
SELECT 'info_dimension_equipment', COUNT(*) FROM `info_dimension_equipment` WHERE `EQUIPMENT_TYPE` = @vernier
UNION ALL
SELECT 'info_function_equipment', COUNT(*) FROM `info_function_equipment` WHERE `EQUIPMENT_TYPE` = @vernier;

DROP TEMPORARY TABLE IF EXISTS `tmp_vernier_points`;
SET SQL_SAFE_UPDATES = @old_safe_updates;
