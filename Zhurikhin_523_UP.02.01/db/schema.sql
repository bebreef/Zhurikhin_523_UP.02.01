USE [master]
GO
IF DB_ID(N'Toys') IS NULL EXEC(N'CREATE DATABASE [Toys]');
GO
USE [Toys]
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF DB_NAME() <> N'Toys' OR OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL
    THROW 50001, N'Нужна пустая база Toys. Существующие данные не изменены.', 1;
CREATE TABLE [dbo].[UserRoles] (
    [ID] [int] NOT NULL,
    [RoleName] [nvarchar](255) NOT NULL,
    PRIMARY KEY ([ID])
);
INSERT INTO [dbo].[UserRoles] VALUES (1, N'Администратор');
INSERT INTO [dbo].[UserRoles] VALUES (2, N'Менеджер');
INSERT INTO [dbo].[UserRoles] VALUES (3, N'Авторизованный клиент');
CREATE TABLE [dbo].[Users] (
    [ID] [int] NOT NULL,
    [UserRoleID] [int] NOT NULL,
    [FullName] [nvarchar](255) NOT NULL,
    [Login] [nvarchar](255) NOT NULL,
    [Password] [nvarchar](50) NOT NULL,
    PRIMARY KEY ([ID]),
    FOREIGN KEY ([UserRoleID]) REFERENCES [dbo].[UserRoles] ([ID])
);
INSERT INTO [dbo].[Users] VALUES (1, 1, N'Ворсин Петр Евгеньевич', N'94d5ous@gmail.com', N'uzWC67');
INSERT INTO [dbo].[Users] VALUES (2, 1, N'Старикова Елена Павловна', N'uth4iz@mail.com', N'2L6KZG');
INSERT INTO [dbo].[Users] VALUES (3, 1, N'Одинцов Серафим Артёмович', N'yzls62@outlook.com', N'JlFRCZ');
INSERT INTO [dbo].[Users] VALUES (4, 2, N'Михайлюк Анна Вячеславовна', N'1diph5e@tutanota.com', N'8ntwUp');
INSERT INTO [dbo].[Users] VALUES (5, 2, N'Ситдикова Елена Анатольевна', N'tjde7c@yahoo.com', N'YOyhfR');
INSERT INTO [dbo].[Users] VALUES (6, 2, N'Никифорова Весения Николаевна', N'wpmrc3do@tutanota.com', N'RSbvHv');
INSERT INTO [dbo].[Users] VALUES (7, 3, N'Степанов Михаил Артёмович', N'5d4zbu@tutanota.com', N'rwVDh9');
INSERT INTO [dbo].[Users] VALUES (8, 3, N'Ворсин Петр Евгеньевич', N'ptec8ym@yahoo.com', N'LdNyos');
INSERT INTO [dbo].[Users] VALUES (9, 3, N'Старикова Елена Павловна', N'1qz4kw@mail.com', N'gynQMT');
INSERT INTO [dbo].[Users] VALUES (10, 3, N'Сазонов Руслан Германович', N'4np6se@mail.com', N'AtnDjr');
CREATE TABLE [dbo].[Manufacturers] (
    [ID] [int] NOT NULL,
    [ManufacturerName] [nvarchar](255) NOT NULL,
    PRIMARY KEY ([ID])
);
INSERT INTO [dbo].[Manufacturers] VALUES (1, N'ABSпластик');
INSERT INTO [dbo].[Manufacturers] VALUES (2, N'BambiniFelici');
INSERT INTO [dbo].[Manufacturers] VALUES (3, N'Junion');
CREATE TABLE [dbo].[Suppliers] (
    [ID] [int] NOT NULL,
    [SupplierName] [nvarchar](255) NOT NULL,
    PRIMARY KEY ([ID])
);
INSERT INTO [dbo].[Suppliers] VALUES (1, N'Pikeshop');
INSERT INTO [dbo].[Suppliers] VALUES (2, N'Playbig');
INSERT INTO [dbo].[Suppliers] VALUES (3, N'Knauf');
INSERT INTO [dbo].[Suppliers] VALUES (4, N'CHILITOY');
INSERT INTO [dbo].[Suppliers] VALUES (5, N'Vinylon');
CREATE TABLE [dbo].[ProductCategories] (
    [ID] [int] NOT NULL,
    [CategoryName] [nvarchar](255) NOT NULL,
    PRIMARY KEY ([ID])
);
INSERT INTO [dbo].[ProductCategories] VALUES (1, N'Игровой набор');
INSERT INTO [dbo].[ProductCategories] VALUES (2, N'Конструктор');
INSERT INTO [dbo].[ProductCategories] VALUES (3, N'Детский музыкальный инструмент');
INSERT INTO [dbo].[ProductCategories] VALUES (4, N'Машинка');
CREATE TABLE [dbo].[Products] (
    [ID] [nvarchar](50) NOT NULL,
    [ProductName] [nvarchar](255) NOT NULL,
    [MeasurmentUnit] [nvarchar](50) NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [SupplierID] [int] NOT NULL,
    [ManufacturerID] [int] NOT NULL,
    [ProductCategoriesID] [int] NOT NULL,
    [DiscountPercentage] [int] NOT NULL,
    [StockQuantity] [int] NOT NULL,
    [Description] [nvarchar](255) NOT NULL,
    [Photo] [nvarchar](255) NULL,
    PRIMARY KEY ([ID]),
    FOREIGN KEY ([ManufacturerID]) REFERENCES [dbo].[Manufacturers] ([ID]),
    FOREIGN KEY ([ProductCategoriesID]) REFERENCES [dbo].[ProductCategories] ([ID]),
    FOREIGN KEY ([SupplierID]) REFERENCES [dbo].[Suppliers] ([ID])
);
INSERT INTO [dbo].[Products] VALUES (N'PMEZMH', N'Детский игровой набор машинок Щенячий патруль / Dogs mini . 9 героев + 9 инерфионных машинок', N'шт.', 1414, 1, 1, 1, 22, 50, N'Детский набор машинок с героями мультсериала «Щенячий патруль» подойдет как для мальчиков, так и для девочек. В детский набор входит 9 фигурок щенков спасателей. ', N'1.jpg');
INSERT INTO [dbo].[Products] VALUES (N'BPV4MM', N'Конструктор Гарри Поттер Сова Букля 630 деталей совместим с lego harry potter, лего совместимый)', N'шт.', 771, 2, 1, 2, 15, 26, N'Коллекционная модель Букля состоит из множества потрясающих элементов, а также специального механизма внутри. С его помощью можно плавно поднимать-опускать крылья птицы.', N'2.jpg');
INSERT INTO [dbo].[Products] VALUES (N'JVL42J', N'Музыкальные инструменты для детей, ксилофон, барабаны, развивающие игрушки, игрушки для детей', N'шт.', 2750, 2, 2, 3, 15, 0, N'Откройте мир музыки для вашего ребенка с этой уникальной игрушкой! Это многофункциональное музыкальное чудо объединяет в себе всё, что нужно для творческого развития.', N'3.jpg');
INSERT INTO [dbo].[Products] VALUES (N'F895RB', N'Машинка игрушка диско шар светящаяся музыкальная', N'шт.', 368, 3, 1, 4, 6, 7, N'Светящаяся музыкальная машина с диско шаром переливается разными цветами, играет ритмичные мелодии, объезжает препятствия и крутится, поэтому с ней точно не будет скучно.', N'4.jpg');
INSERT INTO [dbo].[Products] VALUES (N'3XBOTN', N'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track, с машинкой и удобным хранением, HTK16', N'шт.', 3426, 3, 2, 1, 10, 21, N'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track с металлической дорожкой и петлёй-циклоном. Участники соревнуются в скорости и ловкости, запуская машинку по трассе.', N'5.jpg');
INSERT INTO [dbo].[Products] VALUES (N'3L7RCZ', N'Игровой набор с деревянными машинками Стройплощадка Кран-Паркс, Junion', N'шт.', 7400, 3, 3, 1, 15, 0, N'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', N'6.jpg');
INSERT INTO [dbo].[Products] VALUES (N'S72AM3', N'Синтезатор детский с микрофоном 61 клавиша', N'шт.', 1749, 4, 3, 3, 10, 35, N'Откройте для ребенка дверь в мир музыки с детским синтезатором! Этот компактный инструмент с микрофоном станет верным другом для юных музыкантов, помогая им развивать творческий потенциал и получать удовольствие от игры.', N'7.jpg');
INSERT INTO [dbo].[Products] VALUES (N'2G3280', N'Деревянный игровой набор JUNION Стройплощадка "Кран-Паркс" с подъёмным, строительным краном и машинками, 18 предметов, подвижные элементы', N'шт.', 1624, 5, 3, 1, 9, 20, N'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', N'8.jpg');
INSERT INTO [dbo].[Products] VALUES (N'MIO8YV', N'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', N'шт.', 305, 5, 2, 3, 9, 31, N'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', N'9.jpg');
INSERT INTO [dbo].[Products] VALUES (N'UER2QD', N'Большой набор опытов и экспериментов для детей 14 в 1', N'шт.', 2506, 5, 2, 1, 8, 27, N'Большой набор опытов и экспериментов для детей 14 в 1', N'10.jpg');
CREATE TABLE [dbo].[PVZs] (
    [ID] [int] NOT NULL,
    [PostalCode] [int] NOT NULL,
    [Address] [nvarchar](255) NOT NULL,
    PRIMARY KEY ([ID])
);
INSERT INTO [dbo].[PVZs] VALUES (1, 420151, N'г. Лесной, ул. Вишневая, 32');
INSERT INTO [dbo].[PVZs] VALUES (2, 125061, N'г. Лесной, ул. Подгорная, 8');
INSERT INTO [dbo].[PVZs] VALUES (3, 630370, N'г. Лесной, ул. Шоссейная, 24');
INSERT INTO [dbo].[PVZs] VALUES (4, 400562, N'г. Лесной, ул. Зеленая, 32');
INSERT INTO [dbo].[PVZs] VALUES (5, 614510, N'г. Лесной, ул. Маяковского, 47');
INSERT INTO [dbo].[PVZs] VALUES (6, 410542, N'г. Лесной, ул. Светлая, 46');
INSERT INTO [dbo].[PVZs] VALUES (7, 620839, N'г. Лесной, ул. Цветочная, 8');
INSERT INTO [dbo].[PVZs] VALUES (8, 443890, N'г. Лесной, ул. Коммунистическая, 1');
INSERT INTO [dbo].[PVZs] VALUES (9, 603379, N'г. Лесной, ул. Спортивная, 46');
INSERT INTO [dbo].[PVZs] VALUES (10, 603721, N'г. Лесной, ул. Гоголя, 41');
INSERT INTO [dbo].[PVZs] VALUES (11, 410172, N'г. Лесной, ул. Северная, 13');
INSERT INTO [dbo].[PVZs] VALUES (12, 614611, N'г. Лесной, ул. Молодежная, 50');
INSERT INTO [dbo].[PVZs] VALUES (13, 454311, N'г.Лесной, ул. Новая, 19');
INSERT INTO [dbo].[PVZs] VALUES (14, 660007, N'г.Лесной, ул. Октябрьская, 19');
INSERT INTO [dbo].[PVZs] VALUES (15, 603036, N'г. Лесной, ул. Садовая, 4');
INSERT INTO [dbo].[PVZs] VALUES (16, 394060, N'г.Лесной, ул. Фрунзе, 43');
INSERT INTO [dbo].[PVZs] VALUES (17, 410661, N'г. Лесной, ул. Школьная, 50');
INSERT INTO [dbo].[PVZs] VALUES (18, 625590, N'г. Лесной, ул. Коммунистическая, 20');
INSERT INTO [dbo].[PVZs] VALUES (19, 625683, N'г. Лесной, ул. 8 Марта');
INSERT INTO [dbo].[PVZs] VALUES (20, 450983, N'г.Лесной, ул. Комсомольская, 26');
INSERT INTO [dbo].[PVZs] VALUES (21, 394782, N'г. Лесной, ул. Чехова, 3');
INSERT INTO [dbo].[PVZs] VALUES (22, 603002, N'г. Лесной, ул. Дзержинского, 28');
INSERT INTO [dbo].[PVZs] VALUES (23, 450558, N'г. Лесной, ул. Набережная, 30');
INSERT INTO [dbo].[PVZs] VALUES (24, 344288, N'г. Лесной, ул. Чехова, 1');
INSERT INTO [dbo].[PVZs] VALUES (25, 614164, N'г.Лесной,  ул. Степная, 30');
INSERT INTO [dbo].[PVZs] VALUES (26, 394242, N'г. Лесной, ул. Коммунистическая, 43');
INSERT INTO [dbo].[PVZs] VALUES (27, 660540, N'г. Лесной, ул. Солнечная, 25');
INSERT INTO [dbo].[PVZs] VALUES (28, 125837, N'г. Лесной, ул. Шоссейная, 40');
INSERT INTO [dbo].[PVZs] VALUES (29, 125703, N'г. Лесной, ул. Партизанская, 49');
INSERT INTO [dbo].[PVZs] VALUES (30, 625283, N'г. Лесной, ул. Победы, 46');
INSERT INTO [dbo].[PVZs] VALUES (31, 614753, N'г. Лесной, ул. Полевая, 35');
INSERT INTO [dbo].[PVZs] VALUES (32, 426030, N'г. Лесной, ул. Маяковского, 44');
INSERT INTO [dbo].[PVZs] VALUES (33, 450375, N'г. Лесной ул. Клубная, 44');
INSERT INTO [dbo].[PVZs] VALUES (34, 625560, N'г. Лесной, ул. Некрасова, 12');
INSERT INTO [dbo].[PVZs] VALUES (35, 630201, N'г. Лесной, ул. Комсомольская, 17');
INSERT INTO [dbo].[PVZs] VALUES (36, 190949, N'г. Лесной, ул. Мичурина, 26');
CREATE TABLE [dbo].[Status] (
    [ID] [int] NOT NULL,
    [StatusName] [nvarchar](255) NOT NULL,
    PRIMARY KEY ([ID])
);
INSERT INTO [dbo].[Status] VALUES (1, N'Завершен');
INSERT INTO [dbo].[Status] VALUES (2, N'Новый');
CREATE TABLE [dbo].[Orders] (
    [ID] [int] NOT NULL,
    [OrderDate] [datetime] NULL,
    [DeliveryDate] [datetime] NULL,
    [PVZID] [int] NOT NULL,
    [ClientID] [int] NOT NULL,
    [Code] [int] NOT NULL,
    [StatusID] [int] NOT NULL,
    PRIMARY KEY ([ID]),
    FOREIGN KEY ([PVZID]) REFERENCES [dbo].[PVZs] ([ID]),
    FOREIGN KEY ([StatusID]) REFERENCES [dbo].[Status] ([ID]),
    FOREIGN KEY ([ClientID]) REFERENCES [dbo].[Users] ([ID])
);
INSERT INTO [dbo].[Orders] VALUES (1, N'2025-02-27T00:00:00.000', N'2025-04-20T00:00:00.000', 1, 7, 901, 1);
INSERT INTO [dbo].[Orders] VALUES (2, N'2024-09-28T00:00:00.000', N'2025-04-21T00:00:00.000', 11, 8, 902, 1);
INSERT INTO [dbo].[Orders] VALUES (3, N'2025-03-21T00:00:00.000', N'2025-04-22T00:00:00.000', 2, 9, 903, 1);
INSERT INTO [dbo].[Orders] VALUES (4, N'2025-02-20T00:00:00.000', N'2025-04-23T00:00:00.000', 11, 10, 904, 1);
INSERT INTO [dbo].[Orders] VALUES (5, N'2025-03-17T00:00:00.000', N'2025-04-24T00:00:00.000', 2, 7, 905, 1);
INSERT INTO [dbo].[Orders] VALUES (6, N'2025-03-01T00:00:00.000', N'2025-04-25T00:00:00.000', 15, 8, 906, 1);
INSERT INTO [dbo].[Orders] VALUES (7, None, N'2025-04-26T00:00:00.000', 3, 9, 907, 1);
INSERT INTO [dbo].[Orders] VALUES (8, N'2025-03-31T00:00:00.000', N'2025-04-27T00:00:00.000', 19, 10, 908, 2);
INSERT INTO [dbo].[Orders] VALUES (9, N'2025-04-02T00:00:00.000', N'2025-04-28T00:00:00.000', 5, 9, 909, 2);
INSERT INTO [dbo].[Orders] VALUES (10, N'2025-04-03T00:00:00.000', N'2025-04-29T00:00:00.000', 19, 10, 910, 2);
CREATE TABLE [dbo].[OrderItems] (
    [ID] [int] NOT NULL,
    [OrderID] [int] NOT NULL,
    [ItemID] [nvarchar](50) NOT NULL,
    [Quantity] [int] NOT NULL,
    PRIMARY KEY ([ID]),
    FOREIGN KEY ([OrderID]) REFERENCES [dbo].[Orders] ([ID]),
    FOREIGN KEY ([ItemID]) REFERENCES [dbo].[Products] ([ID])
);
INSERT INTO [dbo].[OrderItems] VALUES (1, 1, N'PMEZMH', 2);
INSERT INTO [dbo].[OrderItems] VALUES (2, 1, N'BPV4MM', 2);
INSERT INTO [dbo].[OrderItems] VALUES (3, 2, N'JVL42J', 1);
INSERT INTO [dbo].[OrderItems] VALUES (4, 2, N'F895RB', 1);
INSERT INTO [dbo].[OrderItems] VALUES (5, 3, N'3XBOTN', 10);
INSERT INTO [dbo].[OrderItems] VALUES (6, 3, N'3L7RCZ', 10);
INSERT INTO [dbo].[OrderItems] VALUES (7, 4, N'S72AM3', 5);
INSERT INTO [dbo].[OrderItems] VALUES (8, 4, N'2G3280', 4);
INSERT INTO [dbo].[OrderItems] VALUES (9, 5, N'MIO8YV', 2);
INSERT INTO [dbo].[OrderItems] VALUES (10, 5, N'UER2QD', 2);
INSERT INTO [dbo].[OrderItems] VALUES (11, 6, N'PMEZMH', 2);
INSERT INTO [dbo].[OrderItems] VALUES (12, 6, N'BPV4MM', 2);
INSERT INTO [dbo].[OrderItems] VALUES (13, 7, N'JVL42J', 1);
INSERT INTO [dbo].[OrderItems] VALUES (14, 7, N'F895RB', 1);
INSERT INTO [dbo].[OrderItems] VALUES (15, 8, N'3XBOTN', 10);
INSERT INTO [dbo].[OrderItems] VALUES (16, 8, N'3L7RCZ', 10);
INSERT INTO [dbo].[OrderItems] VALUES (17, 9, N'S72AM3', 5);
INSERT INTO [dbo].[OrderItems] VALUES (18, 9, N'2G3280', 4);
INSERT INTO [dbo].[OrderItems] VALUES (19, 10, N'MIO8YV', 2);
INSERT INTO [dbo].[OrderItems] VALUES (20, 10, N'UER2QD', 2);
COMMIT TRANSACTION;
GO