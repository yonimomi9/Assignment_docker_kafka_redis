# DASHOP

A fullstack course project: an admin dashboard in the style of a network access control system (ASP.NET Core 10 API + Angular 22), with a system notifications screen for Admins.
A notification goes Angular → API → Kafka → a consumer inside the API → Redis → back to the screen. Everything runs in Docker.

## Run it

**Prerequisites:** Docker Desktop (running) and Git. Nothing else: no .NET, no Node.

```
# The work is on this branch (main only has the old Dashop). Drop --branch once it is merged into main.
git clone --branch DockerKafkaRedis_Project https://github.com/yonimomi9/Assignment_docker_kafka_redis.git
cd Assignment_docker_kafka_redis
docker compose up --build
```

That one command builds and starts all five services (kafka, kafka-ui, redis, api, web). It takes about a minute, and a few minutes the first time (it downloads the images). The ports are bound to `127.0.0.1`, so they are open to this computer only.

| What | Address |
|---|---|
| The app | http://localhost:4200 |
| Kafka UI (topics, messages, consumer group) | http://localhost:8080 |
| The API directly (for curl; no Swagger, it runs as Production) | http://localhost:5000 |

**Logins:**

| Role | Email | Password |
|---|---|---|
| Admin | `israelisrael@gmail.com` | `Dashop123!` |
| Operator (no Admin settings) | `operator@dashop.local` | `Dashop123!` |

**Try it:** log in as Admin, open Admin settings → Notifications, send a message, press "Show messages". It appears in the table (press again after a second if it is missing: the consumer saves it a moment after the send) and in Kafka UI under Topics → `admin-notifications`.

**Stop:** press Ctrl+C in the window that runs `docker compose up`, or run `docker compose stop` in another one.

**`down` and `down -v`:**

```
docker compose down       # removes the containers and the network
docker compose down -v    # also deletes the api-data volume
```

- After `down` the users, stations and messages are still there (they live in the `api-data` volume). Kafka's topic and the notification list in Redis are gone (they have no volume); the topic is created again by the next send.
- After `down -v` everything starts from the sample data again.

If something fails, read the logs first: `docker compose ps -a`, then `docker compose logs api` (or `web`, `kafka`, `redis`).

## Kafka from the command line

Run these in PowerShell from the repository root, while the stack is running.

```
# create the topic (optional: the first send from the app creates it; this one can be repeated safely)
docker compose exec kafka /opt/kafka/bin/kafka-topics.sh --bootstrap-server kafka:29092 --create --if-not-exists --topic admin-notifications --partitions 1 --replication-factor 1

# send: type one message per line at the ">" prompt, then press Ctrl+C (typing "exit" would send the word as a message)
docker compose exec kafka /opt/kafka/bin/kafka-console-producer.sh --bootstrap-server kafka:29092 --topic admin-notifications

# read everything from the beginning; press Ctrl+C to stop
docker compose exec kafka /opt/kafka/bin/kafka-console-consumer.sh --bootstrap-server kafka:29092 --topic admin-notifications --from-beginning
```

A message the app should show must be this JSON (one line, a new `id` each time). Anything else is skipped with a warning in `docker compose logs api`.

```
{"id":"11111111-1111-1111-1111-111111111111","title":"from the console","body":"typed in the terminal","severity":"Info","createdAt":"2026-12-10T12:00:00+00:00","sentBy":"console"}
```

`severity` is exactly `Info`, `Warning` or `Critical`.

## The `.env` file

`.env` is committed on purpose and holds **development-only** sample values (the JWT key and the password given to the seeded users). `docker compose` reads it by itself. Never use these values in a real deployment: put real secrets in the server's environment instead. Addresses (Kafka, Redis, the API behind nginx) are not in code: they come from environment variables in `docker-compose.yml`.

## Without Docker (development)

Needs the .NET 10 SDK and Node.js 26. Stop the `api` container first: two APIs would be two consumers in the same Kafka group. Kafka and Redis still run in Docker (`docker compose up -d kafka redis`).

```
cd backend/Dashop.Api && dotnet run          # API on http://localhost:5080 (Swagger at /swagger)
cd frontend && npm install && npm start      # app on http://localhost:4200, proxies /api to :5080
```

Image versions are pinned. Redis is `redis:7.4-alpine`, not the task's `redis:7-alpine`: the `7-alpine` tag moves to every new 7.x release, while `7.4-alpine` stays on 7.4, so a later clone gets the same Redis version line.

Architecture: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## The flow, in my words

> *To write yourself: a drawing of the flow from the browser to Kafka and Redis and back, explained in your own words.*

## Stage 6: what happened to the messages and why

> *To write yourself: what happened to the 3 messages sent while the API container was stopped, and why (hint: offsets and the consumer group).*
