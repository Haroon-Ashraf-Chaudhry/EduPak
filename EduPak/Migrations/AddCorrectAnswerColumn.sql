-- SQL Script to add CorrectAnswer column to Questions table
-- Run this script directly on your database if you cannot run migrations

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Questions]') AND name = 'CorrectAnswer')
BEGIN
    ALTER TABLE [dbo].[Questions]
    ADD [CorrectAnswer] nvarchar(max) NULL;
END
GO
