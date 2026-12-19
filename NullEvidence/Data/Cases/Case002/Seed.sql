INSERT INTO Stations VALUES
(1,'Greyhaven Central','Old Town',NULL,'Interchange'),
(2,'Bell Market','Market Ward',NULL,'Passenger'),
(3,'Lantern Pier','Harbour',NULL,'Passenger and ferry interchange'),
(4,'Westbridge','North Bank',NULL,'Terminus'),
(5,'Orchard Road','South Bank',NULL,'Passenger'),
(6,'Saltworks','Harbour','2026-05-21','Lost property sorting depot'),
(7,'Glass Hill','East Ward',NULL,'Terminus');
INSERT INTO TrainRoutes VALUES (1,'N41',1,4),(2,'N47',1,4),(3,'S32',4,1),(4,'E18',5,7);

-- PassengerId is the shared person index, including staff with commuter passes.
INSERT INTO Passengers VALUES
(101,'Isabelle Navarro','1999-04-09','Community housing auditor'),
(102,'Lucia Navarro','1994-07-18','Florist'),
(103,'Theo Park','1996-08-03','Photojournalist'),
(104,'Mara Ellis','1983-06-12','Conductor'),
(105,'Nico Vale','1991-03-11','Lost property clerk'),
(106,'Rhea Dizon','1988-11-15','Relocation claims officer'),
(107,'Jon Bell','1978-01-08','Station manager'),
(108,'Inez Cho','1998-04-27','Concert pianist'),
(109,'Owen Reed','1984-09-02','Ferry booking agent'),
(110,'Priya Sen','1972-02-03','Railway archivist'),
(111,'Amir Roy','1990-12-17','Cafe owner'),
(112,'Grace Ito','1989-09-16','Conductor');
WITH firsts(n,v) AS (VALUES(0,'Anya'),(1,'Milo'),(2,'Fern'),(3,'Kiran'),(4,'Lena'),(5,'Robin')),
lasts(n,v) AS (VALUES(0,'Shaw'),(1,'Rios'),(2,'Patel'),(3,'Wong'),(4,'Pike'),(5,'Cross'))
INSERT INTO Passengers SELECT 200+6*f.n+l.n, f.v||' '||l.v,
    date('1970-01-01',printf('+%d days',(f.n*3017+l.n*1103)%12500)),
    CASE (f.n+l.n)%4 WHEN 0 THEN 'Teacher' WHEN 1 THEN 'Baker' WHEN 2 THEN 'Carpenter' ELSE 'Designer' END
FROM firsts f CROSS JOIN lasts l;
INSERT INTO RailwayEmployees VALUES
(31,104,'Conductor',1,'2013-11-01'),(32,105,'Property clerk',4,'2020-09-01'),
(33,106,'Relocation claims',3,'2018-05-01'),(34,107,'Station manager',3,'2012-07-01'),
(35,110,'Archivist',6,'2008-08-01'),(36,112,'Conductor',4,'2014-01-01');
INSERT INTO TransitCards SELECT 4000+PassengerId,PassengerId,'2026-01-03',
    CASE WHEN PassengerId IN (SELECT PassengerId FROM RailwayEmployees) THEN 'Staff' ELSE 'Standard' END FROM Passengers;

CREATE TEMP TABLE Days(D INTEGER PRIMARY KEY, Stamp TEXT NOT NULL);
WITH RECURSIVE series(d) AS (VALUES(1) UNION ALL SELECT d+1 FROM series WHERE d<24)
INSERT INTO Days SELECT d,printf('2026-11-%02d',d) FROM series;
WITH stops(n) AS (VALUES(1),(2),(3),(4)), calls AS (
    SELECT D,Stamp,RouteId,n,
        CASE RouteId WHEN 3 THEN 5-n WHEN 4 THEN CASE n WHEN 1 THEN 5 WHEN 2 THEN 1 WHEN 3 THEN 2 ELSE 7 END ELSE n END station,
        datetime(Stamp||CASE RouteId WHEN 1 THEN ' 20:18' WHEN 2 THEN ' 22:18' WHEN 3 THEN ' 08:03' ELSE ' 17:31' END,
        printf('+%d minutes',CASE n WHEN 1 THEN 0 WHEN 2 THEN 9 WHEN 3 THEN 18 ELSE 29 END)) planned
    FROM Days CROSS JOIN TrainRoutes CROSS JOIN stops
)
INSERT INTO TrainSchedules SELECT D*100+RouteId*10+n,RouteId,Stamp,station,n,planned,
    datetime(planned,printf('+%d minutes',CASE WHEN D=21 AND RouteId=2 THEN 0 ELSE (D+RouteId)%3 END)),
    CASE RouteId WHEN 3 THEN '2' WHEN 4 THEN '3' ELSE '1' END FROM calls;

