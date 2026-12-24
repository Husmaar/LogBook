# Statistics API

A read-only API that lets the club's own website show the members what has been rowed: who rowed the
most, where, the latest trips, who improved, and the club's kilometres over the years. It is a
different API from the one the log book kiosk uses:

| | Kiosk client API | Statistics API |
|---|---|---|
| URLs | `/api/baade`, `/api/baadtyper`, `/api/destinationer`, `/api/medlemmer` | `/api/statistics/...` |
| Code | `Logbogen.API/Controllers/Client` | `Logbogen.API/Controllers/Statistics`, queries in `Logbogen.Core/Statistics` |
| Login | None (the boathouse kiosk is anonymous) | `X-Api-Key` header |
| Answers | The `JSONSvar` envelope, PascalCase | Plain camelCase JSON, `application/problem+json` on errors |
| Writes | A few kiosk writes | None |

The data is not secret, but it is not public either: a key is required, and keys are handed out to
the club's website only. `Logbogen.API/StatisticsApi.http` has a ready-made call for every endpoint
below; open it in Visual Studio or VS Code (REST Client) against the development server.

## Authentication

Every request carries the key in a header:

```
GET /api/statistics/km-by-member?year=2026
X-Api-Key: <key>
```

- The key is never read from the query string, so it does not end up in access logs or browser history.
  Call the API from the website's server side, not from the visitor's browser.
- A missing, empty or wrong key is answered with `401`, a `WWW-Authenticate: ApiKey` header and a small
  problem body. Rejected keys are logged with the caller's address.
- The keys live in the `StatisticsApi:ApiKeys` list (section "Configuration"). An admin cookie does not
  open the statistics API and a key does not open the admin area (`Docs/Concepts/Authorization.md`,
  section 5.3).

## Configuration

`Logbogen/appsettings.json`:

```json
"StatisticsApi": {
  "ApiKeys": [],
  "CacheSeconds": 300
}
```

| Setting | Meaning |
|---|---|
| `ApiKeys` | The accepted keys. Several keys let one consumer rotate its key without breaking another. Empty: every request is rejected and a warning is logged at startup. |
| `CacheSeconds` | How long a computed answer is served from memory before the database is asked again. `0` disables caching. |

The keys are secrets: put them in `appsettings.Development.json` (git-ignored), environment variables
(`StatisticsApi__ApiKeys__0=...`) or the host's secret store, never in a committed file. Any long random
string works, for example `openssl rand -base64 32`. A key added to the reloadable settings file works
without a restart.

## Common rules

- Only **completed** trips count (`Trips.State = Afsluttet`). Trips in progress and deleted trips never
  appear. A trip belongs to the year its start time falls in.
- **`km`** is person-kilometres: every participant in a trip is credited with the trip's distance, as the
  kiosk does. A member's `km` in `km-by-member` therefore adds up to the year's `km` in `km-by-year`.
  **`boatKm`** is trip-kilometres: each trip counted once, whatever the crew size.
- **Rankings list members only.** The guest placeholders (member numbers 0 and below) never rank, but
  their kilometres do count in club totals (`km-by-destination`, `km-by-year`), and they are listed
  as participants in `trips`. All member statuses are included, so a member who has since resigned
  still appears in the year they rowed.
- **Ranks** are competition ranks: members with the same kilometres share a rank and the next rank is
  skipped (1, 2, 2, 4). Ties are listed by first name, last name, member number, so `top` cuts the
  same way every time.
- **Ages** are the age reached in the year (year minus birth year), as age classes in rowing are
  defined. Members without a birthday are left out when an age filter is set.
- `year` defaults to the current year and must be between 1900 and the current year.
- Times are the club's local time without a zone, `2026-05-01T10:00:00`. Dates are `2026-05-01`.
  Answers are UTF-8 and Danish letters are not escaped.
