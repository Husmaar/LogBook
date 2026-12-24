INSERT INTO BoatCategories (Title,BoatCategoryId) VALUES ('Ikke angivet',1),('Kajak',2),('Inrigger',3),('Outrigger',4),('Kano',5);
	
INSERT INTO BoatTypes (Title, Description, BoatCategoryId, BoatTypeId, SortOrder)
VALUES
    ('Semikapkajak',   NULL, 2,  0,  3),
    ('Børnekajak',     NULL, 2,  1,  0),
    ('Turkajak',       NULL, 2,  2,  4),
    ('Kapkajak',       NULL, 2,  3,  2),
    ('Polokajak',      NULL, 2,  4,  0),
    ('Inrigger',       NULL, 3,  5,  5),
    ('Gig',            NULL, 4,  6,  6),
    ('Outrigger',      NULL, 4,  7,  7),
    ('Sculler',        NULL, 2,  8,  0),
    ('Turkano',        NULL, 5,  9,  0),
    ('Kapkano',        NULL, 5, 10,  0),
    ('Øvrige både',    NULL, 1, 11,  0),
    ('Privat kajak',   NULL, 2, 12,  9),
    ('Privat kano',    NULL, 5, 13,  0),
    ('Privat båd',     NULL, 1, 14,  0),
    ('Havkajak',       NULL, 2, 15,  0),
    ('Ukendt',         NULL, 1, 16,  0);	

INSERT INTO BoatDifficulties VALUES (0,'Ukendt',NULL,NULL,16),(1,'11 - Meget stabil turkajak','Coastline',NULL,2),(2,'10 - Stabil turkajak','Cobra 55/Fenja',NULL,2),(3,'9 - Rimeligt stabil turkajak','Spica/Arrow',NULL,2),(4,'8 - Hurtig turkajak','Escape/Civicat/Viper 51',NULL,2),(5,'7 - Stabil semikapkajak','Tracer/TCR',NULL,0),(6,'6 - Rimeligt stabil semikapkajak','Citius 44/Viper 46',NULL,0),(7,'5 - Semikapkajak','Ranger/Viper 44',NULL,0),(8,'4 - Svær semikapkajak','Lancer',NULL,0),(9,'3 - Næsten kapkajak','Jacana/Spirit',NULL,0),(10,'2 - Kapkajak','Supersonic/Cinco',NULL,3),(11,'1 - Sværeste kapkajak','Warrior/Vanquish/Scorpion',NULL,3);

INSERT INTO PermissionTypes VALUES ('Korttursstyrmand','368439'),('Langtursstyrmand','368421'),('IPP 2','368447'),('Frigivet i inrigger','368442'),('Frigivet i gig','368446'),('IPP 1',NULL),('IPP 3','368598'),('Frigivet i sculler','368443');
	
INSERT INTO Destinations VALUES ('Ukendt',0),('Nord på',10),('Syd på',25);	
	
INSERT INTO Rowers
    (MemberNumber, FirstName, LastName, Email, Username, Password, CreatedAt, UpdatedAt, MemberStatus, BirthDate, PrivacyLevel, EmailOptInLevel, Comment, EppLicenseNumber)