INSERT INTO StaffSchedules SELECT D*100+EmployeeId,EmployeeId,BaseStationId,
    Stamp||' 16:00:00',datetime(Stamp,'+24 hours'),Role FROM Days CROSS JOIN RailwayEmployees
    WHERE EmployeeId<>36 AND (D+EmployeeId)%7 NOT IN (0,1) AND D<>21 AND D<>24;
INSERT INTO StaffSchedules SELECT D*100+EmployeeId,EmployeeId,BaseStationId,Stamp||' 06:00:00',Stamp||' 14:00:00',Role
    FROM Days CROSS JOIN RailwayEmployees WHERE EmployeeId=36 AND D%7 NOT IN (0,1);
INSERT INTO StaffSchedules VALUES
(8031,31,1,'2026-11-21 16:00:00','2026-11-22 00:00:00','N41 and N47'),
(8032,32,4,'2026-11-21 16:00:00','2026-11-22 00:00:00','Terminal returns'),
(8033,33,3,'2026-11-21 14:00:00','2026-11-21 20:00:00','Claims clinic'),
(8034,34,3,'2026-11-21 16:00:00','2026-11-22 00:00:00','Ferry interchange'),
(8035,35,6,'2026-11-21 09:00:00','2026-11-21 17:00:00','Archive returns'),
(8036,35,6,'2026-11-24 08:00:00','2026-11-24 16:00:00','Weekly lost property intake'),
(8037,32,4,'2026-11-24 08:00:00','2026-11-24 16:00:00','Parcel dispatch');

-- Regular commuters travel end-to-end. Incident journeys use a separate ID range.
CREATE TEMP TABLE Trips AS
SELECT a.StopId*100+p.PassengerId%100 AS Trip, p.PassengerId AS Person,
    a.StopId AS StartStop,b.StopId AS EndStop,a.StationId AS Origin,b.StationId AS Destination,
    datetime(a.ActualAt,printf('-%d minutes',3+p.PassengerId%9)) AS Entered,
    datetime(b.ActualAt,printf('+%d minutes',1+p.PassengerId%4)) AS Exited
FROM TrainSchedules a JOIN TrainSchedules b ON b.StopId=a.StopId+3 CROSS JOIN Passengers p
WHERE a.StopOrder=1 AND p.PassengerId>=200 AND p.PassengerId%4=a.RouteId-1
    AND (p.PassengerId+CAST(substr(a.ServiceDate,9) AS INTEGER))%3=0;
INSERT INTO TicketTransactions SELECT Trip*2,4000+Person,Origin,Entered,'Entry',0,NULL FROM Trips;
INSERT INTO TicketTransactions SELECT Trip*2+1,4000+Person,Destination,Exited,'Exit',-325,NULL FROM Trips;
INSERT INTO PassengerJourneys SELECT Trip,Trip*2,StartStop,EndStop,Trip*2+1,printf('C%d',1+Person%3) FROM Trips;
INSERT INTO Messages SELECT D,200+D,201+D,Stamp||' 17:05:00',
    CASE D%3 WHEN 0 THEN 'See you at the market.' WHEN 1 THEN 'Is the concert still on?' ELSE 'Taking the earlier train.' END FROM Days;
INSERT INTO FinancialTransactions SELECT D,200+D,Stamp||' 08:00:00','Greyhaven Rail',-2500,printf('T-%02d',D),'Pass renewal' FROM Days;
INSERT INTO IncidentReports SELECT ShiftId,StationId,EmployeeId,datetime(StartsAt,'+2 hours'),'Handover',
    CASE EmployeeId WHEN 31 THEN 'Carriage count reconciled.' WHEN 32 THEN 'Property bin sealed.' ELSE 'Duty register signed.' END
    FROM StaffSchedules WHERE ShiftId<8000 AND ShiftId%3=1;
INSERT INTO ArchivedRecords SELECT ShiftId,EndsAt,'StaffSchedules',ShiftId,'Signed roster: '||Duty FROM StaffSchedules WHERE ShiftId<8000 AND ShiftId%5=0;
DROP TABLE Trips;
DROP TABLE Days;

