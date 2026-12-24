# Getting started

```bash
dotnet build Logbogen.slnx
dotnet test Logbogen.Tests
npm run build:ts --prefix Logbogen
dotnet ef database update --project ./Logbogen.Core --startup-project ./Logbogen
```

The development server runs on http://localhost:60441. To set or reset the password of a local admin user (the member number is the login name), stop the server and run from `Logbogen/`:

```bash
dotnet bin/net11.0/Logbogen.Client.dll --set-password <member number>
```
