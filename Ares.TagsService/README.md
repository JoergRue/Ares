# Ares tags service

The tags service hosts the **global tags database**. With it, Editor users share the tags of their music files: "Upload tags" and "Download tags" in the Editor's tags editor. It replaces rpgmusictags.org.

- **Program:** an ASP.NET Core minimal API (.NET 10), `Program.cs`.
- **Logic:** the merge logic of `Ares.Tags` (`IGlobalTagsDB`): who tagged what, votes, removed tags.
- **Database:** Azure SQL in production and test, a SQLite file locally.

The Editor's client is `Ares.TagsImport/GlobalDB.cs`. The request and response types are in `Ares.Tags/TagsServiceContracts.cs`.

## API

All messages are JSON (camelCase).

| Request | Purpose |
|---|---|
| `POST /api/v1/upload` | `{ user, tagsData, includeLog }` → `{ log, newFiles, newTags }`. `user` is a hash of the user id from the Editor's settings. |
| `POST /api/v1/download` | `{ files: [ { id, artist, album, title, acoustId } ] }` → `{ tagsData, foundFiles }` |
| `GET /api/v1/statistics` | numbers of files, tags, users …, cached for 10 minutes |
| `GET /health` | `OK`, without touching the database |
| `GET /health/db` | `OK` if the database answers |

- **Limits:** a request carries at most 100 files; the Editor sends 50 at a time.
- **Errors:** they come as `{ error }` with status 4xx/5xx.
- **No accounts:** as before. A rate limit per client address (60 requests a minute) and a size limit (4 MB) keep abuse in check.
- **One request at a time:** requests are served one after another.

## Running it locally

Without a connection string, the service uses the SQLite file `App_Data/GlobalTagsDB.sqlite` next to the program, or `TagsDb__SqliteFile`.

```
dotnet run --project Ares.TagsService --urls http://localhost:5000
```

In the Editor, choose Settings → Online Tags DB → Server → "Other address" and enter `http://localhost:5000/`.

## Configuration

| Setting (environment variable) | Meaning |
|---|---|
| `ConnectionStrings__TagsDb` | SQL Server connection string. Empty: SQLite. |
| `TagsDb__SqliteFile` | SQLite file (default `App_Data/GlobalTagsDB.sqlite`) |
| `TagsService__RequestsPerMinute` | rate limit per client address (60) |
| `TagsService__MaxRequestBytes` | request size limit (4194304) |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` behind App Service, so that the rate limit sees the client's address instead of App Service's front end |

The service creates its tables on first start, together with the default languages, categories and tags.

## Azure setup

Two targets: test and production. Each has its own database and its own App Service app. The Editor knows both addresses (`GlobalDb.ProductionUrl` and `GlobalDb.TestUrl` in `Ares.TagsImport/GlobalDB.cs`). Its settings choose between them, or another address.

The current setup:

| | Production | Test |
|---|---|---|
| App Service app | `ares-tags` | `ares-tags-test` |
| Address | `https://ares-tags-gudrbca2adhudehm.swedencentral-01.azurewebsites.net/` | `https://ares-tags-test-fechardthugva2fk.swedencentral-01.azurewebsites.net/` |
| Database (server `rpgmusictags.database.windows.net`, Sweden Central) | `rpgmusictags` | `rpgmusictags-test` |

The addresses are the apps' default domains, which App Service makes unique with a random part. They stay as long as an app exists: **don't delete and recreate the apps**, or installed Editors lose the server. A custom domain needs at least the Basic plan.

### 1. Databases

You have the SQL server and the production database. In the portal:

1. **Microsoft Entra admin.** Open the SQL server → Settings → Microsoft Entra ID. Set yourself as admin. Leave "Support only Microsoft Entra authentication" on: then there are no SQL passwords at all.
2. **Test database.** On the SQL server, choose "+ Create database". If the portal wrongly claims that the free databases are used up, the Azure CLI works:
   `az sql db create --resource-group <group> --server <server> --name <name> --edition GeneralPurpose --family Gen5 --capacity 2 --compute-model Serverless --use-free-limit --free-limit-exhaustion-behavior AutoPause`.
   - If the production database uses Azure's free offer, apply it to this one too: the offer covers several free serverless databases per subscription.
   - Choose "Auto-pause the database until next month" for when the free amount is used up. That way it never costs anything.
3. **Access from App Service.** Open the SQL server → Security → Networking and allow "Azure services and resources to access this server". App Service has no fixed outgoing addresses.

### 2. App Service apps

Create two web apps: "Create a resource" → Web App.

- **Name:** `ares-tags` and `ares-tags-test`. Put the default domains of new apps into `GlobalDb.ProductionUrl`/`TestUrl`.
- **Publish:** Code. **Runtime stack:** .NET 10 (LTS). **Operating system:** Linux.
- **Region:** the same as the SQL server.
- **Pricing plan:** Free F1 is enough to start. Both apps can share one plan. F1 has no "Always on": the app sleeps when idle and needs a few seconds for the first request after that.

