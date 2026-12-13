/*==============================================================
  Warehouse Management POC
  SQL Server setup and upgrade script

  This script can be run for a new installation or over the
  earlier warehouse tables. Existing rows keep NULL audit users.
==============================================================*/

SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'userMasterNew', N'U') IS NULL
BEGIN
    THROW 50001, 'The common userMasterNew table does not exist.', 1;
END;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'warehouse_clients', N'U') IS NULL
    BEGIN
        CREATE TABLE warehouse_clients
        (
            client_id       INT IDENTITY(1,1) NOT NULL,
            client_name     NVARCHAR(150) NOT NULL,
            phone_number    NVARCHAR(30) NULL,
            email_address   NVARCHAR(255) NULL,
            client_address  NVARCHAR(500) NULL,
            is_active       BIT NOT NULL
                CONSTRAINT DF_warehouse_clients_is_active DEFAULT (1),
            created_at      DATETIME2(0) NOT NULL
                CONSTRAINT DF_warehouse_clients_created_at DEFAULT (SYSUTCDATETIME()),
            created_by      INT NULL,
            updated_at      DATETIME2(0) NULL,
            updated_by      INT NULL,

            CONSTRAINT PK_warehouse_clients PRIMARY KEY (client_id),
            CONSTRAINT FK_warehouse_clients_created_by FOREIGN KEY (created_by)
                REFERENCES userMasterNew (userId),
            CONSTRAINT FK_warehouse_clients_updated_by FOREIGN KEY (updated_by)
                REFERENCES userMasterNew (userId)
        );
    END;

    IF OBJECT_ID(N'warehouse_storage_spaces', N'U') IS NULL
    BEGIN
        CREATE TABLE warehouse_storage_spaces
        (
            storage_space_id       INT IDENTITY(1,1) NOT NULL,
            space_name             NVARCHAR(100) NOT NULL,
            space_type             NVARCHAR(30) NOT NULL,
            total_units            INT NOT NULL,
            price_per_unit_per_day DECIMAL(18,2) NOT NULL,
            is_active              BIT NOT NULL
                CONSTRAINT DF_warehouse_storage_spaces_is_active DEFAULT (1),
            created_at             DATETIME2(0) NOT NULL
                CONSTRAINT DF_warehouse_storage_spaces_created_at DEFAULT (SYSUTCDATETIME()),
            created_by             INT NULL,
            updated_at             DATETIME2(0) NULL,
            updated_by             INT NULL,

            CONSTRAINT PK_warehouse_storage_spaces PRIMARY KEY (storage_space_id),
            CONSTRAINT UQ_warehouse_storage_spaces_space_name UNIQUE (space_name),
            CONSTRAINT CK_warehouse_storage_spaces_space_type
                CHECK (space_type IN ('GENERAL', 'COLD_STORAGE', 'DRY_STORAGE')),
            CONSTRAINT CK_warehouse_storage_spaces_total_units CHECK (total_units > 0),
            CONSTRAINT CK_warehouse_storage_spaces_price CHECK (price_per_unit_per_day >= 0),
            CONSTRAINT FK_warehouse_storage_spaces_created_by FOREIGN KEY (created_by)
                REFERENCES userMasterNew (userId),
            CONSTRAINT FK_warehouse_storage_spaces_updated_by FOREIGN KEY (updated_by)
                REFERENCES userMasterNew (userId)
        );
    END;

    IF OBJECT_ID(N'warehouse_storage_entries', N'U') IS NULL
    BEGIN
        CREATE TABLE warehouse_storage_entries
        (
            storage_entry_id INT IDENTITY(1,1) NOT NULL,
            client_id        INT NOT NULL,
            storage_space_id INT NOT NULL,
            item_name        NVARCHAR(200) NOT NULL,
            item_category    NVARCHAR(50) NOT NULL,
            quantity         DECIMAL(18,2) NOT NULL,
            quantity_unit    NVARCHAR(30) NOT NULL,
            occupied_units   INT NOT NULL,
            check_in_date    DATETIME2(0) NOT NULL
                CONSTRAINT DF_warehouse_storage_entries_check_in_date DEFAULT (SYSUTCDATETIME()),
            check_out_date   DATETIME2(0) NULL,
            expiry_date      DATE NULL,
            daily_rate       DECIMAL(18,2) NOT NULL,
            entry_status     NVARCHAR(20) NOT NULL
                CONSTRAINT DF_warehouse_storage_entries_status DEFAULT ('STORED'),
            notes            NVARCHAR(1000) NULL,
            created_at       DATETIME2(0) NOT NULL
                CONSTRAINT DF_warehouse_storage_entries_created_at DEFAULT (SYSUTCDATETIME()),
            created_by       INT NULL,
            updated_at       DATETIME2(0) NULL,
            updated_by       INT NULL,
            checked_out_by   INT NULL,

            CONSTRAINT PK_warehouse_storage_entries PRIMARY KEY (storage_entry_id),
            CONSTRAINT FK_warehouse_storage_entries_client FOREIGN KEY (client_id)
                REFERENCES warehouse_clients (client_id),
            CONSTRAINT FK_warehouse_storage_entries_space FOREIGN KEY (storage_space_id)
                REFERENCES warehouse_storage_spaces (storage_space_id),
            CONSTRAINT FK_warehouse_storage_entries_created_by FOREIGN KEY (created_by)
                REFERENCES userMasterNew (userId),
            CONSTRAINT FK_warehouse_storage_entries_updated_by FOREIGN KEY (updated_by)
                REFERENCES userMasterNew (userId),
            CONSTRAINT FK_warehouse_storage_entries_checked_out_by FOREIGN KEY (checked_out_by)
                REFERENCES userMasterNew (userId),
            CONSTRAINT CK_warehouse_storage_entries_quantity CHECK (quantity > 0),
            CONSTRAINT CK_warehouse_storage_entries_occupied_units CHECK (occupied_units > 0),
            CONSTRAINT CK_warehouse_storage_entries_daily_rate CHECK (daily_rate >= 0),
            CONSTRAINT CK_warehouse_storage_entries_status
                CHECK (entry_status IN ('STORED', 'CHECKED_OUT')),
            CONSTRAINT CK_warehouse_storage_entries_checkout_date CHECK
            (
                (entry_status = 'STORED' AND check_out_date IS NULL)
                OR (entry_status = 'CHECKED_OUT' AND check_out_date IS NOT NULL)
            ),
            CONSTRAINT CK_warehouse_storage_entries_date_order CHECK
                (check_out_date IS NULL OR check_out_date >= check_in_date)
        );
    END;

    IF OBJECT_ID(N'warehouse_payments', N'U') IS NULL
    BEGIN
        CREATE TABLE warehouse_payments
        (
            payment_id       INT IDENTITY(1,1) NOT NULL,
            storage_entry_id INT NOT NULL,
            amount           DECIMAL(18,2) NOT NULL,
            payment_date     DATETIME2(0) NOT NULL
                CONSTRAINT DF_warehouse_payments_payment_date DEFAULT (SYSUTCDATETIME()),
            payment_method   NVARCHAR(30) NOT NULL,
            reference_number NVARCHAR(100) NULL,
            notes            NVARCHAR(500) NULL,
            created_at       DATETIME2(0) NOT NULL
                CONSTRAINT DF_warehouse_payments_created_at DEFAULT (SYSUTCDATETIME()),
            created_by       INT NULL,
            updated_at       DATETIME2(0) NULL,
            updated_by       INT NULL,

            CONSTRAINT PK_warehouse_payments PRIMARY KEY (payment_id),
            CONSTRAINT FK_warehouse_payments_storage_entry FOREIGN KEY (storage_entry_id)
                REFERENCES warehouse_storage_entries (storage_entry_id),
            CONSTRAINT FK_warehouse_payments_created_by FOREIGN KEY (created_by)
                REFERENCES userMasterNew (userId),
            CONSTRAINT FK_warehouse_payments_updated_by FOREIGN KEY (updated_by)
                REFERENCES userMasterNew (userId),
            CONSTRAINT CK_warehouse_payments_amount CHECK (amount > 0),
            CONSTRAINT CK_warehouse_payments_method CHECK
                (payment_method IN ('CASH', 'CARD', 'BANK_TRANSFER', 'UPI', 'OTHER'))
        );
    END;

    /* Upgrade tables created using the earlier script. */
    IF COL_LENGTH(N'warehouse_clients', N'created_by') IS NULL
        ALTER TABLE warehouse_clients ADD created_by INT NULL;
    IF COL_LENGTH(N'warehouse_clients', N'updated_at') IS NULL
        ALTER TABLE warehouse_clients ADD updated_at DATETIME2(0) NULL;
    IF COL_LENGTH(N'warehouse_clients', N'updated_by') IS NULL
        ALTER TABLE warehouse_clients ADD updated_by INT NULL;

    IF COL_LENGTH(N'warehouse_storage_spaces', N'created_by') IS NULL
        ALTER TABLE warehouse_storage_spaces ADD created_by INT NULL;
    IF COL_LENGTH(N'warehouse_storage_spaces', N'updated_at') IS NULL
        ALTER TABLE warehouse_storage_spaces ADD updated_at DATETIME2(0) NULL;
    IF COL_LENGTH(N'warehouse_storage_spaces', N'updated_by') IS NULL
        ALTER TABLE warehouse_storage_spaces ADD updated_by INT NULL;

    IF COL_LENGTH(N'warehouse_storage_entries', N'created_by') IS NULL
        ALTER TABLE warehouse_storage_entries ADD created_by INT NULL;
    IF COL_LENGTH(N'warehouse_storage_entries', N'updated_by') IS NULL
        ALTER TABLE warehouse_storage_entries ADD updated_by INT NULL;
    IF COL_LENGTH(N'warehouse_storage_entries', N'checked_out_by') IS NULL
        ALTER TABLE warehouse_storage_entries ADD checked_out_by INT NULL;

    IF COL_LENGTH(N'warehouse_payments', N'created_by') IS NULL
        ALTER TABLE warehouse_payments ADD created_by INT NULL;
    IF COL_LENGTH(N'warehouse_payments', N'updated_at') IS NULL
        ALTER TABLE warehouse_payments ADD updated_at DATETIME2(0) NULL;
    IF COL_LENGTH(N'warehouse_payments', N'updated_by') IS NULL
        ALTER TABLE warehouse_payments ADD updated_by INT NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_clients_created_by')
        ALTER TABLE warehouse_clients ADD CONSTRAINT FK_warehouse_clients_created_by
            FOREIGN KEY (created_by) REFERENCES userMasterNew (userId);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_clients_updated_by')
        ALTER TABLE warehouse_clients ADD CONSTRAINT FK_warehouse_clients_updated_by
            FOREIGN KEY (updated_by) REFERENCES userMasterNew (userId);

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_storage_spaces_created_by')
        ALTER TABLE warehouse_storage_spaces ADD CONSTRAINT FK_warehouse_storage_spaces_created_by
            FOREIGN KEY (created_by) REFERENCES userMasterNew (userId);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_storage_spaces_updated_by')
        ALTER TABLE warehouse_storage_spaces ADD CONSTRAINT FK_warehouse_storage_spaces_updated_by
            FOREIGN KEY (updated_by) REFERENCES userMasterNew (userId);

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_storage_entries_created_by')
        ALTER TABLE warehouse_storage_entries ADD CONSTRAINT FK_warehouse_storage_entries_created_by
            FOREIGN KEY (created_by) REFERENCES userMasterNew (userId);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_storage_entries_updated_by')
        ALTER TABLE warehouse_storage_entries ADD CONSTRAINT FK_warehouse_storage_entries_updated_by
            FOREIGN KEY (updated_by) REFERENCES userMasterNew (userId);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_storage_entries_checked_out_by')
        ALTER TABLE warehouse_storage_entries ADD CONSTRAINT FK_warehouse_storage_entries_checked_out_by
            FOREIGN KEY (checked_out_by) REFERENCES userMasterNew (userId);

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_payments_created_by')
        ALTER TABLE warehouse_payments ADD CONSTRAINT FK_warehouse_payments_created_by
            FOREIGN KEY (created_by) REFERENCES userMasterNew (userId);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_warehouse_payments_updated_by')
        ALTER TABLE warehouse_payments ADD CONSTRAINT FK_warehouse_payments_updated_by
            FOREIGN KEY (updated_by) REFERENCES userMasterNew (userId);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_warehouse_storage_entries_client_id')
        CREATE INDEX IX_warehouse_storage_entries_client_id
            ON warehouse_storage_entries (client_id);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_warehouse_storage_entries_space_status')
        CREATE INDEX IX_warehouse_storage_entries_space_status
            ON warehouse_storage_entries (storage_space_id, entry_status);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_warehouse_storage_entries_status')
        CREATE INDEX IX_warehouse_storage_entries_status
            ON warehouse_storage_entries (entry_status);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_warehouse_storage_entries_expiry_date')
        CREATE INDEX IX_warehouse_storage_entries_expiry_date
            ON warehouse_storage_entries (expiry_date) WHERE expiry_date IS NOT NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_warehouse_payments_storage_entry_id')
        CREATE INDEX IX_warehouse_payments_storage_entry_id
            ON warehouse_payments (storage_entry_id);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