INSERT INTO TicketTransactions VALUES
(9001,4101,1,'2026-11-18 20:12:00','Entry',0,NULL),
(9002,4101,4,'2026-11-18 20:50:00','Exit',-325,NULL),
(9003,4101,1,'2026-11-20 22:10:00','Entry',0,NULL),
(9004,4101,4,'2026-11-20 22:51:00','Exit',-325,NULL),
(9005,4103,1,'2026-11-21 20:08:00','Entry',0,NULL),
(9006,4103,4,'2026-11-21 20:52:00','Exit',-325,NULL),
(9007,4108,1,'2026-11-21 22:12:00','Entry',0,NULL),
(9008,4108,4,'2026-11-21 22:49:00','Exit',-325,NULL),
(9009,4101,1,'2026-11-21 22:14:00','Entry',0,NULL),
(9010,4101,6,'2026-11-24 09:13:00','Inventory',0,'LP-44'),
(9011,4201,6,'2026-11-24 09:12:00','Inventory',0,'LP-44'),
(9012,4211,6,'2026-11-24 09:14:00','Inventory',0,'LP-44'),
(9013,4106,3,'2026-11-21 22:31:00','Top-up',2000,NULL);
INSERT INTO PassengerJourneys VALUES
(9101,9001,1811,1814,9002,'C1'),(9102,9003,2021,2024,9004,'C2'),
(9103,9005,2111,2114,9006,'C3'),(9104,9007,2121,2124,9008,'C2'),(9105,9009,2121,2124,NULL,'C2');
INSERT INTO LostAndFound VALUES
(9201,'Blue umbrella','2026-11-19 20:58:00',4,32,NULL,'LP-43','Returned to owner'),
(9202,'Canvas tote with brass clasp, C2','2026-11-21 22:55:00',4,32,4101,'LP-44','Sealed with phone and pass inside'),
(9203,'Green card sleeve','2026-11-21 23:02:00',4,32,4201,'LP-44','Unclaimed'),
(9204,'Coin purse','2026-11-23 20:59:00',4,32,4211,'LP-44','Unclaimed'),
(9205,'Violin score, signed I.C.','2026-11-21 22:56:00',4,32,NULL,'LP-44','Collected by pianist at 23:12');
INSERT INTO MissingPersonReports VALUES
(9301,217,218,'2026-11-04 09:30:00','2026-11-03 20:15:00',1,'Missed connection after rehearsal.','2026-11-04 10:05:00'),
(9302,225,226,'2026-11-19 13:00:00','2026-11-19 08:10:00',4,'Found at relative home.','2026-11-19 14:10:00'),
(9303,101,102,'2026-11-22 06:47:00','2026-11-21 22:14:00',1,'My sister was due at Westbridge at 22:47. We argued about our lease. Her phone was in a bag at the terminus.',NULL);
INSERT INTO WitnessStatements VALUES
(9401,102,'2026-11-22 07:10:00','2026-11-21 22:47:00',4,'I waited outside Westbridge until the staff called about her tote. Theo was there too.'),
(9402,103,'2026-11-22 08:00:00','2026-11-21 20:50:00',4,'I took a picture of her on the platform. That was Friday, not Saturday. On Saturday I took N41 to the concert.'),
(9403,104,'2026-11-22 08:14:00','2026-11-21 22:36:00',3,'A woman carrying a red ledger stepped out of C2 to meet the claims desk. I understood she would be back before departure.'),
(9404,105,'2026-11-22 09:12:00','2026-11-21 22:55:00',4,'I took the tote from the conductor. I sealed the phone and the pass together, then called the emergency contact.'),
(9405,106,'2026-11-22 09:47:00','2026-11-21 20:00:00',3,'I left at eight and never came back. I have not booked a crossing this month. All appointments were at the annex.'),
(9406,107,'2026-11-22 10:15:00','2026-11-21 22:38:00',3,'I waved two people through the interchange with a paper ferry warrant. I wrote down both names on the yellow copy.'),
(9407,108,'2026-11-22 10:41:00','2026-11-21 22:36:00',3,'Isabelle asked me to watch the tote for a minute. I saw her show the conductor a red ledger marked H-17.'),
(9408,109,'2026-11-22 11:06:00','2026-11-21 22:44:00',3,'One passenger boarded. Her escort stayed behind. They had been told the last boat back was cancelled.'),
(9409,110,'2026-11-24 11:00:00','2026-11-24 09:13:00',6,'I counted the contents of LP-44. No members of the public entered the sorting room.'),
(9410,111,'2026-11-22 12:30:00','2026-11-21 22:40:00',3,'I know Rhea from the cafe. She handed the auditor a white warrant, then came back alone for her coat.');
INSERT INTO Messages VALUES
(9501,101,103,'2026-11-18 18:05:00','Please hold the housing story until I compare the signed vouchers. Too many families are listed twice.'),
(9502,103,101,'2026-11-18 18:10:00','My editor wants the pictures tonight. If we wait we lose the front page.'),
(9503,102,101,'2026-11-20 17:06:00','Selling the flat without telling me? Meet me tomorrow at Westbridge. Bring the lease.'),
(9504,101,106,'2026-11-21 14:22:00','Your H-17 register bills the same move twice. I will bring the originals to the Monday hearing at 09:00.'),
(9505,109,106,'2026-11-21 16:15:00','Storm warning posted. Outbound boat only. No return before Tuesday. The island lodge has no telephone.'),
(9506,106,101,'2026-11-21 20:22:00','Change of venue. The H-17 families are signing at Gull House tonight. Step off at Lantern Pier. A launch will bring you straight back.'),
(9507,101,108,'2026-11-21 22:17:00','Are you in C2? I have to meet someone for a minute at the pier.'),
(9508,107,104,'2026-11-21 22:39:00','Warrant W-83 accepted. Do not hold the train.'),
(9509,104,105,'2026-11-21 22:48:00','Another unattended bag in my carriage. Please log it before the relief crew boards.'),
(9510,105,110,'2026-11-23 21:13:00','Batch LP-44 has three passes. Please inventory them together tomorrow.'),
(9511,110,107,'2026-11-24 09:20:00','The press asked about Saltworks. The station closed in May; property sorting never stopped.'),
(9512,102,103,'2026-11-24 10:00:00','You said she was on the platform. Send me the original photo with the date.'),
(9513,106,109,'2026-11-21 16:20:00','Understood: one way only until Tuesday. Reserve W-83 for the visiting auditor. Charge my office.'),
(9514,101,102,'2026-11-21 21:30:00','I am not selling. The housing trust paid twice for one removal. The lease is proof.');
INSERT INTO FinancialTransactions VALUES
(9601,103,'2026-11-21 20:56:00','Westbridge Hall',-4200,'REC-33','Press seat deposit'),
(9602,109,'2026-11-21 21:15:00','Claims office',6500,'W-83','One island crossing'),
(9603,106,'2026-11-19 14:00:00','Hearth Removals',185000,'H-17','Personal referral payment, payable on second invoice'),
(9604,102,'2026-11-20 09:00:00','Housing trust',-185000,'LEASE-2','Annual lease instalment'),
(9605,106,'2026-11-23 09:18:00','Hearth Removals',45000,'H-17','Release bonus after uncontested Monday hearing'),
(9606,107,'2026-11-20 11:10:00','Claims office',6500,'W-82','Reimbursement for cancelled crossing'),
(9607,105,'2026-11-22 08:03:00','Railway Benevolent Fund',12000,'LP-43','Returned instrument award');
INSERT INTO IncidentReports VALUES
(9701,3,34,'2026-11-21 16:00:00','Service notice','No inbound island crossings until 24 November. Outbound traffic ends tonight.'),
(9702,3,34,'2026-11-21 22:38:00','Warrant W-83','Passenger 101 and escort 106 signed at the interchange. Warrant replaces rail exit scan.'),
(9703,4,31,'2026-11-21 22:54:00','Carriage sweep','N47 / C2 empty. One tote and one score surrendered to property clerk.'),
(9704,6,35,'2026-11-24 09:16:00','Property intake','LP-44 contains three passes. Inventory transactions only, no fares.'),
(9705,3,34,'2026-11-24 11:20:00','Harbour dispatch','First supply boat returned with signed welfare slip GH-18. Passenger 101 safe at Gull House, waiting for a passenger boat. No signing session was scheduled.'),
(9706,3,34,'2026-11-23 09:10:00','Hearing minutes','H-17 cleared without challenge. Auditor absent; no red ledger submitted.'),
(9707,3,34,'2026-11-21 22:45:00','Departure manifest','W-83 / passenger 101 embarked alone for Gull House. No return booked.');
INSERT INTO ArchivedRecords VALUES
(9801,'2026-05-21 12:00:00','Stations',6,'Passenger service ended. Sorting depot retained for unclaimed goods.'),
(9802,'2026-11-21 16:21:00','Messages',9513,'Booking W-83 / ordered by passenger 106 for passenger 101. One way. Return suspension acknowledged.'),
(9803,'2026-11-21 17:10:00','FinancialTransactions',9603,'Audit H-17: duplicate move, two invoices signed by claims officer 33. Personal referral not declared.'),
(9804,'2026-11-21 22:40:00','IncidentReports',9702,'Yellow copy W-83: Isabelle Navarro accompanied by Rhea Dizon. Both signatures witnessed by Jon Bell.'),
(9805,'2026-11-22 10:50:00','WitnessStatements',9402,'Original press photograph: 20 November, Westbridge. Published caption incorrectly dated 21 November.'),
(9806,'2026-11-24 09:18:00','LostAndFound',9202,'LP-44 seal intact. Card 4101 removed for inventory, then returned to tote.'),
(9807,'2026-11-24 11:22:00','IncidentReports',9705,'GH-18: Isabelle signed the lodge register on Saturday night. Red ledger H-17 still with her.');