Then, in each app:

1. **Identity.** Settings → Identity → System assigned → On.
2. **Environment variables.**
   - `ConnectionStrings__TagsDb` = `Server=tcp:<server>.database.windows.net,1433;Database=<database>;Authentication=Active Directory Managed Identity;Encrypt=True;Connect Timeout=60` (the test database for `ares-tags-test`).
   - `ASPNETCORE_FORWARDEDHEADERS_ENABLED` = `true`.
3. **Health check.** Leave it off, or point it at `/health`, never at `/health/db`: pinging the database keeps a serverless database from pausing.

### 3. Database access for the apps

Open each database's "Query editor", sign in as the Entra admin, and give the app's identity access. The user name is the app's name.

```sql
CREATE USER [ares-tags] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [ares-tags];
ALTER ROLE db_datawriter ADD MEMBER [ares-tags];
ALTER ROLE db_ddladmin ADD MEMBER [ares-tags];   -- creates the tables on first start
```

In the test database the user is `[ares-tags-test]` instead. Without a working query editor, any SQL tool with Entra sign-in works, e.g. a program with Microsoft.Data.SqlClient and `Authentication=Active Directory Default` after `az login`.

### 4. Deployment from GitHub

The workflow `.github/workflows/tags-service.yml` deploys:
- a push to `AresNext` that changes the service goes to test;
- a tag `tags-service-v<anything>` (e.g. `git tag tags-service-v1 && git push origin tags-service-v1`) goes to production;
- "Run workflow" goes to test or production. GitHub only offers it while the workflow is on the repository's default branch.

It logs in to Azure through OpenID Connect, so no password is stored in GitHub.

1. **App registration.** Microsoft Entra ID → App registrations → New registration, e.g. "Ares GitHub deployment". Note its client id and the tenant id.
2. **Federated credentials.** In the registration: Certificates & secrets → Federated credentials → Add. Scenario "GitHub Actions deploying Azure resources", organization `JoergRue`, repository `Ares`, entity type "Environment", environment `tags-test`. Add a second credential for `tags-production`.
   The portal may create subjects in GitHub's immutable form (`repo:JoergRue@3596019/Ares@48449410:environment:tags-test`, with the owner and repository ids). GitHub only sends that form after you opt in for the repository (Settings → Actions → OIDC, "immutable subject claims"); repositories created before July 2026 otherwise send `repo:JoergRue/Ares:environment:tags-test`. The subject in Azure and the token must match exactly, or the login fails with `AADSTS700213`.
3. **Role.** In each web app: Access control (IAM) → Add role assignment → "Website Contributor" for the app registration. Or with the Azure CLI:
   `az role assignment create --assignee <client id> --role "Website Contributor" --scope $(az webapp show -g <group> -n <app> --query id -o tsv)`.
4. **GitHub environments.** In the GitHub repository: Settings → Environments → create `tags-test` and `tags-production`. Each gets the variables (not secrets) `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` and `AZURE_WEBAPP_NAME`. Required reviewers on `tags-production` make every production deployment wait for your approval.

After the first deployment, `https://<name>.azurewebsites.net/` answers with the version, and `/health/db` checks the database.

## Copying an existing global database

To bring a global database in SQLite format into an **empty** SQL Server database, run the service once with `--import-sqlite`. This copies everything, with the same ids, then exits. Rows that refer to missing rows (SQLite didn't enforce foreign keys when older files were written) are left out and reported. An example is the old rpgmusictags.org database (`GlobalTagsDB.sqlite`).

You need two things for it:
- the SQL server's firewall must allow your address: Networking → "Add your client IPv4 address";
- you must be signed in, e.g. through the Azure CLI (`az login`).
- public network access must be on (server → Networking → "Selected networks"); "Allow Azure services and resources to access this server" is needed for the apps anyway.

```
ConnectionStrings__TagsDb="Server=tcp:<server>.database.windows.net;Database=<database>;Authentication=Active Directory Default" \
  dotnet run --project Ares.TagsService -- --import-sqlite GlobalTagsDB.sqlite
```

Without the Azure CLI, `Authentication=Active Directory Device Code Flow` works too: it prints a code to enter at microsoft.com/devicelogin.

## Tests

The harnesses `Ares.GlobalDbUploadTest` and `Ares.GlobalDbImportTest` test the merge logic in `Ares.Tags` with SQLite.

If the environment variable `ARES_TEST_SQLSERVER` holds a connection string, they run the global side on SQL Server instead:
- each test case's global database is copied there first;
- the results must be the same as with SQLite.

**Warning:** the harnesses delete all tables of that database, so its name must contain "test". Use a database of its own, not the test service's database.
