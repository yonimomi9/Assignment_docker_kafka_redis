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

The JWT key and the seed password are for development only. On your computer they are in `appsettings.Development.json`; in Docker they come from the committed `.env` file (override with `Jwt__Key`, `Seed__InitialPassword`).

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

**The API in Docker** (part 5a; the web container comes in 5b):

```
docker compose up -d --build                 # kafka, kafka-ui, redis, api; the API waits until Kafka and Redis are healthy
docker compose ps                            # kafka and redis should say (healthy)
docker compose logs api                      # first place to look when something fails
# the API: http://localhost:5000 (login, POST and GET /api/notifications); /swagger is off (Production)
docker compose down                          # removes the containers; the users stay (volume api-data), Kafka and Redis data go
docker compose down -v                       # also deletes the api-data volume (users, stations and messages start fresh)
```

Stop `dotnet run` first if it is running: it would be a second consumer in the same Kafka group. The topic is created by the first send (auto-create), so a clean clone needs no manual step.

**Image versions:** Redis is `redis:7.4-alpine`, not the task's `redis:7-alpine`. The `7-alpine` tag moves to every new 7.x release; `7.4-alpine` stays on 7.4 (patch updates only), so a later clone gets the same Redis version line.

Architecture: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
