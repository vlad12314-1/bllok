/* BookPoint - схема базы данных (Microsoft SQL Server)
   5 таблиц: books, copies, readers, loans, settings */

IF DB_ID(N'BookPointDB') IS NULL
BEGIN
    CREATE DATABASE BookPointDB;
END
GO
USE BookPointDB;
GO

/* Настройки системы: ставка штрафа за день просрочки (одна строка) */
CREATE TABLE settings (
    id               INT IDENTITY(1,1) CONSTRAINT PK_settings PRIMARY KEY,
    fine_rate_per_day DECIMAL(10,2) NOT NULL CONSTRAINT CK_settings_rate CHECK (fine_rate_per_day > 0)
);
GO

/* Книги: метаданные каталога */
CREATE TABLE books (
    id          INT IDENTITY(1,1) CONSTRAINT PK_books PRIMARY KEY,
    title       NVARCHAR(200) NOT NULL,
    author      NVARCHAR(150) NOT NULL,
    isbn        NVARCHAR(20)  NOT NULL CONSTRAINT UQ_books_isbn UNIQUE,
    description NVARCHAR(500) NULL,
    status      NVARCHAR(20)  NOT NULL CONSTRAINT DF_books_status DEFAULT N'в каталоге'
                CONSTRAINT CK_books_status CHECK (status IN (N'в каталоге', N'снята с каталога')),
    created_at  DATETIME2     NOT NULL CONSTRAINT DF_books_created DEFAULT SYSDATETIME()
);

/* Экземпляры книг: физические единицы с инвентарными номерами */
CREATE TABLE copies (
    id               INT IDENTITY(1,1) CONSTRAINT PK_copies PRIMARY KEY,
    book_id          INT NOT NULL CONSTRAINT FK_copies_book REFERENCES books(id),
    inventory_number NVARCHAR(50) NOT NULL CONSTRAINT UQ_copies_inventory UNIQUE,
    condition_note   NVARCHAR(300) NULL,   -- состояние: новая / потрёпанная и т.п.
    status           NVARCHAR(20) NOT NULL CONSTRAINT DF_copies_status DEFAULT N'в фонде'
                     CONSTRAINT CK_copies_status CHECK (status IN (N'в фонде', N'на руках', N'списан')),
    created_at       DATETIME2 NOT NULL CONSTRAINT DF_copies_created DEFAULT SYSDATETIME()
);
CREATE INDEX IX_copies_book ON copies(book_id);

/* Читатели */
CREATE TABLE readers (
    id            INT IDENTITY(1,1) CONSTRAINT PK_readers PRIMARY KEY,
    full_name     NVARCHAR(150) NOT NULL,
    ticket_number NVARCHAR(50)  NOT NULL CONSTRAINT UQ_readers_ticket UNIQUE,  -- номер читательского билета
    email         NVARCHAR(150) NULL,
    phone         NVARCHAR(30)  NULL,
    created_at    DATETIME2 NOT NULL CONSTRAINT DF_readers_created DEFAULT SYSDATETIME()
);

/* Выдачи экземпляров читателям;
   return_date NULL - выдача активна, NOT NULL - экземпляр возвращён (fine_amount = штраф за просрочку) */
CREATE TABLE loans (
    id               INT IDENTITY(1,1) CONSTRAINT PK_loans PRIMARY KEY,
    copy_id          INT NOT NULL CONSTRAINT FK_loans_copy REFERENCES copies(id),
    reader_id        INT NOT NULL CONSTRAINT FK_loans_reader REFERENCES readers(id),
    loan_date        DATETIME2 NOT NULL CONSTRAINT DF_loans_date DEFAULT SYSDATETIME(),
    return_due_date  DATETIME2 NOT NULL,   -- срок возврата
    return_date      DATETIME2 NULL,       -- фактическая дата возврата
    fine_amount      DECIMAL(12,2) NOT NULL CONSTRAINT DF_loans_fine DEFAULT 0
                     CONSTRAINT CK_loans_fine CHECK (fine_amount >= 0),
    note             NVARCHAR(300) NULL,
    CONSTRAINT CK_loans_due_after_loan CHECK (return_due_date > loan_date),
    CONSTRAINT CK_loans_return_after_loan CHECK (return_date IS NULL OR return_date >= loan_date)
);
CREATE INDEX IX_loans_copy   ON loans(copy_id);
CREATE INDEX IX_loans_reader ON loans(reader_id);
GO

/* Представление для отчёта "Активные выдачи и задолженность":
   активные выдачи с днями просрочки и начисленным штрафом */
CREATE VIEW vw_active_loans AS
SELECT
    l.id           AS loan_id,
    r.full_name    AS reader_name,
    r.ticket_number,
    b.title        AS book_title,
    c.inventory_number,
    l.loan_date,
    l.return_due_date,
    l.return_date,
    l.fine_amount,
    CASE
        WHEN l.return_date IS NULL AND l.return_due_date < SYSDATETIME()
            THEN DATEDIFF(DAY, l.return_due_date, SYSDATETIME())
        ELSE 0
    END AS overdue_days
FROM loans l
JOIN readers r ON r.id = l.reader_id
JOIN copies  c ON c.id = l.copy_id
JOIN books   b ON b.id = c.book_id
WHERE l.return_date IS NULL;
GO

/* Представление для расчёта доступности экземпляров по книге и лимитов читателя */
CREATE VIEW vw_copy_availability AS
SELECT
    c.id AS copy_id,
    c.book_id,
    c.inventory_number,
    CASE WHEN EXISTS (SELECT 1 FROM loans l WHERE l.copy_id = c.id AND l.return_date IS NULL)
         THEN N'на руках'
         ELSE c.status
    END AS effective_status
FROM copies c;
GO