- Answers are cached for `CacheSeconds`; a trip ended just now shows up within that time.
- Member names are returned as `firstName` and `lastName`. The `PrivatNiveau` column on members is not
  consulted (the member import sets every member to `SkjulAlt`, so it carries no choice of the member's).

### Errors

| Status | When | Body |
|---|---|---|
| `400` | A parameter is missing, unparsable or refers to something that does not exist | `application/problem+json` with the parameter under `errors`, e.g. `{"errors":{"year":["year must be between 1900 and 2026."]}}` |
| `401` | No or wrong `X-Api-Key` | `application/problem+json` |
| `404` | Unknown URL | |

An unknown id (`boatTypeId=999`, `memberNumber=12345`) is a `400`, not an empty answer, so a wrong
id on the website is noticed.

## Endpoints

### `GET /api/statistics/boat-types`

The boat categories (`BaadKategorier`) with their boat types (`BaadTyper`), for building the filters of
`km-by-member`. Types without a category, if any, come last under `boatCategoryId: 0`.

```json
[
  { "boatCategoryId": 2, "name": "Kajak",
    "boatTypes": [ { "boatTypeId": 2, "name": "Turkajak", "boatCategoryId": 2 }, ... ] },
  { "boatCategoryId": 3, "name": "Inrigger", "boatTypes": [ ... ] }
]
```

### `GET /api/statistics/km-by-member`

Who rowed the most kilometres in a year.

| Parameter | | |
|---|---|---|
| `year` | optional | Default: the current year |
| `boatCategoryId` | optional | Only trips in boats of this category |
| `boatTypeId` | optional | Only trips in boats of this type. With `boatCategoryId` too, the type must belong to the category |
| `minAge`, `maxAge` | optional | Age span, both inclusive; either alone works (`minAge=60` = 60 and above) |
| `top` | optional | At most this many members (1–1000); default: everyone who rowed |

```
GET /api/statistics/km-by-member?year=2026&boatCategoryId=2&top=10
```

```json
{
  "year": 2026,
  "filter": {
    "boatCategory": { "boatCategoryId": 2, "name": "Kajak", "boatTypes": [] },
    "boatType": null,
    "minAge": null,
    "maxAge": null
  },
  "members": [
    { "rank": 1, "memberNumber": 1002, "firstName": "Birgitte", "lastName": "Hansen", "km": 25, "trips": 1 },
    { "rank": 2, "memberNumber": 1001, "firstName": "Anders", "lastName": "Nielsen", "km": 15, "trips": 2 }
  ]
}
```

`filter` echoes what was applied, with the names, so the website can print a heading without a second
call.

### `GET /api/statistics/km-by-destination`

Kilometres per destination in a year, most first.

| Parameter | | |
|---|---|---|
| `year` | optional | Default: the current year |

```json
{
  "year": 2026,
  "destinations": [
    { "destinationId": 2, "name": "Syd på", "distanceKm": 25, "trips": 2, "boatKm": 50, "km": 100 },
    { "destinationId": -1, "name": "Ingen", "distanceKm": 0, "trips": 1, "boatKm": 5, "km": 5 }
  ]
}
```

`distanceKm` is the destination's registered distance, the one the kiosk suggests; `boatKm` and `km`
are what was actually logged. Trips logged without a destination point at the placeholder row the
log book uses for that (`destinationId` -1 or 0 depending on the database); `destinationId` is `null`
only for trips with no destination row at all.

### `GET /api/statistics/trips`

The latest completed trips, newest first, with paging.

| Parameter | | |
|---|---|---|
| `page` | optional | 1-based, default 1 |
| `pageSize` | optional | 1–200, default 50 |
| `memberNumber` | optional | Only trips this member took part in |

```
GET /api/statistics/trips?page=1&pageSize=20&memberNumber=1001
```

```json
{
  "page": 1, "pageSize": 20, "totalCount": 3, "totalPages": 1,
  "trips": [
    {
      "tripId": 3,
      "start": "2026-05-01T10:00:00",
      "end": "2026-05-01T12:00:00",
      "km": 25,
      "boat": { "boatId": 20, "name": "Inrigger B", "boatTypeId": 5, "boatType": "Inrigger", "boatCategoryId": 3, "boatCategory": "Inrigger" },
      "destination": { "destinationId": 2, "name": "Syd på" },
      "participants": [
        { "memberNumber": 1001, "firstName": "Anders", "lastName": "Nielsen" },
        { "memberNumber": 1003, "firstName": "Carsten", "lastName": "Pedersen" },
        { "memberNumber": -1, "firstName": "Gæst", "lastName": "" }
      ]
    }
  ]
}
```

A page beyond the last one has an empty `trips` list. `end` is `null` when the kiosk did not record an
end time. Trips in progress are not shown; the website should not tell who is on the water right now.

### `GET /api/statistics/improvement`

Who improved the most compared with the year before.

| Parameter | | |
|---|---|---|
| `year` | optional | Default: the current year |
| `top` | optional | At most this many members (1–1000) |

For a past year, whole years are compared. For the **running year**, the comparison is like for like:
1 January up to today against the same days of last year, so a list fetched in June does not compare
half a season with a whole one. `period` and `previousPeriod` say exactly which days were counted.

```json
{
  "year": 2026, "previousYear": 2025,
  "period": { "from": "2026-01-01", "to": "2026-06-15" },
  "previousPeriod": { "from": "2025-01-01", "to": "2025-06-15" },
  "members": [
    { "rank": 1, "memberNumber": 1001, "firstName": "Anders", "lastName": "Nielsen",
      "km": 40, "previousKm": 10, "improvementKm": 30, "improvementPercent": 300.0 },
    { "rank": 2, "memberNumber": 1002, "firstName": "Birgitte", "lastName": "Hansen",
      "km": 25, "previousKm": 0, "improvementKm": 25, "improvementPercent": null },
    { "rank": 4, "memberNumber": 1004, "firstName": "Dorte", "lastName": "Larsen",
      "km": 0, "previousKm": 25, "improvementKm": -25, "improvementPercent": -100.0 }
  ]
}
```

Everyone who rowed in either period is listed, ordered by `improvementKm`, so the bottom of the list
is who rowed less than last year. `improvementPercent` is `null` when there was nothing to improve on
(0 km last year), rounded to one decimal otherwise.

### `GET /api/statistics/km-by-year`

The club's kilometres per year, each year with a breakdown by boat category and a total.

| Parameter | | |
|---|---|---|
| `from`, `to` | optional | Inclusive span of years, at most 50. Default: the last five years ending with the current year |

```
GET /api/statistics/km-by-year?from=2024&to=2026
```

```json
{
  "from": 2024, "to": 2026,
  "years": [
    { "year": 2024, "trips": 0, "boatKm": 0, "km": 0, "boatCategories": [] },
    { "year": 2025, "trips": 3, "boatKm": 60, "km": 85,
      "boatCategories": [
        { "boatCategoryId": 2, "name": "Kajak", "trips": 2, "boatKm": 35, "km": 35 },
        { "boatCategoryId": 3, "name": "Inrigger", "trips": 1, "boatKm": 25, "km": 50 }
      ] },
    { "year": 2026, "trips": 5, "boatKm": 75, "km": 125, "boatCategories": [ ... ] }
  ]
}
```

Every year in the span is present, empty years included, so a chart has a value for each year. The
year's `trips`, `boatKm` and `km` are the sums of its categories. Boats whose type has no category are
grouped under `boatCategoryId: null`.

## Adding an endpoint

1. Add the query to `IStatisticsService` / `StatisticsService` in `Logbogen.Core/Statistics`, with a
   result record in `StatisticsModels.cs`. Keep the LINQ to what SQL Server, MySQL and SQLite all
   translate; the tests run on SQLite.
2. Add the action to `StatisticsController`. The controller class carries the `StatisticsApi` policy, and
   `ApiAuthorizationConventionTests` checks that every controller in `Controllers/Statistics` does.
3. Add tests in `Logbogen.Tests/Statistics`, a call in `StatisticsApi.http` and a section here.
