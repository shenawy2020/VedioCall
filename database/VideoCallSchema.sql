-- ============================================================================
-- MCC Video Call Module - Database Schema
-- Healthcare Video Call System
-- ============================================================================

-- Create database
-- CREATE DATABASE MCCVideoCall;
-- GO
-- USE MCCVideoCall;
-- GO

-- ============================================================================
-- Table: VideoCallSessions
-- Stores all video call session information
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[VideoCallSessions]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[VideoCallSessions] (
    [Id]              BIGINT IDENTITY(1,1)  NOT NULL,
    [CallSessionId]   NVARCHAR(100)          NOT NULL,
    [RoomId]          NVARCHAR(100)          NOT NULL,
    [PatientId]       NVARCHAR(100)          NOT NULL,
    [DoctorId]        NVARCHAR(100)          NOT NULL,
    [HospitalId]      NVARCHAR(100)          NULL,
    [AppointmentId]   NVARCHAR(100)          NULL,
    [SourceApp]       NVARCHAR(100)          NULL,
    [Reason]          NVARCHAR(500)          NULL,
    [Status]          NVARCHAR(50)           NOT NULL DEFAULT 'Created',
    [CreatedAt]       DATETIME2              NOT NULL DEFAULT GETUTCDATE(),
    [StartedAt]       DATETIME2              NULL,
    [EndedAt]         DATETIME2              NULL,
    [ExpiresAt]       DATETIME2              NULL,
    [EndedBy]         NVARCHAR(50)           NULL,
    [EndReason]       NVARCHAR(500)          NULL,
    [DurationInSeconds] INT                  NULL,

    CONSTRAINT [PK_VideoCallSessions] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_VideoCallSessions_CallSessionId] UNIQUE ([CallSessionId])
);
END
GO

-- ============================================================================
-- Table: VideoCallParticipants
-- Stores participant information and join tokens for each session
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[VideoCallParticipants]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[VideoCallParticipants] (
    [Id]              BIGINT IDENTITY(1,1)  NOT NULL,
    [CallSessionId]   NVARCHAR(100)          NOT NULL,
    [ParticipantId]   NVARCHAR(100)          NOT NULL,
    [ParticipantType] NVARCHAR(50)           NOT NULL,
    [DisplayName]     NVARCHAR(200)          NULL,
    [JoinToken]       NVARCHAR(MAX)          NOT NULL,
    [JoinedAt]        DATETIME2              NULL,
    [LeftAt]          DATETIME2              NULL,
    [LastHeartbeat]   DATETIME2              NULL,
    [IsOnline]        BIT                    NOT NULL DEFAULT 0,

    CONSTRAINT [PK_VideoCallParticipants] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_VideoCallParticipants_JoinToken] UNIQUE ([JoinToken]),
    CONSTRAINT [UQ_VideoCallParticipants_SessionParticipant] UNIQUE ([CallSessionId], [ParticipantId])
);
END
GO

-- ============================================================================
-- Table: VideoCallEvents
-- Stores all event logs and audit trail for each session
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[VideoCallEvents]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[VideoCallEvents] (
    [Id]              BIGINT IDENTITY(1,1)  NOT NULL,
    [CallSessionId]   NVARCHAR(100)          NOT NULL,
    [EventType]       NVARCHAR(100)          NOT NULL,
    [EventData]       NVARCHAR(MAX)           NULL,
    [CreatedAt]       DATETIME2              NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT [PK_VideoCallEvents] PRIMARY KEY CLUSTERED ([Id] ASC)
);
END
GO

-- ============================================================================
-- Indexes for Performance
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallSessions_PatientId' AND object_id = OBJECT_ID('VideoCallSessions'))
    CREATE INDEX [IX_VideoCallSessions_PatientId] ON [dbo].[VideoCallSessions] ([PatientId]);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallSessions_DoctorId' AND object_id = OBJECT_ID('VideoCallSessions'))
    CREATE INDEX [IX_VideoCallSessions_DoctorId] ON [dbo].[VideoCallSessions] ([DoctorId]);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallSessions_Status' AND object_id = OBJECT_ID('VideoCallSessions'))
    CREATE INDEX [IX_VideoCallSessions_Status] ON [dbo].[VideoCallSessions] ([Status]);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallSessions_CreatedAt' AND object_id = OBJECT_ID('VideoCallSessions'))
    CREATE INDEX [IX_VideoCallSessions_CreatedAt] ON [dbo].[VideoCallSessions] ([CreatedAt] DESC);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallSessions_ExpiresAt' AND object_id = OBJECT_ID('VideoCallSessions'))
    CREATE INDEX [IX_VideoCallSessions_ExpiresAt] ON [dbo].[VideoCallSessions] ([ExpiresAt])
    WHERE [Status] IN ('Created', 'WaitingForDoctor', 'WaitingForPatient');
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallParticipants_CallSessionId' AND object_id = OBJECT_ID('VideoCallParticipants'))
    CREATE INDEX [IX_VideoCallParticipants_CallSessionId] ON [dbo].[VideoCallParticipants] ([CallSessionId]);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallEvents_CallSessionId' AND object_id = OBJECT_ID('VideoCallEvents'))
    CREATE INDEX [IX_VideoCallEvents_CallSessionId] ON [dbo].[VideoCallEvents] ([CallSessionId]);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallEvents_EventType' AND object_id = OBJECT_ID('VideoCallEvents'))
    CREATE INDEX [IX_VideoCallEvents_EventType] ON [dbo].[VideoCallEvents] ([EventType]);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_VideoCallEvents_CreatedAt' AND object_id = OBJECT_ID('VideoCallEvents'))
    CREATE INDEX [IX_VideoCallEvents_CreatedAt] ON [dbo].[VideoCallEvents] ([CreatedAt] DESC);
