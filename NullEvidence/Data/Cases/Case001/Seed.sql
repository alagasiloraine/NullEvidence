INSERT INTO Departments VALUES (1,'IT'),(2,'Security'),(3,'Finance'),(4,'Operations'),(5,'Administration');
INSERT INTO Employees VALUES
('EMP001','Adrian Cruz',1,'Systems analyst','2021-06-07'),
('EMP002','Marcus Reyes',2,'Night supervisor','2016-04-11'),
('EMP003','Elena Torres',3,'Budget examiner','2022-11-01'),
('EMP004','Victor Santos',4,'Dispatch lead','2018-01-15'),
('EMP005','Sophia Lim',1,'Asset coordinator','2024-02-05'),
('EMP006','Daniel Ramos',5,'Records clerk','2020-09-21');

INSERT INTO Devices SELECT 'WS-' || substr(EmployeeId,4), EmployeeId, 'Office terminal', HiredOn || ' 09:00:00', NULL FROM Employees;
INSERT INTO Devices VALUES
('L-12','EMP005','Loan tablet','2025-08-10 10:00:00',NULL),
('L-17','EMP005','Loan tablet','2025-08-10 10:10:00',NULL),
('L-19','EMP005','Loan tablet','2025-08-10 10:20:00',NULL),
('D-03','EMP004','Dispatch reader','2025-09-03 11:00:00',NULL),
('D-02','EMP004','Dispatch reader','2024-04-02 12:00:00','2025-09-02 18:00:00');
INSERT INTO Documents VALUES
('A-11','Inventory reconciliation','Internal',1,'2026-08-01 14:15:00'),
('A-12','Night register','Internal',2,'2026-08-04 14:15:00'),
('A-13','Expense book','Restricted',3,'2026-08-07 10:10:00'),
('A-14','Carrier manifests','Internal',4,'2026-08-10 10:00:00'),
('A-15','Equipment loans','Internal',1,'2026-08-12 13:00:00'),
('A-16','Visitor appointments','Internal',5,'2026-08-12 14:00:00'),
('B-08','Board minutes','Restricted',5,'2026-09-02 11:30:00'),
('B-17','Northstar / supplier inquiry','Classified',3,'2026-10-12 16:00:00'),
('B-19','Warehouse lease','Restricted',4,'2026-10-13 15:00:00');

-- Ten prior shifts. Reserve IDs above 8000 for individually authored records.
WITH days(d) AS (VALUES(1),(2),(5),(6),(7),(8),(9),(12),(13),(14)), shifts AS (
 SELECT d, EmployeeId, CAST(substr(EmployeeId,4) AS INTEGER) AS n, Name,
        printf('2026-10-%02d %02d:00:00',d,12+(d+DepartmentId)%4) AS start
 FROM days CROSS JOIN Employees JOIN Departments USING(DepartmentId)
)
INSERT INTO EmployeeSchedules SELECT d*10+n,EmployeeId,start,datetime(start,'+8 hours'),Name FROM shifts;

WITH slots(k) AS (VALUES(1),(2),(3),(4)), visits AS (
 SELECT ScheduleId*10+k AS id, EmployeeId, k, ScheduleId,
 datetime(ShiftStart,printf('+%d minutes',k*94+(ScheduleId*7+k*13)%53)) AS stamp
 FROM EmployeeSchedules CROSS JOIN slots
)
INSERT INTO AccessLogs SELECT id,EmployeeId,'WS-'||substr(EmployeeId,4),stamp,
 CASE k WHEN 1 THEN 'Staff directory' WHEN 2 THEN 'A-1'||substr(EmployeeId,6)
 WHEN 3 THEN 'B-08' ELSE 'Shift handover' END,
 CASE WHEN k=3 AND ScheduleId%5=1 THEN 'Denied' ELSE 'Granted' END FROM visits;

