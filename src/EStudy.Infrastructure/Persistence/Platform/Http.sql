SET XACT_ABORT ON;
BEGIN TRANSACTION;
CREATE TABLE app.CommandReceipts(
 Actor uniqueidentifier NOT NULL REFERENCES app.Profiles(UserId),
 RequestId uniqueidentifier NOT NULL, Fingerprint binary(32) NOT NULL,
 StatusCode int NOT NULL, Body nvarchar(max) NOT NULL,
 PRIMARY KEY(Actor,RequestId)
);
CREATE TABLE study.DeviceLeases(
 LearnerId uniqueidentifier PRIMARY KEY REFERENCES app.Learners(UserId),
 Browser uniqueidentifier NOT NULL, LeaseId uniqueidentifier NOT NULL, ExpiresAt datetime2 NOT NULL
);
CREATE TABLE study.PlanningOptions(
 Id int PRIMARY KEY CHECK(Id=1), Minutes nvarchar(300) NOT NULL CHECK(ISJSON(Minutes)=1), Stamp rowversion
);
INSERT study.PlanningOptions(Id,Minutes) VALUES (1,N'[30,60,120]');
COMMIT;
