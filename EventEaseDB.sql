Use EventEaseDB;
GO

CREATE TABLE Booking (
BookingId INT IDENTITY (1,1) PRIMARY KEY,
VenueId INT NOT NULL,
EventId INT NOT NULL,

BookingStart DATETIME2 NOT NULL, 
BookingEnd DATETIME2 NOT NULL,

CreatedDate DATETIME2 DEFAULT GETDATE(),

Constraint CK_Booking_DateRange
CHECK (BookingEnd >= BookingStart),

Constraint FK_Booking_Venue
FOREIGN KEY (VenueId)
REFERENCES Venue(VenueId)
ON DELETE NO ACTION,

Constraint FK_Booking_Event
FOREIGN KEY (EventId)
REFERENCES Event(EventId)
ON DELETE NO ACTION,
);
GO

CREATE INDEX IX_Booking_VenueId
ON Booking (VenueId);
GO

CREATE INDEX IX_Booking_EventId
ON Booking (EventId)
GO