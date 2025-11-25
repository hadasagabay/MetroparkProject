-- טבלת דוחות
CREATE TABLE Reports (
    ReportID NVARCHAR(50) PRIMARY KEY,
    PlateNumber NVARCHAR(20) NOT NULL,
    ViolationType NVARCHAR(50) NOT NULL,
    StreetId NVARCHAR(50) NOT NULL,
    Amount DECIMAL(10,2) NULL,
    StartDateTime DATETIME NULL,
    EndDateTime DATETIME NULL,
    ViolationDateTime DATETIME NULL,
    FreeTextNote NVARCHAR(MAX) NULL,
    ImageCount INT NOT NULL,
    VideoCount INT NOT NULL
);

-- טבלת תמונות
CREATE TABLE Images (
    ImageID INT IDENTITY PRIMARY KEY,
    ReportID NVARCHAR(50) NOT NULL,
    FileName NVARCHAR(255) NOT NULL,
    Type NVARCHAR(50) NOT NULL,
    Path NVARCHAR(500) NOT NULL,
    FOREIGN KEY (ReportID) REFERENCES Reports(ReportID)
);

-- טבלת וידאו
CREATE TABLE Videos (
    VideoID INT IDENTITY PRIMARY KEY,
    ReportID NVARCHAR(50) NOT NULL,
    FileName NVARCHAR(255) NOT NULL,
    URL NVARCHAR(500) NOT NULL,
    Duration INT NOT NULL,
    SequenceNumber INT NOT NULL,
    FOREIGN KEY (ReportID) REFERENCES Reports(ReportID)
);

-- טבלת עבירות קבועות
CREATE TABLE Violations (
    Id NVARCHAR(50) PRIMARY KEY,
    Description NVARCHAR(200)
);

-- טבלת רחובות קבועים
CREATE TABLE Streets (
    Id NVARCHAR(50) PRIMARY KEY,
    Name NVARCHAR(200)
);


INSERT INTO Violations (Id, Description) VALUES ('NoParking', 'חניה אסורה');
INSERT INTO Violations (Id, Description) VALUES ('BlockedArea', 'חסימת אזור');

INSERT INTO Streets (Id, Name) VALUES ('S1', 'רחוב אחד');
INSERT INTO Streets (Id, Name) VALUES ('S2', 'רחוב שתיים');
