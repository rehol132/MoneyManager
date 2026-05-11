USE master;
GO

-- =============================================
-- УДАЛЕНИЕ СТАРОЙ БАЗЫ ДАННЫХ
-- =============================================
IF DB_ID('MoneyManager') IS NOT NULL
BEGIN
    -- Завершаем все активные подключения к базе
    ALTER DATABASE MoneyManager SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE MoneyManager;
    PRINT '✅ База данных MoneyManager удалена';
END
ELSE
BEGIN
    PRINT 'ℹ️ База данных MoneyManager не существовала';
END
GO

-- =============================================
-- СОЗДАНИЕ НОВОЙ БАЗЫ ДАННЫХ
-- =============================================
CREATE DATABASE MoneyManager;
GO

USE MoneyManager;
GO

PRINT '✅ База данных MoneyManager создана';

-- =============================================
-- СОЗДАНИЕ ТАБЛИЦ
-- =============================================

-- Таблица валют
CREATE TABLE CURRENCIES (
    code CHAR(3) PRIMARY KEY,
    name NVARCHAR(50) NOT NULL,
    symbol NVARCHAR(5) NULL,
    exchange_rate DECIMAL(18,6) DEFAULT 1.000000 CHECK (exchange_rate > 0),
    is_base BIT DEFAULT 0,
    updated_at DATETIME2 DEFAULT SYSUTCDATETIME()
);
GO

-- Таблица пользователей
CREATE TABLE USERS (
    id INT IDENTITY(1,1) PRIMARY KEY,
    username NVARCHAR(50) UNIQUE NOT NULL CHECK (LEN(username) >= 3),
    password_hash NVARCHAR(256) NOT NULL,
    email NVARCHAR(100) UNIQUE NOT NULL,
    first_name NVARCHAR(50) NULL,
    last_name NVARCHAR(50) NULL,
    date_of_birth DATE NULL CHECK (date_of_birth < GETDATE()),
    phone NVARCHAR(20) NULL,
    avatar_path NVARCHAR(500) NULL,
    monthly_salary DECIMAL(18,2) DEFAULT 0.00 CHECK (monthly_salary >= 0),
    target_savings DECIMAL(18,2) DEFAULT 0.00 CHECK (target_savings >= 0),
    default_currency CHAR(3) NOT NULL,
    theme_pref NVARCHAR(20) DEFAULT N'Light' CHECK (theme_pref IN (N'Light', N'Dark', N'System')),
    created_at DATETIME2 DEFAULT SYSUTCDATETIME(),
    last_login DATETIME2 NULL,
    is_active BIT DEFAULT 1,
    CONSTRAINT FK_Users_Currency FOREIGN KEY (default_currency) REFERENCES CURRENCIES(code)
);
GO

-- Таблица счетов
CREATE TABLE ACCOUNTS (
    id INT IDENTITY(1,1) PRIMARY KEY,
    user_id INT NOT NULL,
    currency_code CHAR(3) NOT NULL,
    name NVARCHAR(50) NOT NULL CHECK (LEN(name) >= 1),
    type NVARCHAR(20) CHECK (type IN (N'Cash', N'Bank', N'Card', N'Savings')),
    initial_balance DECIMAL(18,2) DEFAULT 0.00,
    current_balance DECIMAL(18,2) DEFAULT 0.00 CHECK (current_balance >= -1000000.00),
    is_active BIT DEFAULT 1,
    created_at DATETIME2 DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Accounts_User FOREIGN KEY (user_id) REFERENCES USERS(id) ON DELETE CASCADE,
    CONSTRAINT FK_Accounts_Currency FOREIGN KEY (currency_code) REFERENCES CURRENCIES(code)
);
GO

-- Таблица категорий
CREATE TABLE CATEGORIES (
    id INT IDENTITY(1,1) PRIMARY KEY,
    user_id INT NULL,
    parent_id INT NULL,
    name NVARCHAR(50) NOT NULL CHECK (LEN(name) >= 1),
    type NVARCHAR(10) CHECK (type IN (N'Income', N'Expense')),
    color_hex CHAR(7) NULL,
    is_system BIT DEFAULT 0,
    created_at DATETIME2 DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Categories_User FOREIGN KEY (user_id) REFERENCES USERS(id) ON DELETE SET NULL,
    CONSTRAINT FK_Categories_Parent FOREIGN KEY (parent_id) REFERENCES CATEGORIES(id) ON DELETE NO ACTION
);
GO

