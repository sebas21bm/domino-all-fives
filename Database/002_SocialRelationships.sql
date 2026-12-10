-- Apply after 001 to the Phase 0.1 schema. Preserve every request record.
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.FriendRequest', N'U') IS NULL
        OR OBJECT_ID(N'dbo.Friendship', N'U') IS NULL
        THROW 51020, 'Expected FriendRequest and Friendship tables.', 1;

    IF COL_LENGTH(N'dbo.FriendRequest', N'PairIdLow') IS NOT NULL
        OR COL_LENGTH(N'dbo.FriendRequest', N'PairIdHigh') IS NOT NULL
        THROW 51021, 'Social request changes already exist. Review the installed schema.', 1;

    -- The Phase 0.1 schema stores a friendship once, with the smaller ID first.
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE parent_object_id = OBJECT_ID(N'dbo.Friendship')
                     AND name = N'CK_Friendship_PlayerOrder' AND is_disabled = 0)
        THROW 51022, 'Expected the canonical Friendship player-order constraint.', 1;

    -- Retain the first pending request in each pair if legacy data has duplicates.
    ;WITH RankedRequests AS
    (
        SELECT [State], ROW_NUMBER() OVER
        (
            PARTITION BY CASE WHEN IdSender < IdReceiver THEN IdSender ELSE IdReceiver END,
                         CASE WHEN IdSender < IdReceiver THEN IdReceiver ELSE IdSender END
            ORDER BY [Timestamp], IdFriendRequest
        ) AS RequestOrder
        FROM dbo.FriendRequest
        WHERE [State] = 'Pending'
    )
    UPDATE RankedRequests SET [State] = 'Cancelled' WHERE RequestOrder > 1;

    ALTER TABLE dbo.FriendRequest ADD
        PairIdLow AS (CASE WHEN IdSender < IdReceiver THEN IdSender ELSE IdReceiver END) PERSISTED,
        PairIdHigh AS (CASE WHEN IdSender < IdReceiver THEN IdReceiver ELSE IdSender END) PERSISTED;

    EXEC sys.sp_executesql N'
        CREATE UNIQUE NONCLUSTERED INDEX UX_FriendRequest_PendingPair
        ON dbo.FriendRequest (PairIdLow, PairIdHigh) WHERE [State] = ''Pending'';';

    CREATE NONCLUSTERED INDEX IX_FriendRequest_SenderState
        ON dbo.FriendRequest (IdSender, [State], [Timestamp], IdFriendRequest)
        INCLUDE (IdReceiver);

    CREATE NONCLUSTERED INDEX IX_FriendRequest_ReceiverState
        ON dbo.FriendRequest (IdReceiver, [State], [Timestamp], IdFriendRequest)
        INCLUDE (IdSender);

    CREATE NONCLUSTERED INDEX IX_Friendship_Reverse
        ON dbo.Friendship (IdPlayer2, IdPlayer1);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