VALUES
    (1001, 'Anders',   'Nielsen', 'anders.nielsen@mail.dk',    'anielsen',   'kode123', '2020-03-15', '2024-01-10', 1, '1985-06-12', 1, 1, NULL, NULL),
    (1002, 'Birgitte', 'Hansen', 'birgitte.hansen@mail.dk',   'bhansen',    'kode123', '2019-07-22', '2023-11-05', 1, '1990-02-28', 1, 1, NULL, NULL),
    (1003, 'Carsten',  'Pedersen', 'carsten.p@mail.dk',         'cpedersen',  'kode123', '2021-01-08', '2024-03-20', 1, '1978-11-03', 0, 1, NULL, 'EPP-10023'),
    (1004, 'Dorte',    'Christensen', 'dorte.c@webmail.dk',        'dchrist',    'kode123', '2018-09-30', '2022-08-14', 1, '1995-04-17', 1, 1, NULL, NULL),
    (1005, 'Erik',     'Jensen', 'erik.jensen@sejlklub.dk',   'ejensen',    'kode123', '2017-05-11', '2024-02-28', 1, '1972-09-25', 1, 1, 'Erfaren sejler', 'EPP-10045'),
    (1006, 'Freja',    'Andersen', 'freja.a@mail.dk',           'fandersen',  'kode123', '2022-04-19', '2024-04-01', 1, '2000-12-08', 1, 1, NULL, NULL),
    (1007, 'Gunnar',   'Larsen', 'gunnar.larsen@mail.dk',     'glarsen',    'kode123', '2016-11-03', '2023-06-17', 3, '1965-07-30', 1, 0, 'Passivt medlem', NULL),
    (1008, 'Hanne',    'Sørensen', 'hanne.s@webmail.dk',        'hsoerensen', 'kode123', '2020-08-25', '2024-01-22', 1, '1988-03-14', 0, 1, NULL, 'EPP-10067'),
    (1009, 'Ivan',     'Rasmussen', 'ivan.r@sejler.dk',          'irasmussen', 'kode123', '2019-02-14', '2023-09-09', 1, '1980-10-01', 1, 1, NULL, NULL),
    (1010, 'Jette',    'Petersen', 'jette.p@mail.dk',           'jpetersen',  'kode123', '2021-06-30', '2024-05-03', 1, '1993-01-20', 1, 1, NULL, NULL),
    (1011, 'Klaus',    'Madsen', 'k.madsen@mail.dk',          'kmadsen',    'kode123', '2015-03-07', '2022-12-11', 2, '1970-05-16', 1, 0, 'Udmeldt 2022', NULL),
    (1012, 'Lene',     'Kristensen', 'lene.k@webmail.dk',         'lkristensen','kode123', '2020-10-18', '2024-02-07', 1, '1983-08-22', 1, 1, NULL, 'EPP-10089'),
    (1013, 'Morten',   'Olsen', 'morten.o@sejlklub.dk',      'molsen',     'kode123', '2018-12-05', '2023-10-25', 1, '1976-12-31', 0, 1, NULL, NULL),
    (1014, 'Nina',     'Thomsen', 'nina.t@mail.dk',            'nthomsen',   'kode123', '2022-02-28', '2024-03-15', 1, '1998-07-04', 1, 1, NULL, NULL),
    (1015, 'Ole',      'Christiansen','ole.c@mail.dk',             'olechris',   'kode123', '2017-07-16', '2023-05-30', 1, '1968-02-09', 1, 1, 'Bestyrelsesmedlem', 'EPP-10112'),
    (1016, 'Pernille', 'Poulsen', 'pernille.p@webmail.dk',     'ppoulsen',   'kode123', '2021-09-12', '2024-01-18', 1, '1991-11-27', 1, 1, NULL, NULL),
    (1017, 'Rasmus',   'Møller', 'rasmus.m@sejler.dk',        'rmoeller',   'kode123', '2023-01-04', '2024-04-22', 1, '2001-03-15', 1, 1, NULL, NULL),
    (1018, 'Susanne',  'Jørgensen', 'susanne.j@mail.dk',         'sjoergensen','kode123', '2019-05-20', '2023-07-08', 3, '1975-06-18', 1, 0, NULL, NULL),
    (1019, 'Thomas',   'Lund', 'thomas.lund@webmail.dk',    'tlund',      'kode123', '2020-11-09', '2024-05-01', 1, '1987-09-11', 0, 1, NULL, 'EPP-10134'),
    (1020, 'Ulla',     'Dahl', 'ulla.dahl@mail.dk',         'udahl',      'kode123', '2016-04-23', '2022-10-19', 1, '1962-04-05', 1, 1, 'Juniorinstruktør', NULL);