-- Таблица транзакций
CREATE TABLE TRANSACTIONS (
    id INT IDENTITY(1,1) PRIMARY KEY,
    user_id INT NOT NULL,
    account_id INT NOT NULL,
    category_id INT NOT NULL,
    currency_code CHAR(3) NOT NULL,
    type NVARCHAR(10) CHECK (type IN (N'Income', N'Expense', N'Transfer')),
    amount DECIMAL(18,2) CHECK (amount > 0),
    date DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    description NVARCHAR(255) NULL,
    is_recurring BIT DEFAULT 0,
    transfer_to_account_id INT NULL,
    created_at DATETIME2 DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Transactions_User FOREIGN KEY (user_id) REFERENCES USERS(id) ON DELETE CASCADE,
    CONSTRAINT FK_Transactions_Account FOREIGN KEY (account_id) REFERENCES ACCOUNTS(id) ON DELETE NO ACTION,
    CONSTRAINT FK_Transactions_Category FOREIGN KEY (category_id) REFERENCES CATEGORIES(id) ON DELETE NO ACTION,
    CONSTRAINT FK_Transactions_Currency FOREIGN KEY (currency_code) REFERENCES CURRENCIES(code),
    CONSTRAINT FK_Transactions_TransferTo FOREIGN KEY (transfer_to_account_id) REFERENCES ACCOUNTS(id)
);
GO

-- Таблица бюджетов
CREATE TABLE BUDGETS (
    id INT IDENTITY(1,1) PRIMARY KEY,
    user_id INT NOT NULL,
    category_id INT NOT NULL,
    currency_code CHAR(3) NOT NULL,
    limit_amount DECIMAL(18,2) CHECK (limit_amount > 0),
    period_start DATE NOT NULL,
    period_end DATE NOT NULL,
    alert_threshold DECIMAL(5,2) DEFAULT 0.80 CHECK (alert_threshold > 0 AND alert_threshold <= 1.00),
    is_active BIT DEFAULT 1,
    created_at DATETIME2 DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Budgets_User FOREIGN KEY (user_id) REFERENCES USERS(id) ON DELETE CASCADE,
    CONSTRAINT FK_Budgets_Category FOREIGN KEY (category_id) REFERENCES CATEGORIES(id),
    CONSTRAINT FK_Budgets_Currency FOREIGN KEY (currency_code) REFERENCES CURRENCIES(code),
    CONSTRAINT CHK_Budgets_Dates CHECK (period_end > period_start),
    CONSTRAINT UC_Budgets_UserCategoryPeriod UNIQUE (user_id, category_id, period_start, period_end)
);
GO

-- Таблица напоминаний
CREATE TABLE REMINDERS (
    id INT IDENTITY(1,1) PRIMARY KEY,
    user_id INT NOT NULL,
    title NVARCHAR(100) NOT NULL,
    remind_date DATETIME2 NOT NULL,
    recurrence_rule NVARCHAR(20) DEFAULT N'None' CHECK (recurrence_rule IN (N'None', N'Daily', N'Weekly', N'Monthly', N'Yearly')),
    is_completed BIT DEFAULT 0,
    notes NVARCHAR(255) NULL,
    created_at DATETIME2 DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Reminders_User FOREIGN KEY (user_id) REFERENCES USERS(id) ON DELETE CASCADE,
    CONSTRAINT CHK_Reminders_Date CHECK (remind_date >= GETDATE()) -- Проверка: дата напоминания должна быть в будущем
);
GO

-- =============================================
-- СОЗДАНИЕ ИНДЕКСОВ
-- =============================================
CREATE UNIQUE INDEX UX_Currencies_IsBase ON CURRENCIES(is_base) WHERE is_base = 1;
CREATE INDEX IX_Transactions_Period ON TRANSACTIONS(user_id, date);
CREATE INDEX IX_Transactions_Category ON TRANSACTIONS(category_id);
CREATE INDEX IX_Budgets_Period ON BUDGETS(user_id, period_start, period_end);
GO

PRINT '✅ Все таблицы созданы';

-- =============================================
-- ЗАПОЛНЕНИЕ ДАННЫМИ
-- =============================================

-- Валюты
INSERT INTO CURRENCIES (code, name, symbol, exchange_rate, is_base) VALUES
('RUB', N'Российский рубль', N'₽', 1.000000, 1),
('USD', N'Доллар США', N'$', 76.0535, 0),
('EUR', N'Евро', N'€', 89.6256, 0),
('CNY', N'Китайский юань', N'¥', 11.1457, 0),
('GBP', N'Фунт стерлингов', N'£', 102.8395, 0);
GO

