IF DB_ID(N'WorkHive') IS NULL CREATE DATABASE WorkHive;
GO
USE WorkHive;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users (
    user_id INT IDENTITY PRIMARY KEY,
    username NVARCHAR(100) NOT NULL,
    password NVARCHAR(500) NOT NULL,
    email NVARCHAR(256) NOT NULL,
    role NVARCHAR(20) NOT NULL CHECK (role IN ('client', 'freelancer')),
    joinedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Users_Email UNIQUE (email)
);
GO

IF OBJECT_ID(N'dbo.Freelancers', N'U') IS NULL
CREATE TABLE dbo.Freelancers (
    freelancer_id INT PRIMARY KEY REFERENCES dbo.Users(user_id) ON DELETE CASCADE,
    name NVARCHAR(100) NOT NULL,
    description NVARCHAR(2000) NULL,
    profile_pic NVARCHAR(300) NULL,
    language NVARCHAR(80) NOT NULL,
    language_level NVARCHAR(40) NULL,
    portfolio_link NVARCHAR(500) NULL,
    phone NVARCHAR(30) NULL
);
GO

IF OBJECT_ID(N'dbo.Skills', N'U') IS NULL
CREATE TABLE dbo.Skills (
    skill_id INT IDENTITY PRIMARY KEY,
    freelancer_id INT NOT NULL REFERENCES dbo.Freelancers(freelancer_id) ON DELETE CASCADE,
    skill_name NVARCHAR(100) NOT NULL,
    experience_level NVARCHAR(40) NOT NULL
);
GO