INSERT INTO SecurityLogs SELECT AccessId,AccessTime,'Duty review',EmployeeId,DeviceId,AccessId,
 CASE Outcome WHEN 'Denied' THEN 'Minutes not circulated to this desk' ELSE 'Handover filed' END
 FROM AccessLogs WHERE Outcome='Denied' OR AccessId%20=4;
INSERT INTO FileTransfers SELECT AccessId,Resource,AccessId,datetime(AccessTime,'+2 minutes'),
 'Internal / records vault', 4600+AccessId*13 FROM AccessLogs WHERE AccessId%10=2 AND AccessId%30<>2;
INSERT INTO SecurityOverrides SELECT ScheduleId,'EMP002',NULL,datetime(ShiftStart,'+4 hours'),
 CASE ScheduleId%3 WHEN 0 THEN 'Late parcel collection' WHEN 1 THEN 'Extended meeting' ELSE 'Replacement visitor pass' END
 FROM EmployeeSchedules WHERE EmployeeId='EMP002';
INSERT INTO Messages SELECT ScheduleId,EmployeeId,printf('EMP%03d',1+ScheduleId%10%6),datetime(ShiftStart,'+3 hours'),
 CASE ScheduleId%4 WHEN 0 THEN 'Roster' WHEN 1 THEN 'Expenses' WHEN 2 THEN 'Courier desk' ELSE 'Handover' END,
 CASE ScheduleId%4 WHEN 0 THEN 'Please initial the revised shift sheet.' WHEN 1 THEN 'Meal receipts go in the blue folder.'
 WHEN 2 THEN 'Collection moved to the west lobby.' ELSE 'Leave the signed copy in the tray.' END
 FROM EmployeeSchedules WHERE ScheduleId%7<>0;
INSERT INTO FinancialTransactions SELECT ScheduleId,EmployeeId,
 CASE ScheduleId%3 WHEN 0 THEN 'Port Taxi' WHEN 1 THEN 'Lantern Cafe' ELSE 'Meridian Payroll' END,
 680+ScheduleId*9,'USD',datetime(ShiftStart,'+6 hours'),'Duty allowance / '||ScheduleId
 FROM EmployeeSchedules WHERE ScheduleId%3=0 OR ScheduleId%5=2;
INSERT INTO ArchivedRecords SELECT ScheduleId,ShiftEnd,'EmployeeSchedules',CAST(ScheduleId AS TEXT),
 'Posted roster: '||EmployeeId||' / '||Location FROM EmployeeSchedules WHERE ScheduleId%4=0;

INSERT INTO EmployeeSchedules VALUES
(8101,'EMP001','2026-10-15 16:00:00','2026-10-16 00:00:00','Inventory room'),
(8102,'EMP002','2026-10-15 18:00:00','2026-10-16 02:00:00','West lobby'),
(8103,'EMP003','2026-10-15 15:30:00','2026-10-15 23:30:00','Finance'),
(8104,'EMP004','2026-10-15 16:00:00','2026-10-16 00:00:00','Dispatch'),
(8105,'EMP005','2026-10-15 16:00:00','2026-10-16 00:00:00','Inventory room'),
(8106,'EMP006','2026-10-15 14:00:00','2026-10-15 22:00:00','Records');