-- Категории
INSERT INTO CATEGORIES (name, type, is_system, color_hex) VALUES
(N'Зарплата', N'Income', 1, '#4CAF50'),
(N'Премия', N'Income', 1, '#8BC34A'),
(N'Подработка', N'Income', 1, '#CDDC39'),
(N'Инвестиции', N'Income', 1, '#FFEB3B'),
(N'Подарки', N'Income', 1, '#FFC107'),
(N'Еда и продукты', N'Expense', 1, '#FF5722'),
(N'Кафе и рестораны', N'Expense', 1, '#FF9800'),
(N'Транспорт', N'Expense', 1, '#2196F3'),
(N'Такси', N'Expense', 1, '#03A9F4'),
(N'Бензин', N'Expense', 1, '#00BCD4'),
(N'Развлечения', N'Expense', 1, '#9C27B0'),
(N'Кино', N'Expense', 1, '#673AB7'),
(N'Коммунальные услуги', N'Expense', 1, '#607D8B'),
(N'Интернет', N'Expense', 1, '#795548'),
(N'Мобильная связь', N'Expense', 1, '#9E9E9E'),
(N'Здоровье', N'Expense', 1, '#F44336'),
(N'Лекарства', N'Expense', 1, '#E91E63'),
(N'Одежда', N'Expense', 1, '#3F51B5'),
(N'Образование', N'Expense', 1, '#607D8B'),
(N'Путешествия', N'Expense', 1, '#009688'),
(N'Прочее', N'Expense', 1, '#9E9E9E');
GO

