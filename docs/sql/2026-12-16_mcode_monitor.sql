-- =====================================================================
-- RawMat : Mcode Monitor (Report_Type 2 จาก Setting)
-- รันบนฐาน QA ของ RawMat (ฐานเดียวกับ connection "ConnectionStrMysqlQA")
-- ต้องรันก่อนใช้โปรแกรมเวอร์ชันที่มีเมนู Setting > Monitor
--
-- charset/collation ตั้งให้ตรงกับ db_receive_mat (utf8mb4_0900_ai_ci) ถ้าฐานอื่นไม่ตรงให้แก้ตาม
--   SHOW CREATE TABLE db_receive_mat;
-- ถ้าไม่ตรงกัน การ JOIN ด้วย Report_No / M_Code อาจ error "Illegal mix of collations"
-- =====================================================================

-- M-Code ที่ตั้งเป็น Monitor (1 แถวต่อ 1 M-Code)
--   ACTIVE   1 = กำลัง Monitor (ออกใบเป็น Type 2) , 0 = หลุด Monitor แล้ว
--   CYCLE_NO รอบการ Monitor : เปิด Active ใหม่ทุกครั้ง +1 แล้วนับ Good ใหม่จาก 0
CREATE TABLE IF NOT EXISTS `info_mcode_monitor` (
  `ID`              int(11)      NOT NULL AUTO_INCREMENT,
  `M_CODE`          varchar(50)  NOT NULL,
  `ACTIVE`          tinyint(1)   NOT NULL DEFAULT 1,
  `CYCLE_NO`        int(11)      NOT NULL DEFAULT 1,
  `REASON`          varchar(255) DEFAULT NULL,
  `ACTIVE_DATE`     datetime     DEFAULT NULL,
  `ACTIVE_BY`       varchar(20)  DEFAULT NULL,
  `INACTIVE_DATE`   datetime     DEFAULT NULL,
  `INACTIVE_BY`     varchar(20)  DEFAULT NULL,   -- 'AUTO' = ระบบปิดเองเมื่อ Good ครบ 3 ครั้งติดกัน
  `INACTIVE_REASON` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `uq_monitor_mcode` (`M_CODE`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ผลของใบ Monitor ที่ตรวจครบแล้ว (1 แถวต่อ 1 Report) ใบ Replacement ไม่ถูกบันทึก
--   RESULT  GOOD / NG
--   SEQ     จำนวน Good ติดกันนับถึงใบนี้ (NG = 0)
CREATE TABLE IF NOT EXISTS `db_mcode_monitor_result` (
  `ID`          int(11)      NOT NULL AUTO_INCREMENT,
  `REPORT_NO`   varchar(50)  NOT NULL,
  `M_CODE`      varchar(50)  NOT NULL,
  `CYCLE_NO`    int(11)      NOT NULL,
  `RESULT`      varchar(4)   NOT NULL,
  `SEQ`         int(11)      NOT NULL DEFAULT 0,
  `NG_PROCESS`  varchar(255) DEFAULT NULL,
  `RESULT_DATE` datetime     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `uq_monitor_result_report` (`REPORT_NO`),
  KEY `ix_monitor_result_mcode` (`M_CODE`, `CYCLE_NO`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ตรวจว่ามี Report Type 2 ใน info_report_type แล้ว (ระบบเดิมมีอยู่แล้ว ถ้าไม่มีให้เพิ่ม)
-- SELECT * FROM info_report_type;
