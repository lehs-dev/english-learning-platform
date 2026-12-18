CREATE TABLE app.AdminInvitations(Id bigint IDENTITY PRIMARY KEY,Inviter uniqueidentifier NOT NULL REFERENCES app.Profiles(UserId),Email nvarchar(256) NOT NULL,Handle nvarchar(40) NOT NULL,DisplayName nvarchar(100) NOT NULL,GroupId bigint NOT NULL REFERENCES app.WorkGroups(Id),GroupStamp binary(8) NOT NULL,Digest char(64) NOT NULL UNIQUE,ExpiresAt datetime2(3) NOT NULL);
GO
ALTER TRIGGER app.InitialAdminGroup ON app.Profiles AFTER INSERT AS
BEGIN
 SET NOCOUNT ON;
 IF (SELECT COUNT(*) FROM app.Profiles WITH(UPDLOCK,HOLDLOCK) WHERE AccountKind='Admin')=1
 INSERT app.AdminGroups(UserId,GroupId) SELECT UserId,1 FROM inserted WHERE AccountKind='Admin';
END;
