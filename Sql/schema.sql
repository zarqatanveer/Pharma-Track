-- PharmaTrack business tables.
-- Run AFTER the Identity migration (these tables point to AspNetUsers).
USE PharmaTrackDb;
GO

/* ---------- Categories ---------- */
IF OBJECT_ID('dbo.Categories', 'U') IS NULL
CREATE TABLE dbo.Categories (
    Id   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE
);
GO

/* ---------- Medicines ---------- */
IF OBJECT_ID('dbo.Medicines', 'U') IS NULL
CREATE TABLE dbo.Medicines (
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Medicines PRIMARY KEY,
    Name         NVARCHAR(100)     NOT NULL,
    GenericName  NVARCHAR(100)     NULL,
    CategoryId   INT               NOT NULL CONSTRAINT FK_Medicines_Categories REFERENCES dbo.Categories(Id),
    DosageForm   NVARCHAR(30)      NOT NULL,
    Strength     NVARCHAR(30)      NULL,
    SellingPrice DECIMAL(10,2)     NOT NULL CONSTRAINT CK_Medicines_Price   CHECK (SellingPrice >= 0),
    ReorderLevel INT               NOT NULL CONSTRAINT DF_Medicines_Reorder DEFAULT 0
                                            CONSTRAINT CK_Medicines_Reorder CHECK (ReorderLevel >= 0),
    IsActive     BIT               NOT NULL CONSTRAINT DF_Medicines_IsActive DEFAULT 1
);
GO

/* ---------- Suppliers ---------- */
IF OBJECT_ID('dbo.Suppliers', 'U') IS NULL
CREATE TABLE dbo.Suppliers (
    Id      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Suppliers PRIMARY KEY,
    Name    NVARCHAR(100)     NOT NULL,
    Phone   NVARCHAR(20)      NULL,
    Address NVARCHAR(200)     NULL
);
GO

/* ---------- Purchases ---------- */
IF OBJECT_ID('dbo.Purchases', 'U') IS NULL
CREATE TABLE dbo.Purchases (
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Purchases PRIMARY KEY,
    SupplierId   INT               NOT NULL CONSTRAINT FK_Purchases_Suppliers REFERENCES dbo.Suppliers(Id),
    PurchaseDate DATE              NOT NULL,
    TotalCost    DECIMAL(12,2)     NOT NULL CONSTRAINT CK_Purchases_Total CHECK (TotalCost >= 0),
    CreatedById  NVARCHAR(450)     NOT NULL CONSTRAINT FK_Purchases_Users REFERENCES dbo.AspNetUsers(Id)
);
GO

/* ---------- Batches (one per purchase line) ---------- */
IF OBJECT_ID('dbo.Batches', 'U') IS NULL
CREATE TABLE dbo.Batches (
    Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Batches PRIMARY KEY,
    MedicineId        INT               NOT NULL CONSTRAINT FK_Batches_Medicines REFERENCES dbo.Medicines(Id),
    PurchaseId        INT               NOT NULL CONSTRAINT FK_Batches_Purchases REFERENCES dbo.Purchases(Id),
    BatchNumber       NVARCHAR(30)      NOT NULL,
    ExpiryDate        DATE              NOT NULL,
    QuantityPurchased INT               NOT NULL CONSTRAINT CK_Batches_Purchased CHECK (QuantityPurchased > 0),
    QuantityRemaining INT               NOT NULL,
    CostPrice         DECIMAL(10,2)     NOT NULL CONSTRAINT CK_Batches_Cost CHECK (CostPrice >= 0),
    CONSTRAINT CK_Batches_Remaining CHECK (QuantityRemaining >= 0 AND QuantityRemaining <= QuantityPurchased)
);
GO

