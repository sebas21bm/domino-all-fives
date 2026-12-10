-- Apply once to the Domino All Fives database with the Phase 0.1 schema.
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

    DECLARE @Player int = OBJECT_ID(N'dbo.Player', N'U');
    DECLARE @VerificationCode int = OBJECT_ID(N'dbo.VerificationCode', N'U');

    IF @Player IS NULL OR @VerificationCode IS NULL
        OR OBJECT_ID(N'dbo.PlayerStats', N'U') IS NULL
        THROW 51000, 'Expected Player, PlayerStats and VerificationCode tables.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = @Player AND name = N'IsDeleted'
          AND system_type_id = TYPE_ID(N'bit') AND is_nullable = 0
    ) OR EXISTS (
        SELECT 1
        FROM (VALUES (N'TargetEmail', N'nvarchar', 508), (N'Purpose', N'varchar', 50),
                     (N'CodeHash', N'varchar', 255), (N'CreatedAt', N'datetime2', 8),
                     (N'ExpiresAt', N'datetime2', 8), (N'IsUsed', N'bit', 1),
                     (N'AttemptCount', N'int', 4)) AS expected(Name, TypeName, MaxLength)
        LEFT JOIN sys.columns AS actual
            ON actual.object_id = @VerificationCode AND actual.name = expected.Name
        WHERE actual.column_id IS NULL OR actual.is_nullable <> 0
          OR actual.system_type_id <> TYPE_ID(expected.TypeName)
          OR actual.max_length <> expected.MaxLength
    )
        THROW 51001, 'The account or verification columns differ from the expected schema.', 1;

    IF COL_LENGTH(N'dbo.VerificationCode', N'VerificationContext') IS NOT NULL
        OR COL_LENGTH(N'dbo.VerificationCode', N'SendReservation') IS NOT NULL
        OR COL_LENGTH(N'dbo.VerificationCode', N'ResendAfter') IS NOT NULL
        OR EXISTS (SELECT 1 FROM sys.indexes
                   WHERE (object_id = @Player AND name = N'UQ_Player_Email_Active')
                      OR (object_id = @VerificationCode AND name = N'UX_VerificationCode_Delivery'))
        THROW 51002, 'Verification changes already exist. Review the installed schema.', 1;

    IF EXISTS (
        SELECT 1
        FROM (VALUES (N'UQ_Player_Username', N'Username'),
                     (N'UQ_Player_Email', N'Email')) AS expected(IndexName, ColumnName)
        WHERE NOT EXISTS (
            SELECT 1 FROM sys.indexes AS idx
            JOIN sys.index_columns AS key_column
                ON key_column.object_id = idx.object_id AND key_column.index_id = idx.index_id
            JOIN sys.columns AS col
                ON col.object_id = key_column.object_id AND col.column_id = key_column.column_id
            WHERE idx.object_id = @Player AND idx.name = expected.IndexName
              AND idx.is_unique = 1 AND idx.has_filter = 0 AND idx.is_disabled = 0
              AND idx.is_unique_constraint = 0 AND idx.ignore_dup_key = 0
              AND key_column.key_ordinal = 1 AND col.name = expected.ColumnName
              AND NOT EXISTS (SELECT 1 FROM sys.index_columns AS remaining
                              WHERE remaining.object_id = idx.object_id
                                AND remaining.index_id = idx.index_id AND remaining.key_ordinal > 1)
        )
    )
        THROW 51003, 'Review the existing Username and Email uniqueness indexes.', 1;

    IF EXISTS (
        SELECT 1 FROM sys.indexes AS idx
        JOIN sys.index_columns AS key_column
            ON key_column.object_id = idx.object_id AND key_column.index_id = idx.index_id
        JOIN sys.columns AS col
            ON col.object_id = key_column.object_id AND col.column_id = key_column.column_id
        WHERE idx.object_id = @Player AND idx.is_unique = 1 AND idx.name <> N'UQ_Player_Email'
          AND key_column.key_ordinal = 1 AND col.name = N'Email'
          AND NOT EXISTS (SELECT 1 FROM sys.index_columns AS remaining
                          WHERE remaining.object_id = idx.object_id
                            AND remaining.index_id = idx.index_id AND remaining.key_ordinal > 1)
    )
        THROW 51004, 'An additional unique Email index requires review before migration.', 1;

    ALTER TABLE dbo.VerificationCode ADD
        VerificationContext uniqueidentifier NULL,
        SendReservation uniqueidentifier NULL,
        ResendAfter datetime2(7) NULL;

    EXEC sys.sp_executesql N'
        CREATE UNIQUE NONCLUSTERED INDEX UX_VerificationCode_Delivery
        ON dbo.VerificationCode (TargetEmail, Purpose) INCLUDE (ResendAfter)
        WHERE ResendAfter IS NOT NULL;';

    CREATE UNIQUE NONCLUSTERED INDEX UQ_Player_Email_Active
        ON dbo.Player (Email) WHERE IsDeleted = 0;
    DROP INDEX UQ_Player_Email ON dbo.Player;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
