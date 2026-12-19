CREATE TABLE Employees (
    EmployeeId INTEGER PRIMARY KEY,
    FullName TEXT NOT NULL,
    Department TEXT NOT NULL,
    Position TEXT NOT NULL
) STRICT;

CREATE TABLE Documents (
    DocumentId INTEGER PRIMARY KEY,
    Title TEXT NOT NULL,
    Classification TEXT NOT NULL,
    StorageLocation TEXT NOT NULL,
    Status TEXT NOT NULL
) STRICT;

CREATE TABLE ArchiveAccess (
    AccessId INTEGER PRIMARY KEY,
    EmployeeId INTEGER NOT NULL REFERENCES Employees(EmployeeId),
    AccessTime TEXT NOT NULL,
    Action TEXT NOT NULL CHECK (Action IN ('Entry', 'Exit'))
) STRICT;

CREATE TABLE DocumentActivity (
    ActivityId INTEGER PRIMARY KEY,
    DocumentId INTEGER NOT NULL REFERENCES Documents(DocumentId),
    EmployeeId INTEGER REFERENCES Employees(EmployeeId),
    ActivityTime TEXT NOT NULL,
    Action TEXT NOT NULL,
    Destination TEXT,
    Details TEXT NOT NULL
) STRICT;