/* ---------- Sales ---------- */
IF OBJECT_ID('dbo.Sales', 'U') IS NULL
CREATE TABLE dbo.Sales (
    Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sales PRIMARY KEY,
    InvoiceNumber   NVARCHAR(20)      NOT NULL CONSTRAINT UQ_Sales_Invoice UNIQUE,
    SaleDate        DATETIME2         NOT NULL CONSTRAINT DF_Sales_Date DEFAULT SYSDATETIME(),
    CashierId       NVARCHAR(450)     NOT NULL CONSTRAINT FK_Sales_Users REFERENCES dbo.AspNetUsers(Id),
    Subtotal        DECIMAL(12,2)     NOT NULL CONSTRAINT CK_Sales_Subtotal CHECK (Subtotal >= 0),
    DiscountPercent DECIMAL(5,2)      NOT NULL CONSTRAINT DF_Sales_Discount DEFAULT 0
                                               CONSTRAINT CK_Sales_Discount CHECK (DiscountPercent BETWEEN 0 AND 100),
    TotalAmount     DECIMAL(12,2)     NOT NULL CONSTRAINT CK_Sales_Total CHECK (TotalAmount >= 0)
);
GO

/* ---------- SaleItems ---------- */
IF OBJECT_ID('dbo.SaleItems', 'U') IS NULL
CREATE TABLE dbo.SaleItems (
    Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SaleItems PRIMARY KEY,
    SaleId     INT               NOT NULL CONSTRAINT FK_SaleItems_Sales     REFERENCES dbo.Sales(Id),
    MedicineId INT               NOT NULL CONSTRAINT FK_SaleItems_Medicines REFERENCES dbo.Medicines(Id),
    Quantity   INT               NOT NULL CONSTRAINT CK_SaleItems_Qty   CHECK (Quantity > 0),
    UnitPrice  DECIMAL(10,2)     NOT NULL CONSTRAINT CK_SaleItems_Price CHECK (UnitPrice >= 0)
);
GO

/* ---------- SaleItemBatches (which batch supplied each sale line) ---------- */
IF OBJECT_ID('dbo.SaleItemBatches', 'U') IS NULL
CREATE TABLE dbo.SaleItemBatches (
    Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SaleItemBatches PRIMARY KEY,
    SaleItemId    INT               NOT NULL CONSTRAINT FK_SIB_SaleItems REFERENCES dbo.SaleItems(Id),
    BatchId       INT               NOT NULL CONSTRAINT FK_SIB_Batches   REFERENCES dbo.Batches(Id),
    QuantityTaken INT               NOT NULL CONSTRAINT CK_SIB_Qty CHECK (QuantityTaken > 0)
);
GO

/* ---------- Invoice numbers: INV-1001, INV-1002, ... ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = 'InvoiceNumberSeq')
    CREATE SEQUENCE dbo.InvoiceNumberSeq AS INT START WITH 1001 INCREMENT BY 1;
GO

/* ---------- Indexes on foreign keys and the FEFO lookup ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Medicines_CategoryId')
    CREATE INDEX IX_Medicines_CategoryId ON dbo.Medicines (CategoryId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Purchases_SupplierId')
    CREATE INDEX IX_Purchases_SupplierId ON dbo.Purchases (SupplierId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Batches_Medicine_Expiry')
    CREATE INDEX IX_Batches_Medicine_Expiry ON dbo.Batches (MedicineId, ExpiryDate) INCLUDE (QuantityRemaining);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Batches_PurchaseId')
    CREATE INDEX IX_Batches_PurchaseId ON dbo.Batches (PurchaseId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Sales_SaleDate')
    CREATE INDEX IX_Sales_SaleDate ON dbo.Sales (SaleDate);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SaleItems_SaleId')
    CREATE INDEX IX_SaleItems_SaleId ON dbo.SaleItems (SaleId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SIB_SaleItemId')
    CREATE INDEX IX_SIB_SaleItemId ON dbo.SaleItemBatches (SaleItemId);
GO

/* ---------- Starter categories ---------- */
INSERT INTO dbo.Categories (Name)
SELECT v.Name
FROM (VALUES ('Painkiller'), ('Antibiotic'), ('Antacid'), ('Vitamin'), ('Cough and Cold')) AS v(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Categories c WHERE c.Name = v.Name);
GO