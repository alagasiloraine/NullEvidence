INSERT INTO Employees VALUES
(11, 'Nina Flores', 'Records', 'Records Assistant'),
(12, 'Caleb Torres', 'Finance', 'Finance Officer'),
(13, 'Julia Mendoza', 'Administration', 'Administrative Coordinator');

INSERT INTO Documents VALUES
(201, 'Visitor Register', 'Internal', 'A1', 'Filed'),
(202, 'Quarterly Expense Summary', 'Internal', 'B2', 'On loan'),
(203, 'Payroll Register', 'Confidential', 'C3', 'Filed'),
(204, 'Travel Claims Audit', 'Confidential', 'C4', 'Missing'),
(205, 'Courier Receipts', 'Internal', 'A5', 'Filed'),
(206, 'Meeting Pack', 'Internal', 'B6', 'On loan'),
(207, 'Supplier Agreements', 'Confidential', 'C7', 'Filed');

INSERT INTO ArchiveAccess VALUES
(301, 12, '2026-09-09 16:10', 'Entry'),
(302, 12, '2026-09-09 16:22', 'Exit'),
(303, 11, '2026-09-10 18:12', 'Entry'),
(304, 11, '2026-09-10 18:26', 'Exit'),
(305, 12, '2026-09-10 19:04', 'Entry'),
(306, 12, '2026-09-10 19:23', 'Exit'),
(307, 13, '2026-09-10 19:45', 'Entry'),
(308, 13, '2026-09-10 19:52', 'Exit');

INSERT INTO DocumentActivity VALUES
(401, 202, 12, '2026-09-09 16:15', 'Return', 'B2', 'Summary returned after review.'),
(402, 205, 11, '2026-09-10 18:14', 'Return', 'A5', 'Receipts sorted by date.'),
(403, 204, 11, '2026-09-10 18:18', 'Return', 'C4', 'Original audit folder returned to its assigned shelf.'),
(404, 204, NULL, '2026-09-10 18:20', 'Scan', 'C4', 'Shelf reader confirms the original folder is present.'),
(405, 203, 11, '2026-09-10 18:22', 'Return', 'C3', 'Payroll register returned.'),
(406, 202, 12, '2026-09-10 19:06', 'Checkout', 'Finance', 'Approved overnight loan.'),
(407, 204, 12, '2026-09-10 19:09', 'Open', 'C4', 'Signed hold notice: my duplicate travel claim is under review tomorrow. Original must remain on shelf C4.'),
(408, 204, 12, '2026-09-10 19:13', 'Move', 'Box 8', 'Original placed in the closed claims box inside the archive.'),
(409, 204, 12, '2026-09-10 19:16', 'Return', 'C4', 'Manual declaration: original back on shelf. No physical scan attached.'),
(410, 206, 13, '2026-09-10 19:48', 'Checkout', 'Administration', 'Meeting packets collected for morning delivery.'),
(411, 204, NULL, '2026-09-10 20:15', 'Scan', 'Box 8', 'Inventory exception: original folder tag detected in closed claims box, not on C4.');
