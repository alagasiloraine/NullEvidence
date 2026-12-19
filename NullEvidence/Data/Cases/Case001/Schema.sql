CREATE TABLE Departments (DepartmentId INTEGER PRIMARY KEY, Name TEXT NOT NULL UNIQUE) STRICT;

CREATE TABLE Employees (
    EmployeeId TEXT PRIMARY KEY, FullName TEXT NOT NULL,
    DepartmentId INTEGER NOT NULL REFERENCES Departments,
    JobTitle TEXT NOT NULL, HiredOn TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Employees_Department ON Employees(DepartmentId);

CREATE TABLE Devices (
    DeviceId TEXT PRIMARY KEY, RegisteredTo TEXT NOT NULL REFERENCES Employees,
    DeviceType TEXT NOT NULL, RegisteredAt TEXT NOT NULL, RetiredAt TEXT
) STRICT;
CREATE INDEX IX_Devices_Owner ON Devices(RegisteredTo);

CREATE TABLE EmployeeSchedules (
    ScheduleId INTEGER PRIMARY KEY, EmployeeId TEXT NOT NULL REFERENCES Employees,
    ShiftStart TEXT NOT NULL, ShiftEnd TEXT NOT NULL CHECK (ShiftEnd > ShiftStart),
    Location TEXT NOT NULL, UNIQUE(EmployeeId, ShiftStart)
) STRICT;

CREATE TABLE Documents (
    DocumentId TEXT PRIMARY KEY, Title TEXT NOT NULL, Classification TEXT NOT NULL,
    DepartmentId INTEGER NOT NULL REFERENCES Departments, CreatedAt TEXT NOT NULL
) STRICT;

CREATE TABLE AccessLogs (
    AccessId INTEGER PRIMARY KEY, EmployeeId TEXT NOT NULL REFERENCES Employees,
    DeviceId TEXT REFERENCES Devices, AccessTime TEXT NOT NULL,
    Resource TEXT NOT NULL, Outcome TEXT NOT NULL CHECK (Outcome IN ('Granted', 'Denied'))
) STRICT;
CREATE INDEX IX_AccessLogs_Time ON AccessLogs(AccessTime);
CREATE INDEX IX_AccessLogs_Employee ON AccessLogs(EmployeeId, AccessTime);
CREATE INDEX IX_AccessLogs_Device ON AccessLogs(DeviceId, AccessTime);

CREATE TABLE SecurityLogs (
    EventId INTEGER PRIMARY KEY, EventTime TEXT NOT NULL, EventType TEXT NOT NULL,
    EmployeeId TEXT REFERENCES Employees, DeviceId TEXT REFERENCES Devices,
    AccessId INTEGER REFERENCES AccessLogs, Details TEXT NOT NULL
) STRICT;
CREATE INDEX IX_SecurityLogs_Time ON SecurityLogs(EventTime);

CREATE TABLE SecurityOverrides (
    OverrideId INTEGER PRIMARY KEY, AuthorizedBy TEXT NOT NULL REFERENCES Employees,
    AccessId INTEGER REFERENCES AccessLogs, OverrideTime TEXT NOT NULL, Reason TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Overrides_Author ON SecurityOverrides(AuthorizedBy, OverrideTime);

CREATE TABLE Messages (
    MessageId INTEGER PRIMARY KEY, SenderId TEXT NOT NULL REFERENCES Employees,
    RecipientId TEXT NOT NULL REFERENCES Employees, SentAt TEXT NOT NULL,
    Subject TEXT NOT NULL, Body TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Messages_Sender ON Messages(SenderId, SentAt);
CREATE INDEX IX_Messages_Recipient ON Messages(RecipientId, SentAt);

CREATE TABLE FileTransfers (
    TransferId INTEGER PRIMARY KEY, DocumentId TEXT NOT NULL REFERENCES Documents,
    AccessId INTEGER NOT NULL REFERENCES AccessLogs, TransferTime TEXT NOT NULL,
    Destination TEXT NOT NULL, SizeBytes INTEGER NOT NULL CHECK (SizeBytes >= 0)
) STRICT;
CREATE INDEX IX_Transfers_Access ON FileTransfers(AccessId);
CREATE INDEX IX_Transfers_Time ON FileTransfers(TransferTime);

CREATE TABLE FinancialTransactions (
    TransactionId INTEGER PRIMARY KEY, EmployeeId TEXT NOT NULL REFERENCES Employees,
    Counterparty TEXT NOT NULL, AmountCents INTEGER NOT NULL,
    Currency TEXT NOT NULL CHECK (length(Currency) = 3),
    TransactionTime TEXT NOT NULL, Memo TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Transactions_Employee ON FinancialTransactions(EmployeeId, TransactionTime);

CREATE TABLE ArchivedRecords (
    ArchiveId INTEGER PRIMARY KEY, ArchivedAt TEXT NOT NULL,
    SourceTable TEXT NOT NULL, SourceKey TEXT NOT NULL, OriginalData TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Archive_Source ON ArchivedRecords(SourceTable, SourceKey);