-- Пользователи (пароль: 123456, хэш: SHA256)
INSERT INTO USERS (username, password_hash, email, first_name, last_name, date_of_birth, phone, monthly_salary, target_savings, default_currency, theme_pref, created_at, last_login) VALUES
('ivanov_alex', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', 'ivanov@mail.ru', N'Александр', N'Иванов', '1998-05-15', N'+79991234567', 95000.00, 500000.00, 'RUB', N'Light', '2025-01-15 10:30:00', '2026-04-20 08:15:00'),
('petrova_maria', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', 'maria.petrova@yandex.ru', N'Мария', N'Петрова', '2001-11-22', N'+79997654321', 65000.00, 200000.00, 'RUB', N'Dark', '2025-03-22 09:15:00', '2026-04-19 21:45:00');
GO

-- Счета
INSERT INTO ACCOUNTS (user_id, currency_code, name, type, initial_balance, current_balance, created_at) VALUES
(1, 'RUB', N'Тинькофф Black', N'Card', 50000.00, 50000.00, '2025-01-15 10:36:00'),
(1, 'RUB', N'Наличные', N'Cash', 5000.00, 5000.00, '2025-01-15 10:35:00'),
(1, 'RUB', N'Сбербанк вклад', N'Savings', 100000.00, 100000.00, '2025-01-15 10:37:00'),
(2, 'RUB', N'Альфа-Карта', N'Card', 75000.00, 75000.00, '2025-03-22 09:21:00'),
(2, 'RUB', N'СберВклад', N'Savings', 100000.00, 100000.00, '2025-03-22 09:25:00');
GO

-- Транзакции (исторические данные, даты могут быть в прошлом)
INSERT INTO TRANSACTIONS (user_id, account_id, category_id, currency_code, type, amount, date, description) VALUES
(1, 1, 1, 'RUB', N'Income', 95000.00, '2026-01-05 09:00:00', N'Зарплата за декабрь'),
(1, 1, 6, 'RUB', N'Expense', 18500.00, '2026-01-08 14:30:00', N'Продукты в Ашане'),
(1, 2, 8, 'RUB', N'Expense', 3200.00, '2026-01-12 08:15:00', N'Проездной на месяц'),
(1, 1, 13, 'RUB', N'Expense', 6500.00, '2026-01-15 10:00:00', N'Коммуналка за январь'),
(1, 1, 11, 'RUB', N'Expense', 4500.00, '2026-01-20 19:30:00', N'Кино и кафе'),
(1, 1, 1, 'RUB', N'Income', 95000.00, '2026-02-05 09:00:00', N'Зарплата за январь'),
(1, 1, 2, 'RUB', N'Income', 15000.00, '2026-02-10 09:05:00', N'Премия за проект'),
(1, 1, 6, 'RUB', N'Expense', 14200.00, '2026-02-09 15:20:00', N'Продукты'),
(1, 1, 7, 'RUB', N'Expense', 4500.00, '2026-02-14 19:30:00', N'Ресторан на День Святого Валентина'),
(1, 1, 18, 'RUB', N'Expense', 12000.00, '2026-02-20 13:00:00', N'Зимняя куртка'),
(1, 1, 1, 'RUB', N'Income', 95000.00, '2026-03-05 09:00:00', N'Зарплата за февраль'),
(1, 1, 6, 'RUB', N'Expense', 16800.00, '2026-03-07 12:30:00', N'Продукты'),
(1, 1, 19, 'RUB', N'Expense', 25000.00, '2026-03-12 11:00:00', N'Курсы повышения квалификации'),
(1, 2, 10, 'RUB', N'Expense', 4000.00, '2026-03-18 16:45:00', N'Бензин'),
(1, 1, 20, 'RUB', N'Expense', 45000.00, '2026-03-25 10:00:00', N'Путёвка в Турцию'),
(1, 1, 1, 'RUB', N'Income', 95000.00, '2026-04-05 09:00:00', N'Зарплата за март'),
(1, 1, 6, 'RUB', N'Expense', 11200.00, '2026-04-08 14:15:00', N'Продукты'),
(1, 1, 14, 'RUB', N'Expense', 650.00, '2026-04-10 10:30:00', N'Интернет'),
(1, 1, 15, 'RUB', N'Expense', 450.00, '2026-04-10 10:35:00', N'Мобильная связь'),
(1, 1, 16, 'RUB', N'Expense', 1200.00, '2026-04-15 14:00:00', N'Витамины'),
(2, 4, 1, 'RUB', N'Income', 65000.00, '2026-03-05 09:00:00', N'Зарплата'),
(2, 4, 6, 'RUB', N'Expense', 22000.00, '2026-03-08 16:20:00', N'Продукты и бытовая химия'),
(2, 4, 18, 'RUB', N'Expense', 8500.00, '2026-03-15 13:00:00', N'Весенняя одежда'),
(2, 4, 11, 'RUB', N'Expense', 2000.00, '2026-03-20 19:30:00', N'Концерт'),
(2, 4, 1, 'RUB', N'Income', 65000.00, '2026-04-05 09:00:00', N'Зарплата'),
(2, 4, 6, 'RUB', N'Expense', 13500.00, '2026-04-09 11:45:00', N'Продукты');
GO

-- Бюджеты
INSERT INTO BUDGETS (user_id, category_id, currency_code, limit_amount, period_start, period_end, alert_threshold) VALUES
(1, 6, 'RUB', 20000.00, '2026-04-01', '2026-04-30', 0.80),
(1, 7, 'RUB', 10000.00, '2026-04-01', '2026-04-30', 0.75),
(1, 11, 'RUB', 8000.00, '2026-04-01', '2026-04-30', 0.80),
(2, 6, 'RUB', 18000.00, '2026-04-01', '2026-04-30', 0.85),
(2, 18, 'RUB', 10000.00, '2026-04-01', '2026-04-30', 0.80);
GO

-- Напоминания
-- ИСПРАВЛЕНО: Используем DATEADD, чтобы даты всегда были в будущем относительно момента запуска скрипта
INSERT INTO REMINDERS (user_id, title, remind_date, recurrence_rule, notes) VALUES
(1, N'Оплатить коммунальные услуги', DATEADD(day, 1, GETDATE()), N'Monthly', N'Квартплата до 1 числа'),
(1, N'Пополнить проездной', DATEADD(day, 5, GETDATE()), N'Monthly', N'Проездной заканчивается'),
(2, N'Оплатить кредит', DATEADD(day, 15, GETDATE()), N'Monthly', N'Ежемесячный платёж'),
(2, N'Купить продукты', DATEADD(day, 20, GETDATE()), N'Weekly', N'Закупка на неделю'),
(1, N'День рождения мамы', DATEADD(day, 40, GETDATE()), N'Yearly', N'Купить подарок');
GO

PRINT '✅ Данные успешно добавлены';

-- =============================================
-- ПРОВЕРКА РЕЗУЛЬТАТА
-- =============================================
PRINT '';
PRINT '========================================';
PRINT 'СТАТИСТИКА БАЗЫ ДАННЫХ:';
PRINT '========================================';

SELECT '💰 Валюты' as Описание, COUNT(*) as Количество FROM CURRENCIES
UNION ALL
SELECT '👥 Пользователи', COUNT(*) FROM USERS
UNION ALL
SELECT '📊 Счета', COUNT(*) FROM ACCOUNTS
UNION ALL
SELECT '📁 Категории', COUNT(*) FROM CATEGORIES
UNION ALL
SELECT '💳 Транзакции', COUNT(*) FROM TRANSACTIONS
UNION ALL
SELECT '📈 Бюджеты', COUNT(*) FROM BUDGETS
UNION ALL
SELECT '⏰ Напоминания', COUNT(*) FROM REMINDERS;

PRINT '';
PRINT '========================================';
PRINT '✅ БАЗА ДАННЫХ ГОТОВА К РАБОТЕ!';
PRINT '========================================';
PRINT 'Логин: ivanov_alex';
PRINT 'Пароль: 123456';
PRINT '';
PRINT 'Логин: petrova_maria';
PRINT 'Пароль: 123456';
PRINT '========================================';
USE MoneyManager;
GO
-- Разрешаем NULL в столбце email
ALTER TABLE USERS
ALTER COLUMN email NVARCHAR(100) NULL;
GO

SELECT * FROM USERS