INSERT INTO AccessLogs VALUES
(8201,'EMP006','WS-006','2026-10-15 18:42:10','A-16','Granted'),
(8202,'EMP003','WS-003','2026-10-15 19:18:15','B-17','Granted'),
(8203,'EMP004','D-03','2026-10-15 20:31:14','A-14','Granted'),
(8204,'EMP005','WS-005','2026-10-15 21:09:33','A-15','Granted'),
(8205,'EMP002','WS-002','2026-10-15 22:01:09','A-12','Granted'),
(8206,'EMP001','WS-001','2026-10-15 22:34:16','B-08','Denied'),
(8207,'EMP003','WS-003','2026-10-15 23:09:41','A-13','Granted'),
(8208,'EMP006','WS-006','2026-10-15 23:17:50','A-16','Granted'),
(8209,'EMP004','L-17','2026-10-15 23:32:18','A-14','Granted'),
(8210,'EMP005','L-12','2026-10-15 23:42:41','A-15','Granted'),
(8211,'EMP001','L-17','2026-10-15 23:47:00','B-17','Granted'),
(8212,'EMP001','WS-001','2026-10-15 23:48:06','A-11','Granted'),
(8213,'EMP002','WS-002','2026-10-15 23:54:00','A-12','Granted'),
(8214,'EMP006','WS-006','2026-10-15 23:58:03','A-16','Granted');
INSERT INTO FileTransfers VALUES
(8301,'B-17',8202,'2026-10-15 19:22:00','Internal / board escrow',518420),
(8302,'A-13',8207,'2026-10-15 23:11:07','Internal / payroll',40012),
(8303,'A-14',8209,'2026-10-15 23:35:00','External / Grey Gull Freight',19142),
(8304,'B-17',8211,'2026-10-15 23:49:12','External / Arden Quay',518420),
(8305,'A-11',8212,'2026-10-15 23:50:01','Internal / records vault',27213);

INSERT INTO Messages VALUES
(8401,'EMP003','EMP004','2026-10-13 17:31:00','Northstar hearing','The board wants the original invoices for berth 9. Your signature appears on both copies.'),
(8402,'EMP004','EMP003','2026-10-13 17:46:00','Re: Northstar hearing','One was a replacement. Please clear claim 641 before the hearing.'),
(8403,'EMP001','EMP005','2026-10-14 18:21:00','Review','If a third tablet goes missing they will scrap my inventory project. Count them with me tomorrow.'),
(8404,'EMP006','EMP002','2026-10-15 18:44:00','Booking C-71','I cancelled the North Annex courier. Please keep the cancellation slip for my overtime review.'),
(8405,'EMP002','EMP006','2026-10-15 19:11:00','Re: Booking C-71','Already signed the late collection slip. Will strike it out at handover.'),
(8406,'EMP003','EMP006','2026-10-15 19:25:00','Board escrow','Confirm receipt of the sealed board copy. I need a witness after my last reconciliation error.'),
(8407,'EMP006','EMP003','2026-10-15 19:29:00','Re: Board escrow','Board copy received, 518420 bytes. Escrow receipt filed.'),
(8408,'EMP004','EMP005','2026-10-15 21:08:00','Loan desk','D-03 is back in its cradle. I need seventeen for the last manifests.'),
(8409,'EMP005','EMP004','2026-10-15 21:10:00','Re: Loan desk','L-17 signed to you until 23:30. Return it in person; my probation review is tomorrow.'),
(8410,'EMP003','EMP004','2026-10-15 22:03:00','Claim 641','Arden Quay is under review for duplicate billing. No payment until the board meets at 08:00.'),
(8411,'EMP006','EMP003','2026-10-15 23:18:00','Still here','My shift ended at ten. Waiting on the corrected courier sheet so payroll will count the extra hours.'),
(8412,'EMP005','EMP001','2026-10-15 23:36:00','Short one','Stay with the count. I am taking twelve to check the west lobby for the overdue unit.'),
(8413,'EMP005','EMP002','2026-10-15 23:43:00','Odd entry','The paper register says Northstar returned at 23:40. The dispatch tray is empty. I marked it still out.'),
(8414,'EMP002','EMP006','2026-10-15 23:54:10','C-71','No courier arrived. I crossed out the slip. You can close the book now.'),
(8415,'EMP004','EMP006','2026-10-15 23:56:40','Closeout','Use the corrected operator sheet for the night book. The inventory team handled the last tablet job.'),
(8416,'EMP006','EMP004','2026-10-15 23:59:00','Re: Closeout','I filed both versions. We keep the carbon copy until the board signs off.');

