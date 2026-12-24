# Kom godt i gang

Denne guide fører dig fra ingenting til en logbog i drift i klubben. Den har to spor:

- **Del A: prøv LogBook på din egen computer.** Start her, også selv om målet er et webhotel. Du lærer
  delene at kende, og fejl er gratis.
- **Del B: sæt LogBook i drift på et webhotel.** Kræver en Windows-hosting med .NET. Læs
  [Vælg webhotel](#1-vælg-webhotel), **før** du køber noget.

Du skal kunne åbne en terminal og kopiere kommandoer ind. Du behøver ikke kunne programmere.

## Overblik: hvad består LogBook af?

```
 Kiosk i bådehuset ──┐
   (browser)         │  HTTPS + WebSocket   ┌──────────────┐        ┌────────────┐
                     ├─────────────────────►│   LogBook    │───────►│ SQL Server │
 Administrator ──────┘                      │ (.NET-app)   │        │ (database) │
   (browser, /Admin)                        └──────────────┘        └────────────┘
```

| Del | Hvad den gør |
|---|---|
| **Kiosken** (`/`) | Den skærm, medlemmerne bruger til at skrive ture ind. Kræver ikke login. |
| **Administrationen** (`/Admin`) | Medlemmer, både, destinationer og reservationer. Kræver login. |
| **Databasen** | Her ligger alle data. Det er den, du skal tage backup af. |

Ord, du møder undervejs:

| Ord | Betydning |
|---|---|
| **.NET** | Microsofts platform, som LogBook er skrevet til. LogBook bruger version 11. |
| **SDK / runtime** | *SDK* bygger programmet (din computer). *Runtime* kører det færdige program (webhotellet). |
| **IIS** | Webserveren i Windows, som et Windows-webhotel bruger. |
| **WebSocket** | En åben forbindelse, der holder kioskens liste over igangværende ture opdateret. |
| **Connection string** | En linje tekst, der fortæller LogBook, hvor databasen er, og hvordan der logges ind. |
| **Publicere** | At samle det færdige program i én mappe, der kan kopieres til webhotellet. |

---

# Del A: Prøv LogBook på din egen computer

Kommandoerne er skrevet til PowerShell på Windows og køres fra projektets rodmappe, medmindre andet står.

## 1. Installer værktøjerne

| Værktøj | Bruges til | Tjek i terminalen |
|---|---|---|
| [.NET 11 SDK](https://dotnet.microsoft.com/download) | Bygge og køre LogBook | `dotnet --list-sdks` viser en linje med `11.` |
| [Node.js](https://nodejs.org/) (LTS) | Oversætte kioskens TypeScript | `node -v` |
| [Git](https://git-scm.com/) | Hente koden | `git --version` |
| [SQL Server Express eller Developer](https://www.microsoft.com/sql-server/sql-server-downloads) | Databasen (begge er gratis) | |
| [SQL Server Management Studio](https://learn.microsoft.com/ssms/) (SSMS) | Se og rette i databasen | |

Installer til sidst værktøjet, der opretter databasens tabeller:

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
```

Version 10 er rigtig, selv om LogBook bruger .NET 11: databasepakkerne er endnu på version 10
(se [DB.md](DB.md)).

## 2. Hent og byg koden

```powershell
git clone https://github.com/Husmaar/LogBook.git
cd LogBook
npm install --prefix LogBook.Client
npm run build:ts --prefix LogBook.Client
dotnet build LogBook.slnx
```

`build:ts` er let at glemme. De oversatte scripts ligger ikke i Git, og uden dem åbner kiosken som en side,
der ikke reagerer.

**Tjek:** Den sidste kommando slutter uden fejl (`0 Error(s)`). Advarsler (*warnings*) stopper ikke bygningen.

## 3. Lav din lokale konfiguration

Indstillinger læses fra flere steder, og det sidste vinder:

1. `appsettings.json`: fælles standardværdier. Ligger i Git, så der må **aldrig** stå kodeord i den.
2. `appsettings.Development.json` på din computer, eller `appsettings.Production.json` på webhotellet.
3. Miljøvariabler. `:` skrives som `__`, for eksempel `Database__Provider`.

Opret `LogBook.Client/appsettings.Development.json` (Git ignorerer filen):

```json
{
  "Database": { "Provider": "SqlServer" },
  "ConnectionStrings": {
    "LogBook": "Server=localhost\\SQLEXPRESS;Database=LogBook;Integrated Security=True;TrustServerCertificate=True"
  },
  "AppSettings": {
    "ApiBaseUrl": "/api",
    "LogbogSocketUrl": "ws://localhost:60441/ws/logbog"
  },
  "Auth": {
    "SuperAdmins": [ 1001 ]
  }
}
```

- `Server` skal passe til din SQL Server. `localhost\SQLEXPRESS` er standard for Express. I JSON skrives `\`
  som `\\`.
- `SuperAdmins` er medlemsnumre, der altid er administratorer. 1001 er et medlem fra testdataene i næste trin.

## 4. Opret databasen

```powershell
dotnet ef database update --project ./LogBook.Core --startup-project ./LogBook.Client
```

Kommandoen opretter databasen og tabellerne, som er tomme. Åbn derefter
[`Docs/TestDatabaseData.sql`](TestDatabaseData.sql) i SSMS, vælg databasen `LogBook` øverst, og kør filen
(F5). Den opretter bådtyper, destinationer og en række opdigtede medlemmer.

Kør så dette i samme database:

```sql
SET IDENTITY_INSERT Destinations ON;
INSERT INTO Destinations (DestinationId, Name, DistanceKm) VALUES (-1, N'Ukendt', 0), (-2, N'Anden destination', 0);
SET IDENTITY_INSERT Destinations OFF;
```

De to rækker bruger LogBook selv: `-2` er en destination, som medlemmet skriver frit, og `-1` er standardværdien.
Mangler `-2`, kan ture med en fritskrevet destination ikke gemmes.

## 5. Sæt et kodeord til administratoren

```powershell
dotnet run --no-build --project LogBook.Client -- --set-password 1001
```

Skriv et kodeord på mindst 12 tegn. Det må ikke indeholde medlemmets eller klubbens navn. Tegnene vises
ikke, mens du skriver. **Tjek:** Der står `Password set.`

## 6. Start LogBook

```powershell
dotnet run --no-build --project LogBook.Client
```

| Adresse | Det skal du se |
|---|---|
| http://localhost:60441 | Kiosken |
| http://localhost:60441/Admin | Login. Brug medlemsnummeret `1001` og dit kodeord. |

Testdataene indeholder ingen både. Opret én under **Bådliste** med et vilkårligt medlem som ejer, og prøv så
at skrive en tur ind i kiosken.
Stop LogBook med `Ctrl+C`; det skal du også gøre, før du bygger igen.

Vil du køre de automatiske test: `dotnet test LogBook.Tests`.

---

# Del B: Sæt LogBook i drift på et webhotel

## 1. Vælg webhotel

**Et almindeligt webhotel er sjældent nok.** De fleste billige webhoteller kører Linux og er lavet til PHP og
WordPress. De kan vise filer og køre PHP, men ikke et .NET-program som LogBook. Du skal bruge et
**Windows-webhotel med ASP.NET Core**.

| Krav | Hvorfor |
|---|---|
| **Windows med IIS og ASP.NET Core** | Kører selve programmet. "ASP.NET 4.x" alene er den gamle udgave og er **ikke** nok. |
| **.NET 11** | LogBook er bygget til .NET 11. Ellers skal udbyderen tillade *self-contained* programmer, se nedenfor. |
| **SQL Server (MSSQL)** | Databasen. Få hundrede MB er et fint udgangspunkt for en klub. |
| **WebSocket** | Uden den kan kiosken hverken gemme ture eller vise dem, der er på vandet. |
| **HTTPS-certifikat** | Uden for udviklingsmiljøet virker administratorlogin kun over HTTPS. |
| **FTPS eller Web Deploy** | Til at lægge filerne op. |
| **Backup af databasen** | Spørg, hvor ofte den tages, og hvordan du får data tilbage. |

LogBook kan indstilles til MySQL, men vejledningen til nye databaser virker kun med SQL Server. Vælg derfor MSSQL.

### Spørg udbyderen, før du køber

> Hej. Vi vil køre en ASP.NET Core-applikation på .NET 11 på et Windows-webhotel.
>
> 1. Er ASP.NET Core 11 Hosting Bundle installeret? Hvis ikke, må vi køre en self-contained applikation?
> 2. Er WebSocket Protocol slået til i IIS?
> 3. Er der en MSSQL-database med, og kan vi forbinde til den udefra med SQL Server Management Studio?
> 4. Er et HTTPS-certifikat inkluderet?
> 5. Hvor ofte tages der backup af databasen, og hvordan gendanner vi den?
> 6. Kan vi begrænse adgangen til siden efter IP-adresse?

### Hvilken type hosting?

| Type | Fordele | Ulemper | Passer til |
|---|---|---|---|
| **Windows-webhotel** | Udbyderen passer serveren. Overskuelig fast pris. | Du er afhængig af udbyderens .NET-version. | **De fleste klubber** |
| **Azure App Service + Azure SQL** | Microsofts egen platform. | Mere at sætte op, og prisen følger forbruget. | Klubber med en it-kyndig |
| **Windows-server (VPS)** | Fuld kontrol. | Du står selv for opdateringer, sikkerhed og backup. | Kun hvis I har en, der vil passe den |
| **PC i klubben** | Ingen månedlig udgift. | Strømsvigt, tyveri og backup er jeres eget problem. | Test |

.NET kan også køre på Linux, men det er ikke afprøvet med LogBook og er ikke beskrevet her.

I Danmark sælger blandt andre [aspnethotel.dk](https://www.aspnethotel.dk/) og
[ScanNet](https://www.scannet.dk/webhotel/) Windows-webhoteller med ASP.NET Core og MSSQL. Da siderne blev læst
i december 2026, nævnte ingen af dem .NET 11, og kun aspnethotel.dk nævnte WebSocket. Det er eksempler og ikke
anbefalinger, så stil spørgsmålene ovenfor.

### Hvis webhotellet ikke har .NET 11

Så kan du lægge .NET med op sammen med programmet. Det kaldes *self-contained* og fylder mere. Webhotellet skal
stadig have IIS med ASP.NET Core-modulet og tillade, at programmet starter. Med denne løsning er det dig, der
skal publicere igen for at få sikkerhedsopdateringer til .NET.

Microsoft understøtter .NET 11 til **14. november 2028**
([oversigt](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)). Inden da skal LogBook opgraderes.

## 2. Opret databasen

1. Opret en MSSQL-database i webhotellets kontrolpanel. Notér server, databasenavn, brugernavn og kodeord.
2. Lav et script med alle tabellerne på din egen computer:

   ```powershell
   dotnet ef migrations script --idempotent --project ./LogBook.Core --startup-project ./LogBook.Client -o schema.sql
   ```

3. Forbind til databasen med SSMS (eller udbyderens værktøj), vælg den rigtige database, og kør `schema.sql`.
   *Idempotent* betyder, at scriptet springer over det, der allerede er udført.
4. Opret systemdestinationerne og dig selv som det første medlem. Ret nummer, navn og mail:

   ```sql
   SET IDENTITY_INSERT Destinations ON;
   INSERT INTO Destinations (DestinationId, Name, DistanceKm) VALUES (-1, N'Ukendt', 0), (-2, N'Anden destination', 0);
   SET IDENTITY_INSERT Destinations OFF;

   INSERT INTO Rowers (MemberNumber, FirstName, LastName, Email, CreatedAt, UpdatedAt)
   VALUES (1234, N'Fornavn', N'Efternavn', N'mail@example.dk', GETDATE(), GETDATE());
   ```

   Brug dit rigtige medlemsnummer fra klubbens medlemssystem, så en senere import genkender dig.

5. Opret grunddata, som ikke alle kan oprettes i administrationen. Alle både skal have en **sværhedsgrad**, og en
   sværhedsgrad hører til en bådtype:

   ```sql
   INSERT INTO BoatCategories (BoatCategoryId, Title) VALUES (1, N'Ikke angivet');
   INSERT INTO BoatTypes (BoatTypeId, Title, BoatCategoryId, SortOrder) VALUES (1, N'Ukendt', 1, 0);
   INSERT INTO BoatDifficulties (DifficultyId, Title, BoatTypeId) VALUES (0, N'Ukendt', 1);

   SET IDENTITY_INSERT PermissionTypes ON;
   INSERT INTO PermissionTypes (PermissionTypeId, Name) VALUES (1, N'Korttursstyrmand'), (2, N'Langtursstyrmand');
   SET IDENTITY_INSERT PermissionTypes OFF;
   ```

   Tilladelsestype `1` og `2` er dem, kiosken regner som styrmænd. Flere sværhedsgrader og tilladelser tilføjes
   på samme måde.

> Kør **ikke** `TestDatabaseData.sql` her. Den opretter opdigtede medlemmer med et kendt kodeord.

## 3. Publicer programmet

På din egen computer:

```powershell
npm run build:ts --prefix LogBook.Client
dotnet publish LogBook.Client -c Release -o C:\LogBookPublish
```

Har webhotellet ikke .NET 11, bruger du i stedet denne til sidste linje:

```powershell
dotnet publish LogBook.Client -c Release -r win-x64 --self-contained -o C:\LogBookPublish
```

> **Vigtigt:** Slet `appsettings.Development.json` fra `C:\LogBookPublish`, før du lægger noget op.
> `dotnet publish` tager filen med, og den kan indeholde dine lokale kodeord.

**Tjek:** Mappen indeholder `LogBook.Client.dll`, `web.config` og
`wwwroot\Frontend\Scripts\dk`. Mangler `dk`, er `build:ts` ikke kørt.

## 4. Lav konfigurationen til drift

Opret `appsettings.Production.json` i `C:\LogBookPublish`. Erstat domænet, databaseoplysningerne, medlemsnummeret
og klubnavnet:

```json
{
  "Database": { "Provider": "SqlServer" },
  "ConnectionStrings": {
    "LogBook": "Server=SERVER;Database=DATABASE;User ID=BRUGER;Password=KODEORD;Encrypt=True"
  },
  "AppSettings": {
    "ApiBaseUrl": "/api",
    "LogbogSocketUrl": "wss://logbog.ditdomæne.dk/ws/logbog"
  },
  "Auth": {
    "ClubName": "Klubbens navn",
    "SuperAdmins": [ 1234 ],
    "Local": { "BootstrapPassword": "ET-LANGT-MIDLERTIDIGT-KODEORD" }
  },
  "Import": {
    "Source": "None",
    "ProtectedMemberNumbers": [ 1234 ]
  }
}
```

- `Database:Provider` skal med, fordi `appsettings.json` ellers vælger MySQL.
- `ApiBaseUrl` og `LogbogSocketUrl` skal med, ellers kan kiosken ikke hente data. Adressen skal begynde med
  `wss://` (den krypterede udgave af `ws://`) og slutte på `/ws/logbog`.
- `BootstrapPassword` giver administratoren sit første kodeord, når LogBook starter. Du fjerner det igen i trin 6.
- Får du en certifikatfejl fra databasen, så spørg udbyderen om den rette connection string.
  `TrustServerCertificate=True` får fejlen væk, men så kontrolleres det ikke, at det er den rigtige server.

> Filen indeholder hemmeligheder. Læg den aldrig i Git, og send den ikke på mail. Gem kodeordene i klubbens
> password manager.

## 5. Læg filerne op

1. Slå HTTPS til for domænet i kontrolpanelet.
2. Vælg .NET Core / "No Managed Code" for webstedet, hvis kontrolpanelet spørger.
3. Kopiér **indholdet** af `C:\LogBookPublish` til webstedets rodmappe med FTPS eller Web Deploy. `web.config` skal
   ligge direkte i roden.
4. Genstart webstedet (*application pool*).

## 6. Første login

1. Åbn `https://logbog.ditdomæne.dk/Admin`, og log ind med dit medlemsnummer og det midlertidige kodeord.
2. Åbn dig selv under **Medlemmer**, og skift kodeordet.
3. Fjern `BootstrapPassword` fra `appsettings.Production.json` på webhotellet, og genstart webstedet.

LogBook kan endnu ikke sende mail, så der er ingen "glemt kodeord"-funktion. En administrator sætter et nyt
kodeord under **Medlemmer**. Kan ingen logge ind, og tillader databasen adgang udefra, kan du gøre det fra din egen
computer:

```powershell
$env:ConnectionStrings__LogBook = "<connection string til driftsdatabasen>"
dotnet run --no-build --project LogBook.Client -- --set-password 1234
Remove-Item Env:ConnectionStrings__LogBook
```

## 7. Fyld klubbens data i

Følg rækkefølgen, da de senere trin bruger de tidligere:

1. **Bådkategorier**, for eksempel kajak og inrigger.
2. **Bådtyper**, for eksempel havkajak. Hver type hører til en kategori.
3. **Destinationer** med afstand i km.
4. **Medlemmer**: opret dem i hånden, eller importér dem. Sæt `Import:Source` til `Conventus` (kræver
   foreningsnummer og API-nøgle) eller `Csv`. Se [Import_architecture.md](Concepts/Import_architecture.md).
5. **Bådliste**: klubbens både. Hver båd skal have en ejer, så opret et medlem med klubbens navn til klubbens
   egne både. Vælg sværhedsgraden *Ukendt*, hvis I ikke bruger sværhedsgrader.
6. **Administratorer**: giv de rette personer adgang.

Vil I bruge login med Microsoft 365 eller lignende, så se [Authorization.md](Concepts/Authorization.md).

## 8. Beskyt medlemmernes oplysninger

**Kiosken kræver ikke login.** Alle, der kan åbne adressen, kan se medlemmernes navne og oprette, afslutte og
slette ture. Det er bevidst, for det skal være let i bådehuset, men så bør siden ikke være åben for hele verden:

- Begræns adgangen til klubbens faste IP-adresse på webhotellet. Vil I bruge `/Admin` hjemmefra, skal de
  adresser også tillades. Et hemmeligt domænenavn er ikke beskyttelse.
- Medlemsdata er personoplysninger. Få en databehandleraftale med udbyderen, og afklar GDPR med bestyrelsen.

## 9. Sæt kiosken op

Brug en pc eller tablet i bådehuset med en opdateret browser. Med Edge på Windows kan du starte i fuld skærm:

```powershell
Start-Process msedge "--kiosk https://logbog.ditdomæne.dk --edge-kiosk-type=fullscreen"
```

Luk med `Alt+F4`. Giv kiosken sin egen Windows-bruger uden administratorrettigheder.

**Sluttest:** Opret en tur i kiosken, se at den står som igangværende også på en anden skærm, og afslut den igen.

---

# Drift

## Opdatér til en ny version

1. Tag backup af databasen.
2. Hent koden med `git pull`, og publicér som i [Del B, trin 3](#3-publicer-programmet). Husk at slette
   `appsettings.Development.json`.
3. Stop webstedet, da filerne ellers kan være låst.
4. Lav og kør `schema.sql` igen, som i [Del B, trin 2](#2-opret-databasen).
5. Kopiér filerne op, men **behold** `appsettings.Production.json` på webhotellet.
6. Start webstedet, og gentag sluttesten.

## Backup

Backup er først en backup, når I har prøvet at gendanne den. Gør det én gang, inden sæsonen starter. Gem også en
sikker kopi af `appsettings.Production.json`.

# Fejlfinding

| Symptom | Sandsynlig årsag |
|---|---|
| **HTTP 500.19** | ASP.NET Core-modulet mangler på webhotellet. Kontakt udbyderen. |
| **HTTP 500.30 / 500.31** | Programmet kan ikke starte, eller .NET 11 mangler. Se loggen (nedenfor). |
| **Filliste eller HTTP 403** | `web.config` ligger ikke i roden, eller webhotellet kører ikke ASP.NET Core. |
| **Kiosken vises, men reagerer ikke** | `build:ts` blev ikke kørt før publicering. |
| **Kiosken har ingen både eller medlemmer** | `ApiBaseUrl` mangler, eller databasen kan ikke nås. |
| **Ture gemmes ikke** | WebSocket er slået fra, eller `LogbogSocketUrl` er forkert. Tryk F12, og se efter fejl under *Console*. |
| **Kun ture med fritskrevet destination fejler** | Destination `-2` mangler i databasen. |
| **Login virker ikke, uden at der står hvorfor** | Er medlemsnummeret i `SuperAdmins`, og findes medlemmet? Bruger du HTTPS? Efter 5 forkerte forsøg er kontoen låst i 15 minutter. |
| **`Unsupported database provider`** | `Database:Provider` skal være `SqlServer`. |
| **`Member ... does not exist`** | Medlemmet er ikke oprettet, eller du er forbundet til en forkert database. |
| **Bygningen fejler, fordi en fil er i brug** | LogBook kører stadig. Stop den med `Ctrl+C`. |

**Log ved opstartsfejl:** Opret en mappe `logs` ved siden af `web.config`, ret `stdoutLogEnabled` til `"true"` i
`web.config`, og genstart. Fejlen står nu i en fil i `logs`. Slå det fra igen bagefter, for filen bliver ved med at
vokse.

**Når LogBook kører**, kan en SuperAdmin se hændelser under **Systemlog** i administrationen.

# Læs videre

- [DB.md](DB.md): databasen og migrationer
- [Authorization.md](Concepts/Authorization.md): login, roller og single sign-on
- [Import_architecture.md](Concepts/Import_architecture.md): import af medlemmer
- [Logging.md](Concepts/Logging.md): hvad der logges
- [StatisticsApi.md](StatisticsApi.md): vis klubbens statistik på hjemmesiden
