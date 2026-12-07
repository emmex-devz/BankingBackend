-- Minimal schema (EF will generate similar from models)
CREATE TABLE Accounts (
    Id CHAR(36) NOT NULL PRIMARY KEY,
    AccountNumber VARCHAR(64) NOT NULL UNIQUE,
    OwnerUserId VARCHAR(64) NOT NULL,
    Balance DECIMAL(18,2) NOT NULL,
    CreatedAt DATETIME NOT NULL,
    IsActive BOOLEAN NOT NULL
);

CREATE TABLE Transactions (
    Id CHAR(36) NOT NULL PRIMARY KEY,
    AccountId CHAR(36) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Type INT NOT NULL,
    Reference VARCHAR(128) NULL,
    OccurredAt DATETIME NOT NULL,
    Metadata TEXT NULL,
    CONSTRAINT FK_Transactions_Accounts FOREIGN KEY (AccountId) REFERENCES Accounts(Id)
);