GO

-- ============================================================================
-- Foreign Key Constraints
-- ============================================================================
-- Participants reference sessions by CallSessionId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_VideoCallParticipants_VideoCallSessions')
BEGIN
    ALTER TABLE [dbo].[VideoCallParticipants] WITH CHECK
    ADD CONSTRAINT [FK_VideoCallParticipants_VideoCallSessions]
        FOREIGN KEY ([CallSessionId]) REFERENCES [dbo].[VideoCallSessions] ([CallSessionId])
        ON DELETE CASCADE;
    ALTER TABLE [dbo].[VideoCallParticipants] CHECK CONSTRAINT [FK_VideoCallParticipants_VideoCallSessions];
END
GO

-- Events reference sessions by CallSessionId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_VideoCallEvents_VideoCallSessions')
BEGIN
    ALTER TABLE [dbo].[VideoCallEvents] WITH CHECK
    ADD CONSTRAINT [FK_VideoCallEvents_VideoCallSessions]
        FOREIGN KEY ([CallSessionId]) REFERENCES [dbo].[VideoCallSessions] ([CallSessionId])
        ON DELETE CASCADE;
    ALTER TABLE [dbo].[VideoCallEvents] CHECK CONSTRAINT [FK_VideoCallEvents_VideoCallSessions];
END
GO

-- ============================================================================
-- Table: CallRecordings
-- Stores recording metadata and file paths
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CallRecordings]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[CallRecordings] (
    [Id]              BIGINT IDENTITY(1,1)  NOT NULL,
    [CallSessionId]   NVARCHAR(100)          NOT NULL,
    [RecordingType]   NVARCHAR(20)           NOT NULL,
    [RecordedBy]      NVARCHAR(100)          NOT NULL,
    [RecordedByType]  NVARCHAR(50)           NULL,
    [FilePath]        NVARCHAR(500)          NULL,
    [FileSizeBytes]   BIGINT                 NOT NULL DEFAULT 0,
    [FileFormat]      NVARCHAR(20)           NULL,
    [DurationSeconds] INT                    NOT NULL DEFAULT 0,
    [StartedAt]       DATETIME2              NOT NULL DEFAULT GETUTCDATE(),
    [StoppedAt]       DATETIME2              NULL,
    [Status]          NVARCHAR(20)           NOT NULL DEFAULT 'Recording',
    [CreatedAt]       DATETIME2              NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT [PK_CallRecordings] PRIMARY KEY CLUSTERED ([Id] ASC)
);
END
GO

-- ============================================================================
-- Table: CallChatMessages
-- Stores chat messages exchanged during the call
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CallChatMessages]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[CallChatMessages] (
    [Id]              BIGINT IDENTITY(1,1)  NOT NULL,
    [CallSessionId]   NVARCHAR(100)          NOT NULL,
    [SenderId]        NVARCHAR(100)          NOT NULL,
    [SenderType]      NVARCHAR(50)           NOT NULL,
    [SenderName]      NVARCHAR(200)          NULL,
    [Message]         NVARCHAR(4000)         NOT NULL,
    [MessageType]     NVARCHAR(20)           NOT NULL DEFAULT 'Text',
    [AttachmentUrl]   NVARCHAR(500)          NULL,
    [AttachmentName]  NVARCHAR(200)          NULL,
    [IsRead]          BIT                    NOT NULL DEFAULT 0,
    [SentAt]          DATETIME2              NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT [PK_CallChatMessages] PRIMARY KEY CLUSTERED ([Id] ASC)
);
END
GO

-- Recording indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CallRecordings_CallSessionId')
    CREATE INDEX [IX_CallRecordings_CallSessionId] ON [dbo].[CallRecordings] ([CallSessionId]);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CallRecordings_Status')
    CREATE INDEX [IX_CallRecordings_Status] ON [dbo].[CallRecordings] ([Status]);
GO

-- Chat indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CallChatMessages_CallSessionId')
    CREATE INDEX [IX_CallChatMessages_CallSessionId] ON [dbo].[CallChatMessages] ([CallSessionId]);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CallChatMessages_SentAt')
    CREATE INDEX [IX_CallChatMessages_SentAt] ON [dbo].[CallChatMessages] ([SentAt] DESC);
GO

-- Recording FK
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CallRecordings_VideoCallSessions')
BEGIN
    ALTER TABLE [dbo].[CallRecordings] WITH CHECK
    ADD CONSTRAINT [FK_CallRecordings_VideoCallSessions]
        FOREIGN KEY ([CallSessionId]) REFERENCES [dbo].[VideoCallSessions] ([CallSessionId])
        ON DELETE CASCADE;
    ALTER TABLE [dbo].[CallRecordings] CHECK CONSTRAINT [FK_CallRecordings_VideoCallSessions];
END
GO

-- Chat FK
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CallChatMessages_VideoCallSessions')
BEGIN
    ALTER TABLE [dbo].[CallChatMessages] WITH CHECK
    ADD CONSTRAINT [FK_CallChatMessages_VideoCallSessions]
        FOREIGN KEY ([CallSessionId]) REFERENCES [dbo].[VideoCallSessions] ([CallSessionId])
        ON DELETE CASCADE;
    ALTER TABLE [dbo].[CallChatMessages] CHECK CONSTRAINT [FK_CallChatMessages_VideoCallSessions];
END
GO

PRINT 'MCC Video Call Database Schema created successfully.';
GO
