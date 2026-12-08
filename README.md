# DASHOP

A fullstack course project: an admin dashboard in the style of a network access control system (ASP.NET Core 10 API + Angular 22).
All data is sample data in JSON files: there is no database and no real NAC logic ("Blocked" / "Released" is only a status field).

**Prerequisites:** .NET 10 SDK, Node.js 26 (npm 11).

**Run** (two terminals, from the repository root):

```
cd backend/Dashop.Api && dotnet run          # API on http://localhost:5080
cd frontend && npm install && npm start      # app on http://localhost:4200 (proxies /api to :5080)
```

**Logins:**

| Role | Email | Password |
|---|---|---|
| Admin | `israelisrael@gmail.com` | `Dashop123!` |
| Operator (no Admin settings) | `operator@dashop.local` | `Dashop123!` |

The JWT key and seed password in `appsettings.json` are for development only (override with `Jwt__Key`, `Seed__InitialPassword`).

**Reset the data:** stop the API, delete `backend/Dashop.Api/Data/*.json` and start it again; the seeders recreate the sample files.

**Not built on purpose:** the language button, the row chevron and "..." menu, the View buttons, the stub pages; the message board shows sample data.

**Kafka, Kafka UI and Redis** (needs Docker Desktop; run in PowerShell from the repository root):

```
docker compose up -d                         # Kafka UI on http://localhost:8080

# create the topic (once; again after `docker compose down`, which deletes Kafka's data)
docker compose exec kafka /opt/kafka/bin/kafka-topics.sh --bootstrap-server kafka:29092 --create --topic admin-notifications --partitions 1 --replication-factor 1

# send: type one message per line at the ">" prompt, then press Ctrl+C
docker compose exec kafka /opt/kafka/bin/kafka-console-producer.sh --bootstrap-server kafka:29092 --topic admin-notifications

# read from the beginning; press Ctrl+C to stop
docker compose exec kafka /opt/kafka/bin/kafka-console-consumer.sh --bootstrap-server kafka:29092 --topic admin-notifications --from-beginning
```

The ports are bound to `127.0.0.1`, so they are open to this computer only.

**Image versions:** Redis is `redis:7.4-alpine`, not the task's `redis:7-alpine`. The `7-alpine` tag moves to every new 7.x release; `7.4-alpine` stays on 7.4 (patch updates only), so a later clone gets the same Redis version line.

Architecture: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