INSERT INTO SecurityOverrides VALUES
(8501,'EMP002',NULL,'2026-10-15 18:35:00','C-71 / late courier collection; voided at 23:54, unused'),
(8502,'EMP002',8208,'2026-10-15 23:15:00','Records overtime / visitor book reconciliation'),
(8503,'EMP002',8210,'2026-10-15 23:41:00','Inventory check in west lobby');
INSERT INTO SecurityLogs VALUES
(8601,'2026-10-15 21:12:00','Loan receipt','EMP004','L-17',NULL,'Signed out personally at stores. Due 23:30.'),
(8602,'2026-10-15 22:35:00','Duty review','EMP001','WS-001',8206,'Board minutes not circulated to IT.'),
(8603,'2026-10-15 23:29:00','Departure','EMP003',NULL,NULL,'Finance desk closed. Sealed expense envelope left in tray.'),
(8604,'2026-10-15 23:42:50','Lobby visitor','EMP005','L-12',8210,'Night supervisor witnessed equipment count in lobby until 23:52.'),
(8605,'2026-10-15 23:50:00','Room observation','EMP001','WS-001',8212,'Inventory room recording: Cruz at fixed desk from 23:40 through 23:51. No tablet present.'),
(8606,'2026-10-15 23:51:20','Room observation','EMP004','L-17',8211,'Dispatch room recording: sole occupant Santos held unit L-17 continuously from 23:45 to 23:51. Screen not visible.'),
(8607,'2026-10-15 23:54:30','Visitor book','EMP002',NULL,8213,'No external arrivals since 21:00. Booking C-71 closed unused.'),
(8608,'2026-10-15 23:57:11','Loan receipt','EMP004','L-17',NULL,'Late return at west desk. No intervening borrower.'),
(8609,'2026-10-16 00:04:00','Reconciliation','EMP006','WS-006',8214,'Night book differs from dispatch carbon. Both retained.');

INSERT INTO FinancialTransactions VALUES
(8701,'EMP003','Meridian Payroll',48000,'USD','2026-10-12 15:14:00','Duplicate travel reimbursement'),
(8702,'EMP003','Meridian Payroll',-48000,'USD','2026-10-13 08:12:00','Reversal of 8701'),
(8703,'EMP002','Grey Gull Freight',3500,'USD','2026-10-14 12:12:00','Refund for missed collection C-69'),
(8704,'EMP004','Arden Quay',250000,'USD','2026-10-14 16:05:00','Personal credit / berth 9 / advance AQ-44'),
(8705,'EMP005','Meridian Payroll',-12000,'USD','2026-10-15 13:00:00','Missing equipment deposit'),
(8706,'EMP001','Meridian Payroll',-12000,'USD','2026-10-15 13:01:00','Missing equipment deposit'),
(8707,'EMP006','Port Taxi',3200,'USD','2026-10-15 21:55:00','Late shift voucher'),
(8708,'EMP004','Arden Quay',750000,'USD','2026-10-15 23:52:30','Personal credit / AQ-44 balance, delivery 8304');

INSERT INTO ArchivedRecords VALUES
(8801,'2026-10-15 18:43:00','AccessLogs','8201','Visitor book C-71: appointment cancelled by Records.'),
(8802,'2026-10-15 19:30:00','FileTransfers','8301','Board authorization: internal escrow only. No outside release.'),
(8803,'2026-10-15 22:04:00','FinancialTransactions','8704','AQ-44 remittance: berth 9 advance. Balance conditional on receipt of inquiry before morning hearing.'),
(8804,'2026-10-15 23:40:00','Documents','B-17','Paper return signed by Dispatch: returned 23:40. Margin note added 23:43: still out.'),
(8805,'2026-10-15 23:49:20','AccessLogs','8211','Dispatch carbon / original operator EMP004 / unit L-17 / B-17 / receipt 8304.'),
(8806,'2026-10-15 23:55:10','AccessLogs','8211','Revised operator EMP001 per correction slip signed by EMP004. Original retained in Records.'),
(8807,'2026-10-15 23:58:10','SecurityOverrides','8501','C-71 void. Overtime for records clerk approved.'),
(8808,'2026-10-16 00:03:00','FileTransfers','8303','Grey Gull manifest matched the authorized carrier list.');
