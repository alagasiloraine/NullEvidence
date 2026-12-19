CREATE TABLE Stations (
    StationId INTEGER PRIMARY KEY, Name TEXT NOT NULL UNIQUE, District TEXT NOT NULL,
    ClosedToPassengersFrom TEXT, CurrentUse TEXT NOT NULL
) STRICT;
CREATE TABLE TrainRoutes (
    RouteId INTEGER PRIMARY KEY, ServiceCode TEXT NOT NULL UNIQUE, OriginId INTEGER NOT NULL REFERENCES Stations,
    TerminusId INTEGER NOT NULL REFERENCES Stations, CHECK (OriginId <> TerminusId)
) STRICT;
CREATE TABLE TrainSchedules (
    StopId INTEGER PRIMARY KEY, RouteId INTEGER NOT NULL REFERENCES TrainRoutes, ServiceDate TEXT NOT NULL,
    StationId INTEGER NOT NULL REFERENCES Stations, StopOrder INTEGER NOT NULL CHECK (StopOrder > 0),
    ScheduledAt TEXT NOT NULL, ActualAt TEXT, Platform TEXT NOT NULL,
    UNIQUE(RouteId, ServiceDate, StopOrder), UNIQUE(RouteId, ServiceDate, StationId)
) STRICT;
CREATE INDEX IX_Stop_Time ON TrainSchedules(StationId, ActualAt);
CREATE TABLE Passengers (
    PassengerId INTEGER PRIMARY KEY, FullName TEXT NOT NULL, BirthDate TEXT NOT NULL, Occupation TEXT NOT NULL
) STRICT;
CREATE TABLE TransitCards (
    CardId INTEGER PRIMARY KEY, PassengerId INTEGER NOT NULL REFERENCES Passengers,
    IssuedOn TEXT NOT NULL, FareClass TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Card_Owner ON TransitCards(PassengerId);
CREATE TABLE TicketTransactions (
    TransactionId INTEGER PRIMARY KEY, CardId INTEGER NOT NULL REFERENCES TransitCards,
    StationId INTEGER NOT NULL REFERENCES Stations, ScannedAt TEXT NOT NULL,
    ScanType TEXT NOT NULL CHECK (ScanType IN ('Entry','Exit','Inventory','Top-up')),
    AmountCents INTEGER NOT NULL, BatchCode TEXT
) STRICT;
CREATE INDEX IX_Ticket_CardTime ON TicketTransactions(CardId, ScannedAt);
CREATE INDEX IX_Ticket_Batch ON TicketTransactions(BatchCode);
CREATE TABLE PassengerJourneys (
    JourneyId INTEGER PRIMARY KEY, EntryId INTEGER NOT NULL UNIQUE REFERENCES TicketTransactions,
    BoardingStopId INTEGER NOT NULL REFERENCES TrainSchedules, ExpectedStopId INTEGER NOT NULL REFERENCES TrainSchedules,
    ExitId INTEGER UNIQUE REFERENCES TicketTransactions, Carriage TEXT NOT NULL,
    CHECK (BoardingStopId <> ExpectedStopId)
) STRICT;
CREATE INDEX IX_Journey_Stop ON PassengerJourneys(BoardingStopId, Carriage);
CREATE TABLE RailwayEmployees (
    EmployeeId INTEGER PRIMARY KEY, PassengerId INTEGER NOT NULL UNIQUE REFERENCES Passengers,
    Role TEXT NOT NULL, BaseStationId INTEGER NOT NULL REFERENCES Stations, HiredOn TEXT NOT NULL
) STRICT;
CREATE TABLE StaffSchedules (
    ShiftId INTEGER PRIMARY KEY, EmployeeId INTEGER NOT NULL REFERENCES RailwayEmployees,
    StationId INTEGER NOT NULL REFERENCES Stations, StartsAt TEXT NOT NULL, EndsAt TEXT NOT NULL,
    Duty TEXT NOT NULL, CHECK (EndsAt > StartsAt), UNIQUE(EmployeeId, StartsAt)
) STRICT;
CREATE TABLE WitnessStatements (
    StatementId INTEGER PRIMARY KEY, WitnessId INTEGER NOT NULL REFERENCES Passengers,
    TakenAt TEXT NOT NULL, ObservedAt TEXT NOT NULL, StationId INTEGER NOT NULL REFERENCES Stations,
    Statement TEXT NOT NULL, CHECK (TakenAt >= ObservedAt)
) STRICT;
CREATE TABLE LostAndFound (
    ItemId INTEGER PRIMARY KEY, Description TEXT NOT NULL, FoundAt TEXT NOT NULL,
    StationId INTEGER NOT NULL REFERENCES Stations, LoggedBy INTEGER NOT NULL REFERENCES RailwayEmployees,
    CardId INTEGER REFERENCES TransitCards, BatchCode TEXT, Disposition TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Item_Batch ON LostAndFound(BatchCode);
CREATE TABLE Messages (
    MessageId INTEGER PRIMARY KEY, SenderId INTEGER NOT NULL REFERENCES Passengers,
    RecipientId INTEGER NOT NULL REFERENCES Passengers, SentAt TEXT NOT NULL, Body TEXT NOT NULL,
    CHECK (SenderId <> RecipientId)
) STRICT;
CREATE INDEX IX_Message_Sender ON Messages(SenderId, SentAt);
CREATE INDEX IX_Message_Recipient ON Messages(RecipientId, SentAt);
CREATE TABLE FinancialTransactions (
    PaymentId INTEGER PRIMARY KEY, PassengerId INTEGER NOT NULL REFERENCES Passengers,
    PostedAt TEXT NOT NULL, Counterparty TEXT NOT NULL, AmountCents INTEGER NOT NULL,
    Reference TEXT NOT NULL, Memo TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Payment_Reference ON FinancialTransactions(Reference);
CREATE TABLE IncidentReports (
    IncidentId INTEGER PRIMARY KEY, StationId INTEGER NOT NULL REFERENCES Stations,
    FiledBy INTEGER NOT NULL REFERENCES RailwayEmployees, OccurredAt TEXT NOT NULL,
    Category TEXT NOT NULL, Narrative TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Incident_Time ON IncidentReports(StationId, OccurredAt);
CREATE TABLE ArchivedRecords (
    ArchiveId INTEGER PRIMARY KEY, ArchivedAt TEXT NOT NULL, SourceTable TEXT NOT NULL,
    SourceKey INTEGER NOT NULL, OriginalData TEXT NOT NULL
) STRICT;
CREATE INDEX IX_Archive_Record ON ArchivedRecords(SourceTable, SourceKey);
CREATE TABLE MissingPersonReports (
    ReportId INTEGER PRIMARY KEY, PassengerId INTEGER NOT NULL REFERENCES Passengers,
    ReporterId INTEGER NOT NULL REFERENCES Passengers, ReportedAt TEXT NOT NULL,
    LastSeenAt TEXT NOT NULL, LastStationId INTEGER NOT NULL REFERENCES Stations,
    Details TEXT NOT NULL, ClosedAt TEXT, CHECK (ReportedAt >= LastSeenAt), CHECK (ClosedAt >= ReportedAt)
) STRICT;
