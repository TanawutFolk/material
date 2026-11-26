# ใบ Replacement แบบ Monitor ค้างไอคอน ⛔ กดตะกร้ารับเข้า WH ไม่ได้

| | |
|---|---|
| วันที่พบ | 24 พ.ย. 2026 |
| หน้าจอ | Receive WH Issue Check Sheet Pending (`userControlRecWHPending`) |
| ผู้แจ้ง | พนักงาน WH |
| สถานะ | รอตัดสินใจ (ยังไม่ได้แก้โค้ด และยังไม่ได้แก้ DB) |

## อาการ

หน้า Receive WH Pending มีใบค้างอยู่ 2 ใบ คอลัมน์ STATUS ของทั้งสองใบเป็นไอคอน ⛔ ไม่มีตะกร้าให้กด

| Report No | M-CODE | Invoice | Receive Date | Qty | Report Type |
|---|---|---|---|---|---|
| QA26-0017 | RS251005-TEC | Replacement | 25/09/2026 | 178 | Monitor |
| QA26-0020 | R179S651-SUN | Replacement | 01/10/2026 | 22 | Monitor |

คำถามจากหน้างานคือ Type ควรเป็น Monitor หรือ Receive

## สรุป

- **Type = Monitor ถูกต้องตามกติกาของโปรแกรม** เพราะทั้งสอง M-CODE ไม่อยู่ใน inspection list
- ที่ติด ⛔ เพราะใบ Monitor ไปหาไฟล์ในโฟลเดอร์ `Monitor` ซึ่งไม่มีใครใช้งานจริง ส่วน WH วางเอกสาร Replacement ไว้ที่ `Vender_Inspection_Report` ตามรูปแบบของ Type 1
- มีความเป็นไปได้ว่าใบที่ออกก่อนวันที่ 22 ต.ค. 2026 มีค่า `Receive_WH = 6` ค้างอยู่ ถ้าเป็นแบบนั้น ต่อให้เคลียร์ไฟล์ผ่านแล้วก็ยังกดรับเข้า WH ไม่ได้ (ยังไม่ได้ยืนยันใน DB)

## โปรแกรมกำหนด Report Type อย่างไร

ตอนออกใบที่หน้า Replacement (`ViewsMaterial/ReceiveWH/userControlReplacement.cs:116-127`) โปรแกรมเช็คข้อเดียว คือ M-CODE อยู่ใน `info_mat_inspection_list` ที่ `INUSE = 1` หรือไม่ (`SQLFactory/QAdataSQL.cs:142`)

| เงื่อนไข | Report Type | ไฟล์ที่โปรแกรมไปหา |
|---|---|---|
| อยู่ใน list และ `Keep_Data_Need = 1` | 1 | `KeepDataPath\yyyy\yyyyMMdd_MCODE_Replacement.*` (แยกไฟล์ต่อ lot) |
| อยู่ใน list และ `Keep_Data_Need = 0` | 1 | ไม่ต้องมีไฟล์ (skip) |
| ไม่อยู่ใน list | 2 (Monitor) | `MonitorPath\MCODE.*` (ไฟล์เดียวต่อ M-CODE ไม่มีวันที่ในชื่อ) |

- นามสกุลที่ระบบรับได้คือ `.pdf`, `.xlsx`, `.xlsm` และ `.xls` (`Utilities/DocPreviewCls.cs`)
- `KeepDataPath` = `\\192.168.2.100\15_Document_Scan\Receiving\Vender_Inspection_Report`
- `MonitorPath` = `\\192.168.2.100\12_qa\01_Material\01_Improvement project\03_Pictures for program\Monitor`

ตอนกด ⛔ ที่หน้า Pending (`userControlRecWHPending.cs:140-154`) โปรแกรมจะหาไฟล์ตาม Report Type ด้วยกติกาเดียวกับตารางข้างบน

## สิ่งที่ตรวจพบ

### 1. ทั้งสอง M-CODE ไม่อยู่ในเอกสาร Index

ค้นใน `Index_พี่หนู.xlsx` ครบทั้ง 9 ชีต รวมชีตเก่าที่ซ่อนไว้ ไม่พบทั้ง `R179S651-SUN` และ `RS251005-TEC` จึงได้ Type 2 (Monitor) ถูกตามกติกา

ข้อมูลที่ใช้ประกอบการตัดสินว่าควรเพิ่มเข้า list หรือไม่:
- WH สแกนเอกสาร vendor ของ RS251005-TEC แทบทุก lot มีไฟล์ `yyyyMMdd_RS251005-TEC.pdf` เกือบทุกเดือนของปี 2026
- `RS251002-TEC` ซึ่งเป็นรุ่นพี่น้องกัน เคยอยู่ในชีต `4Jun 25` และ `29-Sep 25` แต่ถูกเอาออกตั้งแต่ชีต `17-Nov-25`

### 2. โฟลเดอร์ Monitor ไม่ได้ใช้งานจริง

ไฟล์ทั้งหมดในโฟลเดอร์ ณ วันที่ 24 พ.ย. 2026:

