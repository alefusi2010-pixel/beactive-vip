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

-- Versioni delle news: una copia completa a ogni salvataggio dal back office (per riaprirla e tornare indietro)
IF OBJECT_ID(N'dbo.NewsVersioni', N'U') IS NULL
CREATE TABLE dbo.NewsVersioni (
  Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_NewsVersioni PRIMARY KEY,
  Categoria nvarchar(50)  NOT NULL,
  Slug      nvarchar(120) NOT NULL,
  Quando    datetime2(0)  NOT NULL CONSTRAINT DF_NewsVersioni_Quando DEFAULT SYSUTCDATETIME(),
  Autore    nvarchar(100) NULL,
  Nota      nvarchar(200) NULL,
  Dati      nvarchar(max) NOT NULL CONSTRAINT CK_NewsVersioni_Dati CHECK (ISJSON(Dati) = 1)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NewsVersioni_News' AND object_id = OBJECT_ID(N'dbo.NewsVersioni'))
  CREATE INDEX IX_NewsVersioni_News ON dbo.NewsVersioni (Categoria, Slug, Id DESC);
GO

-- =====================================================================================================
-- Bea, l'assistente virtuale del sito: conversazioni con i visitatori e addestramento (back office → Bea)
-- Niente IP né cookie: la conversazione ha un identificativo casuale creato nel browser; email, telefoni,
-- codici fiscali e IBAN sono oscurati prima di salvare.
-- =====================================================================================================

IF OBJECT_ID(N'dbo.BeaConversazioni', N'U') IS NULL
CREATE TABLE dbo.BeaConversazioni (
  Id         nvarchar(40)  NOT NULL CONSTRAINT PK_BeaConversazioni PRIMARY KEY,
  Giorno     date          NOT NULL,               -- giorno italiano del primo messaggio
  Inizio     datetime2(0)  NOT NULL,               -- UTC
  Ultimo     datetime2(0)  NOT NULL,               -- UTC
  Domande    int           NOT NULL CONSTRAINT DF_BeaConversazioni_Domande DEFAULT 0,
  Verifiche  int           NOT NULL CONSTRAINT DF_BeaConversazioni_Verifiche DEFAULT 0,
  Shop       int           NOT NULL CONSTRAINT DF_BeaConversazioni_Shop DEFAULT 0
);
GO

IF OBJECT_ID(N'dbo.BeaMessaggi', N'U') IS NULL
CREATE TABLE dbo.BeaMessaggi (
  Id            bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_BeaMessaggi PRIMARY KEY,
  Conversazione nvarchar(40)  NOT NULL CONSTRAINT FK_BeaMessaggi_Conversazione REFERENCES dbo.BeaConversazioni (Id) ON DELETE CASCADE,
  Quando        datetime2(0)  NOT NULL,            -- UTC
  Giorno        date          NOT NULL,            -- giorno italiano
  Domanda       nvarchar(max) NOT NULL,
  Risposta      nvarchar(max) NOT NULL,
  Tipo          nvarchar(30)  NOT NULL,            -- tipo di richiesta (id di BeaCategorie)
  Copertura     bit           NOT NULL CONSTRAINT DF_BeaMessaggi_Copertura DEFAULT 0,   -- ha verificato la copertura
  Shop          bit           NOT NULL CONSTRAINT DF_BeaMessaggi_Shop DEFAULT 0,        -- ha proposto il passaggio allo shop
  Errore        bit           NOT NULL CONSTRAINT DF_BeaMessaggi_Errore DEFAULT 0
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BeaConversazioni_Giorno' AND object_id = OBJECT_ID(N'dbo.BeaConversazioni'))
  CREATE INDEX IX_BeaConversazioni_Giorno ON dbo.BeaConversazioni (Giorno DESC, Inizio DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BeaMessaggi_Conversazione' AND object_id = OBJECT_ID(N'dbo.BeaMessaggi'))
  CREATE INDEX IX_BeaMessaggi_Conversazione ON dbo.BeaMessaggi (Conversazione, Quando);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BeaMessaggi_Giorno_Tipo' AND object_id = OBJECT_ID(N'dbo.BeaMessaggi'))
  CREATE INDEX IX_BeaMessaggi_Giorno_Tipo ON dbo.BeaMessaggi (Giorno, Tipo) INCLUDE (Copertura, Shop);
GO

-- Addestramento: tipi di richiesta con istruzioni e parole chiave
IF OBJECT_ID(N'dbo.BeaCategorie', N'U') IS NULL
CREATE TABLE dbo.BeaCategorie (
  Id           nvarchar(30)  NOT NULL CONSTRAINT PK_BeaCategorie PRIMARY KEY,
  Ordine       int           NOT NULL,
  Nome         nvarchar(100) NOT NULL,
  Parole       nvarchar(max) NOT NULL,             -- separate da virgole
  Istruzioni   nvarchar(max) NOT NULL,
  Modificata   datetime2(0)  NOT NULL CONSTRAINT DF_BeaCategorie_Modificata DEFAULT SYSUTCDATETIME(),
  ModificataDa nvarchar(100) NULL
);
GO

-- Esempi di risposte approvate per tipo di richiesta
IF OBJECT_ID(N'dbo.BeaEsempi', N'U') IS NULL
CREATE TABLE dbo.BeaEsempi (
  Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BeaEsempi PRIMARY KEY,
  Categoria nvarchar(30)  NOT NULL CONSTRAINT FK_BeaEsempi_Categoria REFERENCES dbo.BeaCategorie (Id) ON DELETE CASCADE,
  Ordine    int           NOT NULL,
  Domanda   nvarchar(1000) NOT NULL,
  Risposta  nvarchar(max) NOT NULL,
  Creato    datetime2(0)  NOT NULL CONSTRAINT DF_BeaEsempi_Creato DEFAULT SYSUTCDATETIME(),
  CreatoDa  nvarchar(100) NULL
);
GO

-- Stile e conoscenza (testi unici)
IF OBJECT_ID(N'dbo.BeaImpostazioni', N'U') IS NULL
CREATE TABLE dbo.BeaImpostazioni (
  Nome         nvarchar(30)  NOT NULL CONSTRAINT PK_BeaImpostazioni PRIMARY KEY,   -- stile | conoscenza
  Testo        nvarchar(max) NULL,                 -- conoscenza NULL = quella pubblicata con il programma
  Modificata   datetime2(0)  NOT NULL CONSTRAINT DF_BeaImpostazioni_Modificata DEFAULT SYSUTCDATETIME(),
  ModificataDa nvarchar(100) NULL
);
GO

-- Ogni versione salvata dell'addestramento (per vedere chi ha cambiato cosa e tornare indietro)
IF OBJECT_ID(N'dbo.BeaStorico', N'U') IS NULL
CREATE TABLE dbo.BeaStorico (
  Id      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BeaStorico PRIMARY KEY,
  Quando  datetime2(0)  NOT NULL CONSTRAINT DF_BeaStorico_Quando DEFAULT SYSUTCDATETIME(),
  Autore  nvarchar(100) NULL,
  Nota    nvarchar(200) NULL,
  Dati    nvarchar(max) NOT NULL CONSTRAINT CK_BeaStorico_Dati CHECK (ISJSON(Dati) = 1)
);
GO

-- Percorso utenti sito -> shop (pagina Percorso del back office).
-- Copia delle statistiche dello shop (WooowEcomm.dbo.tblClienti_AccessiIP_Navigazione), inviata dallo shop
-- ogni 10 minuti su /admin/api/shop/statistiche: una riga per ingresso nello shop, con gli stessi passaggi
-- (flag SI/NO diventati bit). Senza IP, user agent, indirizzo, cliente o codice ordine: restano nello shop.
-- ============================================================================================================
IF OBJECT_ID(N'dbo.ShopNavigazione', N'U') IS NULL
CREATE TABLE dbo.ShopNavigazione (
  Id                     int           NOT NULL CONSTRAINT PK_ShopNavigazione PRIMARY KEY,  -- ID della riga nello shop
  DataOra                datetime2(0)  NOT NULL,             -- ingresso nello shop, ora italiana (come nello shop)
  CodRiv                 nvarchar(100) NULL,
  Dispositivo            nvarchar(250) NULL,                 -- "Mobile | Os: ... | Browser: ..."
  Mobile                 bit           NOT NULL CONSTRAINT DF_ShopNavigazione_Mobile DEFAULT 0,
  TipoServizio           nvarchar(50)  NULL,
  Comune                 nvarchar(100) NULL,
  CoperturaDaInserire    bit           NOT NULL CONSTRAINT DF_ShopNavigazione_CDI DEFAULT 0,  -- offerta scelta, modulo copertura
  CoperturaInserita      bit           NOT NULL CONSTRAINT DF_ShopNavigazione_CI DEFAULT 0,   -- verifica eseguita
  CoperturaEsito         nvarchar(50)  NULL,                 -- OK / KO
  AnomaliaCopertura      nvarchar(50)  NULL,
  PaginaDatiAnagrafici   bit           NOT NULL CONSTRAINT DF_ShopNavigazione_PDA DEFAULT 0,
  DatiAnagrafici         bit           NOT NULL CONSTRAINT DF_ShopNavigazione_DA DEFAULT 0,
  ErroreDatiAnagrafici   nvarchar(50)  NULL,
  SceltaPagamento        bit           NOT NULL CONSTRAINT DF_ShopNavigazione_SP DEFAULT 0,
  TipoPagamento          nvarchar(50)  NULL,
  PagamentoNonValido     nvarchar(50)  NULL,
  Ordine                 bit           NOT NULL CONSTRAINT DF_ShopNavigazione_Ordine DEFAULT 0,
  ContrattoFirmato       bit           NOT NULL CONSTRAINT DF_ShopNavigazione_CF DEFAULT 0,
  Ricevuta               datetime2(0)  NOT NULL CONSTRAINT DF_ShopNavigazione_Ricevuta DEFAULT SYSUTCDATETIME()  -- ultimo invio dallo shop
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ShopNavigazione_DataOra' AND object_id = OBJECT_ID(N'dbo.ShopNavigazione'))
CREATE INDEX IX_ShopNavigazione_DataOra ON dbo.ShopNavigazione (DataOra) INCLUDE (CodRiv, Mobile, CoperturaInserita, CoperturaEsito, PaginaDatiAnagrafici, DatiAnagrafici, SceltaPagamento, Ordine, ContrattoFirmato);
GO
-- Indirizzo della verifica copertura: lo shop lo manda solo se la verifica non ha dato esito positivo
-- (non coperto o anomalia), per la scheda "Copertura senza esito". Diventa NULL se poi la verifica va a buon fine.
IF COL_LENGTH(N'dbo.ShopNavigazione', N'Indirizzo') IS NULL
  ALTER TABLE dbo.ShopNavigazione ADD Indirizzo nvarchar(150) NULL, Civico nvarchar(30) NULL;
GO
-- Indirizzi scritti male corretti dallo shop (CorrezioneIndirizzo.cs, tabella tblShop_CorrezioniIndirizzo nello shop):
-- una riga per prova, originale -> corretto, con il modo (AUTOMATICA, PROPOSTA, SCELTA, RIFIUTATA, ESISTENTE, NESSUNA)
-- e l'esito della copertura. Arrivano con le righe di ShopNavigazione (campo "correzioni"). Scheda "Indirizzi corretti".
IF OBJECT_ID(N'dbo.ShopCorrezioniIndirizzo', N'U') IS NULL
CREATE TABLE dbo.ShopCorrezioniIndirizzo (
  Id                  int           NOT NULL CONSTRAINT PK_ShopCorrezioniIndirizzo PRIMARY KEY,  -- ID della riga nello shop
  IdNavigazione       int           NOT NULL,             -- ShopNavigazione.Id
  DataOra             datetime2(0)  NOT NULL,             -- ora italiana (come nello shop)
  Modo                nvarchar(20)  NOT NULL,
  ComuneOriginale     nvarchar(120) NULL,
  IndirizzoOriginale  nvarchar(150) NULL,
  CivicoOriginale     nvarchar(30)  NULL,
  ComuneCorretto      nvarchar(120) NULL,
  IndirizzoCorretto   nvarchar(150) NULL,
  CivicoCorretto      nvarchar(30)  NULL,
  Punteggio           int           NOT NULL CONSTRAINT DF_ShopCorrezioniIndirizzo_Punteggio DEFAULT 0,
  Proposte            nvarchar(500) NULL,
  Esito               nvarchar(10)  NULL,                 -- OK / KO
  Ricevuta            datetime2(0)  NOT NULL CONSTRAINT DF_ShopCorrezioniIndirizzo_Ricevuta DEFAULT SYSUTCDATETIME()
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ShopCorrezioniIndirizzo_DataOra' AND object_id = OBJECT_ID(N'dbo.ShopCorrezioniIndirizzo'))
CREATE INDEX IX_ShopCorrezioniIndirizzo_DataOra ON dbo.ShopCorrezioniIndirizzo (DataOra);
GO

-- Comportamento dei visitatori del sito (back office → Visite): statistiche anonime di prima parte (codice della sola visita;
-- codice del browser solo con il consenso alle statistiche), niente IP, niente testi digitati. Le scelte sul banner sono solo conteggi.
IF OBJECT_ID(N'dbo.VisiteSessioni', N'U') IS NULL
CREATE TABLE dbo.VisiteSessioni (
  Id          bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VisiteSessioni PRIMARY KEY,
  Sessione    varchar(24)   NOT NULL CONSTRAINT UQ_VisiteSessioni_Sessione UNIQUE,
  Visitatore  varchar(24)   NOT NULL,
  Giorno      date          NOT NULL,                 -- giorno italiano di inizio
  Inizio      datetime2(0)  NOT NULL,                 -- UTC
  Fine        datetime2(0)  NOT NULL,
  Pagine      int           NOT NULL CONSTRAINT DF_VisiteSessioni_Pagine DEFAULT 0,
  Ingresso    nvarchar(300) NULL,
  Referrer    nvarchar(150) NULL,
  Sorgente    nvarchar(100) NULL,
  Mezzo       nvarchar(60)  NULL,
  Campagna    nvarchar(150) NULL,
  CodRiv      nvarchar(40)  NULL,
  Gclid       bit           NOT NULL CONSTRAINT DF_VisiteSessioni_Gclid DEFAULT 0,
  Dispositivo nvarchar(20)  NULL,
  Browser     nvarchar(30)  NULL,
  Copertura   nvarchar(20)  NULL,                     -- ultimo esito della verifica copertura
  Verifiche   int           NOT NULL CONSTRAINT DF_VisiteSessioni_Verifiche DEFAULT 0,
  Shop        int           NOT NULL CONSTRAINT DF_VisiteSessioni_Shop DEFAULT 0,
  Bea         int           NOT NULL CONSTRAINT DF_VisiteSessioni_Bea DEFAULT 0,
  Indietro    int           NOT NULL CONSTRAINT DF_VisiteSessioni_Indietro DEFAULT 0,
  ScrollMax   int           NOT NULL CONSTRAINT DF_VisiteSessioni_ScrollMax DEFAULT 0,
  SecondiAttivi int         NOT NULL CONSTRAINT DF_VisiteSessioni_SecondiAttivi DEFAULT 0
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisiteSessioni_Giorno')
  CREATE INDEX IX_VisiteSessioni_Giorno ON dbo.VisiteSessioni (Giorno, Inizio);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisiteSessioni_Visitatore')
  CREATE INDEX IX_VisiteSessioni_Visitatore ON dbo.VisiteSessioni (Visitatore, Inizio);
GO

IF OBJECT_ID(N'dbo.VisiteEventi', N'U') IS NULL
CREATE TABLE dbo.VisiteEventi (
  Id        bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_VisiteEventi PRIMARY KEY,
  Sessione  varchar(24)   NOT NULL,
  Ora       datetime2(3)  NOT NULL,                   -- UTC
  Tipo      varchar(12)   NOT NULL,                   -- pagina, scroll, tempo, clic, copertura, shop, bea, indietro
  Pagina    nvarchar(300) NULL,
  Dettaglio nvarchar(300) NULL,
  Valore    int           NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisiteEventi_Sessione')
  CREATE INDEX IX_VisiteEventi_Sessione ON dbo.VisiteEventi (Sessione, Ora);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisiteEventi_Ora')
  CREATE INDEX IX_VisiteEventi_Ora ON dbo.VisiteEventi (Ora);
-- letture della pagina Visite: tutte le colonne che servono, senza rileggere la tabella intera
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VisiteEventi_SessioneTipo')
  CREATE INDEX IX_VisiteEventi_SessioneTipo ON dbo.VisiteEventi (Sessione, Tipo) INCLUDE (Pagina, Dettaglio, Valore);
GO

-- Scelte sul banner dei cookie: solo conteggi per giorno, senza nessun identificativo
IF OBJECT_ID(N'dbo.VisiteConsensi', N'U') IS NULL
CREATE TABLE dbo.VisiteConsensi (
  Giorno  date        NOT NULL,
  Scelta  varchar(12) NOT NULL,                       -- mostrato, accetta, rifiuta, personalizza
  Numero  int         NOT NULL,
  CONSTRAINT PK_VisiteConsensi PRIMARY KEY (Giorno, Scelta)
);
GO

-- =====================================================================================================
-- Business plan dei 4 servizi (back office → Business plan, solo amministratori).
-- Variabili del modello in JSON: i costi reali stanno solo qui, mai nel repository.
IF OBJECT_ID(N'dbo.BusinessPlan', N'U') IS NULL
CREATE TABLE dbo.BusinessPlan (
  Nome         nvarchar(50)  NOT NULL CONSTRAINT PK_BusinessPlan PRIMARY KEY,   -- principale
  Dati         nvarchar(max) NOT NULL CONSTRAINT CK_BusinessPlan_Dati CHECK (ISJSON(Dati) = 1),
  Modificata   datetime2(0)  NOT NULL CONSTRAINT DF_BusinessPlan_Modificata DEFAULT SYSUTCDATETIME(),
  ModificataDa nvarchar(100) NULL
);
GO

-- Copia delle variabili a ogni salvataggio o importazione (il back office tiene le ultime 50)
IF OBJECT_ID(N'dbo.BusinessPlanVersioni', N'U') IS NULL
CREATE TABLE dbo.BusinessPlanVersioni (
  Id     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BusinessPlanVersioni PRIMARY KEY,
  Nome   nvarchar(50)  NOT NULL,
  Quando datetime2(0)  NOT NULL CONSTRAINT DF_BusinessPlanVersioni_Quando DEFAULT SYSUTCDATETIME(),
  Autore nvarchar(100) NULL,
  Nota   nvarchar(200) NULL,
  Dati   nvarchar(max) NOT NULL CONSTRAINT CK_BusinessPlanVersioni_Dati CHECK (ISJSON(Dati) = 1)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BusinessPlanVersioni_Nome' AND object_id = OBJECT_ID(N'dbo.BusinessPlanVersioni'))
  CREATE INDEX IX_BusinessPlanVersioni_Nome ON dbo.BusinessPlanVersioni (Nome, Id DESC);
GO

-- Sessioni dello shop (www.beactive.it/shop): copia di riserva di quelle in memoria, così una pubblicazione o un riavvio
-- del programma non fanno perdere l'ordine a metà (shop/BeactiveShop/Compat/SessioniDatabase.cs). Una riga per cookie di
-- sessione; lo shop cancella da solo le righe ferme da più di 3 ore (timeout della sessione).
IF OBJECT_ID(N'dbo.ShopSessioni', N'U') IS NULL
CREATE TABLE dbo.ShopSessioni (
  Id            varchar(24)   NOT NULL CONSTRAINT PK_ShopSessioni PRIMARY KEY,
  Dati          nvarchar(max) NOT NULL CONSTRAINT CK_ShopSessioni_Dati CHECK (ISJSON(Dati) = 1),
  UltimoAccesso datetime2(0)  NOT NULL CONSTRAINT DF_ShopSessioni_UltimoAccesso DEFAULT SYSUTCDATETIME()
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ShopSessioni_UltimoAccesso' AND object_id = OBJECT_ID(N'dbo.ShopSessioni'))
  CREATE INDEX IX_ShopSessioni_UltimoAccesso ON dbo.ShopSessioni (UltimoAccesso);
GO