IF OBJECT_ID(N'dbo.Jobs', N'U') IS NULL
CREATE TABLE dbo.Jobs (
    job_id INT IDENTITY PRIMARY KEY,
    client_id INT NOT NULL REFERENCES dbo.Users(user_id),
    title NVARCHAR(200) NOT NULL,
    description NVARCHAR(MAX) NOT NULL,
    budget DECIMAL(18,2) NULL CHECK (budget IS NULL OR budget >= 0),
    status NVARCHAR(30) NOT NULL DEFAULT 'Open',
    posted_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

IF OBJECT_ID(N'dbo.SkillsRequired', N'U') IS NULL
CREATE TABLE dbo.SkillsRequired (
    skillRequired_id INT IDENTITY PRIMARY KEY,
    job_id INT NOT NULL REFERENCES dbo.Jobs(job_id) ON DELETE CASCADE,
    skill_name NVARCHAR(100) NOT NULL
);
GO

IF OBJECT_ID(N'dbo.Applications', N'U') IS NULL
CREATE TABLE dbo.Applications (
    app_id INT IDENTITY PRIMARY KEY,
    freelancer_id INT NOT NULL REFERENCES dbo.Freelancers(freelancer_id),
    job_id INT NOT NULL REFERENCES dbo.Jobs(job_id) ON DELETE CASCADE,
    proposal NVARCHAR(MAX) NOT NULL,
    appliedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    status NVARCHAR(30) NOT NULL DEFAULT 'Submitted',
    CONSTRAINT UQ_Applications_FreelancerJob UNIQUE (freelancer_id, job_id)
);
GO

IF COL_LENGTH('dbo.Users', 'password') IS NOT NULL
    ALTER TABLE dbo.Users ALTER COLUMN password NVARCHAR(500) NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Skills_Name' AND object_id = OBJECT_ID('dbo.Skills'))
    CREATE INDEX IX_Skills_Name ON dbo.Skills(skill_name);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SkillsRequired_Name' AND object_id = OBJECT_ID('dbo.SkillsRequired'))
    CREATE INDEX IX_SkillsRequired_Name ON dbo.SkillsRequired(skill_name);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Jobs_Client_Status' AND object_id = OBJECT_ID('dbo.Jobs'))
    CREATE INDEX IX_Jobs_Client_Status ON dbo.Jobs(client_id, status);
GO

IF OBJECT_ID(N'dbo.SavedJobs', N'U') IS NULL
CREATE TABLE dbo.SavedJobs (
    user_id INT NOT NULL REFERENCES dbo.Users(user_id) ON DELETE CASCADE,
    job_id INT NOT NULL REFERENCES dbo.Jobs(job_id) ON DELETE CASCADE,
    saved_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_SavedJobs PRIMARY KEY(user_id, job_id)
);
GO

IF OBJECT_ID(N'dbo.SavedFreelancers', N'U') IS NULL
CREATE TABLE dbo.SavedFreelancers (
    user_id INT NOT NULL REFERENCES dbo.Users(user_id) ON DELETE CASCADE,
    freelancer_id INT NOT NULL REFERENCES dbo.Freelancers(freelancer_id),
    saved_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_SavedFreelancers PRIMARY KEY(user_id, freelancer_id)
);
GO

IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
CREATE TABLE dbo.Notifications (
    notification_id INT IDENTITY PRIMARY KEY,
    user_id INT NOT NULL REFERENCES dbo.Users(user_id) ON DELETE CASCADE,
    message NVARCHAR(500) NOT NULL,
    link NVARCHAR(500) NULL,
    is_read BIT NOT NULL DEFAULT 0,
    created_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Notifications_User_Read_Created' AND object_id=OBJECT_ID('dbo.Notifications'))
    CREATE INDEX IX_Notifications_User_Read_Created ON dbo.Notifications(user_id,is_read,created_at DESC);
GO

IF OBJECT_ID(N'dbo.Contracts', N'U') IS NULL
CREATE TABLE dbo.Contracts (
    contract_id INT IDENTITY PRIMARY KEY,
    job_id INT NOT NULL REFERENCES dbo.Jobs(job_id),
    application_id INT NOT NULL REFERENCES dbo.Applications(app_id),
    client_id INT NOT NULL REFERENCES dbo.Users(user_id),
    freelancer_id INT NOT NULL REFERENCES dbo.Users(user_id),
    status NVARCHAR(30) NOT NULL DEFAULT 'Active',
    started_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    completed_at DATETIME2 NULL,
    CONSTRAINT UQ_Contracts_Application UNIQUE(application_id)
);
GO
IF OBJECT_ID(N'dbo.Milestones', N'U') IS NULL
CREATE TABLE dbo.Milestones (
    milestone_id INT IDENTITY PRIMARY KEY,
    contract_id INT NOT NULL REFERENCES dbo.Contracts(contract_id) ON DELETE CASCADE,
    title NVARCHAR(200) NOT NULL,
    description NVARCHAR(2000) NOT NULL,
    amount DECIMAL(18,2) NOT NULL CHECK(amount >= 0),
    due_date DATETIME2 NOT NULL,
    status NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    created_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
IF OBJECT_ID(N'dbo.Deliverables', N'U') IS NULL
CREATE TABLE dbo.Deliverables (
    deliverable_id INT IDENTITY PRIMARY KEY,
    milestone_id INT NOT NULL REFERENCES dbo.Milestones(milestone_id) ON DELETE CASCADE,
    message NVARCHAR(4000) NOT NULL,
    file_path NVARCHAR(500) NULL,
    submitted_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
IF OBJECT_ID(N'dbo.RevisionRequests', N'U') IS NULL
CREATE TABLE dbo.RevisionRequests (
    revision_request_id INT IDENTITY PRIMARY KEY,
    milestone_id INT NOT NULL REFERENCES dbo.Milestones(milestone_id) ON DELETE CASCADE,
    message NVARCHAR(2000) NOT NULL,
    created_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    is_resolved BIT NOT NULL DEFAULT 0
);
GO
IF OBJECT_ID(N'dbo.Reviews', N'U') IS NULL
CREATE TABLE dbo.Reviews (
    review_id INT IDENTITY PRIMARY KEY,
    contract_id INT NOT NULL REFERENCES dbo.Contracts(contract_id),
    reviewer_id INT NOT NULL REFERENCES dbo.Users(user_id),
    reviewee_id INT NOT NULL REFERENCES dbo.Users(user_id),
    rating INT NOT NULL CHECK(rating BETWEEN 1 AND 5),
    comment NVARCHAR(2000) NOT NULL,
    created_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Reviews_ContractReviewer UNIQUE(contract_id, reviewer_id)
);
GO
IF OBJECT_ID(N'dbo.ChatMessages', N'U') IS NULL
CREATE TABLE dbo.ChatMessages (
    message_id INT IDENTITY PRIMARY KEY,
    contract_id INT NOT NULL REFERENCES dbo.Contracts(contract_id) ON DELETE CASCADE,
    sender_id INT NOT NULL REFERENCES dbo.Users(user_id),
    message NVARCHAR(2000) NOT NULL,
    sent_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
IF OBJECT_ID(N'dbo.Reports', N'U') IS NULL
CREATE TABLE dbo.Reports (
    report_id INT IDENTITY PRIMARY KEY,
    reporter_id INT NOT NULL REFERENCES dbo.Users(user_id),
    reported_user_id INT NULL REFERENCES dbo.Users(user_id),
    job_id INT NULL REFERENCES dbo.Jobs(job_id),
    reason NVARCHAR(2000) NOT NULL,
    status NVARCHAR(30) NOT NULL DEFAULT 'Open',
    created_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Reports_Target CHECK(reported_user_id IS NOT NULL OR job_id IS NOT NULL)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Contracts_Participants' AND object_id=OBJECT_ID('dbo.Contracts')) CREATE INDEX IX_Contracts_Participants ON dbo.Contracts(client_id,freelancer_id,status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_ChatMessages_Contract_Sent' AND object_id=OBJECT_ID('dbo.ChatMessages')) CREATE INDEX IX_ChatMessages_Contract_Sent ON dbo.ChatMessages(contract_id,sent_at);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Reports_Status' AND object_id=OBJECT_ID('dbo.Reports')) CREATE INDEX IX_Reports_Status ON dbo.Reports(status,created_at);
GO

-- Allow administrators. Promote a registered account manually with:
-- UPDATE dbo.Users SET role='admin' WHERE email='admin@example.com';
DECLARE @roleConstraint sysname;
SELECT TOP 1 @roleConstraint=cc.name FROM sys.check_constraints cc
JOIN sys.columns col ON col.object_id=cc.parent_object_id AND col.column_id=cc.parent_column_id
WHERE cc.parent_object_id=OBJECT_ID('dbo.Users') AND col.name='role';
IF @roleConstraint IS NOT NULL EXEC('ALTER TABLE dbo.Users DROP CONSTRAINT ['+@roleConstraint+']');
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name='CK_Users_Role')
    ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_Role CHECK(role IN ('client','freelancer','admin'));
GO

-- Backfill contracts for proposals accepted before Phase 3.
INSERT INTO dbo.Contracts(job_id,application_id,client_id,freelancer_id,status,started_at)
SELECT a.job_id,a.app_id,j.client_id,a.freelancer_id,
       CASE WHEN j.status='Completed' THEN 'Completed' ELSE 'Active' END,a.appliedAt
FROM dbo.Applications a JOIN dbo.Jobs j ON j.job_id=a.job_id
WHERE a.status='Accepted' AND NOT EXISTS(SELECT 1 FROM dbo.Contracts c WHERE c.application_id=a.app_id);
GO