| ไฟล์ | หมายเหตุ |
|---|---|
| `IJ93.pdf` | ขนาด 103,537 bytes วันที่ 17/09/2025 |
| `R712S003-FSL.pdf` | ขนาดและวันที่เดียวกับไฟล์บน น่าจะเป็นไฟล์ทดสอบ |
| `R712S004-FSL.pdf` | ขนาดและวันที่เดียวกับไฟล์บน น่าจะเป็นไฟล์ทดสอบ |
| `0626-004 - RS251002-TEC.xlsx` | มีเลขนำหน้า โปรแกรมหาไม่เจอ เพราะชื่อต้องเป็น `RS251002-TEC.xlsx` ตรงตัว |
| `Packing\`, `Packing - Copy\` | โฟลเดอร์ |

### 3. ไฟล์เอกสารของสองใบนี้

| Report | ใน `Vender_Inspection_Report\2026` | ใน `Monitor` |
|---|---|---|
| QA26-0017 RS251005-TEC (รับ 25/09) | ✅ `20260925_RS251005-TEC_Replacement.pdf` | ❌ |
| QA26-0020 R179S651-SUN (รับ 01/10) | ❌ (มีแค่ `20260122_R179S651-SUN.pdf` ของเดือน ม.ค.) | ❌ |

ใบ QA26-0017 มีเอกสารแล้ว แต่วางไว้ตามรูปแบบของ Type 1 ส่วนใบ QA26-0020 ยังไม่มีเอกสารของ lot นี้อยู่ที่ไหนเลย

### 4. ใบที่ออกก่อนวันที่ 22 ต.ค. 2026 อาจมี Receive_WH ค้างที่ 6

ก่อน commit `76cb44a` (22 ต.ค. 2026) หน้า Replacement จะตั้งค่าดังนี้เมื่อหาไฟล์ไม่เจอ:
- `Keep_Data = 6`
- `Receive_WH = 6`

หน้า Replacement กรองเฉพาะ `Receive_WH = 8` (`QAdataSQL.cs:424`) ทำให้เกิดปัญหานี้:
1. ไปวางไฟล์และกด ⛔ เคลียร์ผ่านที่หน้า Pending แล้ว `Keep_Data` จะเปลี่ยนเป็น 1
2. แต่ใบจะไม่ขึ้นที่หน้า Replacement จึงกดตะกร้ารับเข้า WH ไม่ได้

สองใบนี้รับของช่วง ก.ย. และ ต.ค. จึงน่าจะออกด้วยโค้ดเก่า แต่ยังไม่ได้ยืนยันใน DB

คำสั่งตรวจ (อ่านอย่างเดียว):

```sql
SELECT b.Report_No, b.Report_Type, b.M_Code, b.Receive_Date, b.Issue_Date, b.Emp_Issue_Report,
       a.Keep_Data, a.Receive_WH, a.Report_Status
FROM db_receive_mat b
JOIN db_report_status a ON a.Report_No = b.Report_No
WHERE b.Report_No IN ('QA26-0017', 'QA26-0020');

SELECT * FROM info_report_type;

SELECT M_CODE, INUSE, Keep_Data_Need
FROM info_mat_inspection_list
WHERE TRIM(M_CODE) IN ('R179S651-SUN', 'RS251005-TEC');
```

คำสั่งหาใบอื่นที่ค้างแบบเดียวกัน:

```sql
SELECT b.Report_No, b.Report_Type, b.M_Code, b.Receive_Date, b.Issue_Date,
       a.Keep_Data, a.Receive_WH, a.Report_Status
FROM db_receive_mat b
JOIN db_report_status a ON a.Report_No = b.Report_No
WHERE (b.Invoice_No = 'Replacement' OR b.Report_Type = 2)
  AND NOT (a.Receive_WH <=> 1)
  AND NOT (a.Report_Status <=> 5)
ORDER BY b.Report_No;
```

## ทางแก้

### แก้เฉพาะหน้า (ไม่ต้องแก้โค้ด)

- **QA26-0017**
  1. Copy `20260925_RS251005-TEC_Replacement.pdf` ไปวางในโฟลเดอร์ `Monitor` โดยตั้งชื่อเป็น `RS251005-TEC.pdf`
  2. กด ⛔ ที่หน้า Pending
- **QA26-0020**: ให้ WH สแกนเอกสารของ lot วันที่ 01/10/2026 มาก่อน แล้วทำแบบเดียวกับใบบน
- **ถ้าพบว่า `Receive_WH = 6`**: ต้องแก้ค่าใน DB เป็น 8 ให้ใบขึ้นที่หน้า Replacement ก่อน การแก้นี้เป็นการเขียนลง production จึงต้องได้รับอนุมัติก่อน

ข้อควรรู้: ไฟล์ในโฟลเดอร์ Monitor ไม่มีวันที่ในชื่อ พอวางครั้งเดียวแล้ว ใบ Replacement ของ M-CODE นั้นทุกใบหลังจากนี้จะผ่านเองโดยไม่ต้องมีเอกสารของ lot นั้น

### แก้ระยะยาว (แนะนำ)

ให้ใบ Monitor ไปหาไฟล์ `KeepDataPath\yyyy\yyyyMMdd_MCODE_Replacement.*` ด้วย ให้ตรงกับที่ WH ทำอยู่จริง และได้การตรวจเอกสารแยกต่อ lot ต้องแก้ 2 จุด:

- `ViewsMaterial/ReceiveWH/userControlReplacement.cs:126`: ตอนออกใบ
- `ViewsMaterial/ReceiveWH/userControlRecWHPending.cs:153`: ตอนกด ⛔ เคลียร์ที่หน้า Pending

## สิ่งที่ต้องตัดสินใจ

- [ ] RS251005-TEC และ R179S651-SUN ควรถูกเพิ่มเข้า Index / inspection list หรือไม่ (ให้ QA หรือคนทำเอกสารตอบ)
- [ ] เช็ค `Receive_WH` ของ QA26-0017 และ QA26-0020 ใน DB
- [ ] เลือกทางแก้: วางไฟล์ในโฟลเดอร์ Monitor หรือแก้โค้ดให้ Monitor หาไฟล์ใน KeepDataPath
- [ ] จัดการไฟล์ทดสอบและไฟล์ที่ตั้งชื่อผิดในโฟลเดอร์ Monitor
