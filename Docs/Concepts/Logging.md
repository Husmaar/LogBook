# Logging

All logging goes through the standard `ILogger<T>`. Besides the default providers (console, debug), the `SystemLog`
provider in `LogBook.Core/Logging` writes the entries to the `SystemLog` table. A SuperAdmin reads them at
`/Admin/Site/Log`.

## How it works

`SystemLogLoggerProvider` puts each entry on an in-memory queue, and `SystemLogWriter` (a hosted service) saves them in
batches on its own `LogBookContext`. A request never waits for the log. The queue is emptied at a normal shutdown; a
crash loses what was still queued. When the database refuses a batch, that is reported to the other providers and the
batch is given up.

| Column | Content |
|---|---|
| `SystemLogId` | Identity |
| `CreatedAt` | Local time |
| `Level` | `Information`, `Warning`, `Error`, ... |
| `Category` | The class that logged |
| `EventId`, `EventName` | `LogStatusKoder` number and name for LogBook's own events. Filter on the name: framework events reuse the low numbers |
| `MemberNumber` | The `{MemberNumber}` value of the message template |
| `Message` | At most 2000 characters |
| `Exception` | Exception types and stack traces, no exception messages |

## Levels

`Logging:SystemLog:LogLevel` in `appsettings.json`: LogBook's own classes from `Information`, everything else from
`Warning`. Do not lower it for the framework: ASP.NET Core's `Information` entries contain full URLs, and a password reset
link carries its token in the query string.

## Writing a log entry

```csharp
_logger.LogInformation(LogStatusKoder.Logout.ToEventId(), "Logout {MemberNumber}", memberNumber);
_logger.LogError(ex, "Building the boat list failed");
```

- **Never log** names, e-mail addresses, IP addresses, birthdays, passwords, tokens, API keys, external login ids, or what
  somebody typed in the login form. Identify a member by member number only.
- Use `{MemberNumber}` for the member the entry concerns and `{ActingMemberNumber}` for the administrator who did it.
- Pass the exception as the `exception` argument, never `ex.Message` in the text. Database errors quote the values they
  failed on, so the provider stores the type (with the SQL error number) and the stack trace only. The console still shows
  the whole exception.
- Log an event after `SaveChanges`, so the log does not claim something that was not saved.

## The old SiteLog table

`SiteLog` and `ILogService` were used before. Migration `DropSiteLog` (since squashed into `InitialCreate`) dropped the table and its history: it held names, IP
addresses and a legacy password column. Back it up before updating a database whose history should be kept.
