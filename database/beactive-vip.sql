-- Database del back office del nuovo sito Beactive (www.beactive.vip): news e immagini caricate.
-- Rieseguibile (idempotente). Lo lancia deploy/setup-admin.ps1 -Database sul database BeactiveVIP.

IF OBJECT_ID(N'dbo.News', N'U') IS NULL
CREATE TABLE dbo.News (
  Categoria    nvarchar(50)   NOT NULL,
  Slug         nvarchar(120)  NOT NULL,
  Titolo       nvarchar(250)  NOT NULL,
  Stato        nvarchar(20)   NOT NULL,            -- pubblicata | bozza
  Data         char(10)       NULL,                -- AAAA-MM-GG
  Dati         nvarchar(max)  NOT NULL,            -- scheda completa in JSON (titoli, corpo, immagini, campi di import)
  Creata       datetime2(0)   NOT NULL CONSTRAINT DF_News_Creata DEFAULT SYSUTCDATETIME(),
  Modificata   datetime2(0)   NOT NULL CONSTRAINT DF_News_Modificata DEFAULT SYSUTCDATETIME(),
  ModificataDa nvarchar(100)  NULL,
  CONSTRAINT PK_News PRIMARY KEY (Categoria, Slug),
  CONSTRAINT CK_News_Dati CHECK (ISJSON(Dati) = 1),
  CONSTRAINT CK_News_Stato CHECK (Stato IN (N'pubblicata', N'bozza'))
);
GO

-- Categorie, impostazioni della pagina /news/ e archivio delle news non rifatte (stessi JSON di prima)
IF OBJECT_ID(N'dbo.NewsImpostazioni', N'U') IS NULL
CREATE TABLE dbo.NewsImpostazioni (
  Nome       nvarchar(50)  NOT NULL CONSTRAINT PK_NewsImpostazioni PRIMARY KEY,   -- categorie | indice | archivio
  Dati       nvarchar(max) NOT NULL CONSTRAINT CK_NewsImpostazioni_Dati CHECK (ISJSON(Dati) = 1),
  Modificata datetime2(0)  NOT NULL CONSTRAINT DF_NewsImpostazioni_Modificata DEFAULT SYSUTCDATETIME()
);
GO

-- Immagini caricate dal back office, servite come /img_news/<nome>
IF OBJECT_ID(N'dbo.NewsImmagini', N'U') IS NULL
CREATE TABLE dbo.NewsImmagini (
  Nome      nvarchar(200)  NOT NULL CONSTRAINT PK_NewsImmagini PRIMARY KEY,
  Contenuto varbinary(max) NOT NULL,
  Creata    datetime2(0)   NOT NULL CONSTRAINT DF_NewsImmagini_Creata DEFAULT SYSUTCDATETIME(),
  CreataDa  nvarchar(100)  NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_News_Stato_Data' AND object_id = OBJECT_ID(N'dbo.News'))
  CREATE INDEX IX_News_Stato_Data ON dbo.News (Stato, Data DESC);
GO
