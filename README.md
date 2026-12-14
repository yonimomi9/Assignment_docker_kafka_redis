# DASHOP - Docker, Kafka & Redis version

A fullstack course project: an admin dashboard in the style of a network access control system (ASP.NET Core 10 API + Angular 22), with a system notifications screen for Admins.
Users, stations and board messages are stored in MySQL. A notification goes Angular → API → Kafka → a consumer inside the API → Redis → back to the screen. Everything runs in Docker.

## Run it

**Prerequisites:** Docker Desktop (running) and Git. Nothing else: no .NET, no Node.

```
git clone https://github.com/yonimomi9/Assignment_docker_kafka_redis.git
cd Assignment_docker_kafka_redis
docker compose up --build
```

That one command builds and starts all six services (kafka, kafka-ui, redis, mysql, api, web). It takes about a minute, and a few minutes the first time (it downloads the images). The ports are bound to `127.0.0.1`, so they are open to this computer only.

| What | Address |
|---|---|
| The app | http://localhost:4200 |
| Kafka UI (topics, messages, consumer group) | http://localhost:8080 |
| MySQL (for tools on this computer; containers use `mysql:3306`) | `127.0.0.1:3306` |
| The API (for curl; no Swagger, it runs as Production). It has no port of its own: it is reached through the app | http://localhost:4200/api/... |

**Logins:**

| Role | Email | Password |
|---|---|---|
| Admin | `israelisrael@gmail.com` | `Dashop123!` |
| Operator (no Admin settings) | `operator@dashop.local` | `Dashop123!` |

**MySQL client** (inside the container; the password is `MYSQL_PASSWORD` in `.env`):

```
docker compose exec mysql mysql -u dashop -p --default-character-set=utf8mb4 dashop
```

Then, for example, `SHOW TABLES;` or `SELECT * FROM stations;`. Times are stored in UTC.

The API creates and updates the tables when it starts (EF Core migrations) and fills each empty table with sample data. The `MYSQL_*` values in `.env` are used only on the first start, while the volume is still empty.

**Try it:** log in as Admin, open Admin settings → Notifications, send a message, press "Show messages". It appears in the table (press again after a second if it is missing: the consumer saves it a moment after the send) and in Kafka UI under Topics → `admin-notifications`.

**Stop:** press Ctrl+C in the window that runs `docker compose up`, or run `docker compose stop` in another one.

**`down` and `down -v`:**

```
docker compose down       # removes the containers and the network
docker compose down -v    # also deletes the mysql-data volume (the whole database)
```

- After `down` the users, stations and messages are still there (they live in the `mysql-data` volume). Kafka's topic and the notification list in Redis are gone (they have no volume); the topic is created again by the next send.
- After `down -v` everything starts from the sample data again.

If something fails, read the logs first: `docker compose ps -a`, then `docker compose logs api` (or `web`, `kafka`, `redis`).

## CRUD endpoints

All of them need a token (`Authorization: Bearer ...`) from `POST /api/auth/login`. Errors come back as ProblemDetails.

| Method | Route | Who | Success | Errors (besides 401) |
|---|---|---|---|---|
| GET | /api/users | Admin | 200 | 400, 403 |
| GET | /api/users/{id} | Admin | 200 | 403, 404 |
| POST | /api/users | Admin | 201 | 400, 403, 409 |
| PUT | /api/users/{id} | Admin | 200 | 400, 403, 404, 409 |
| DELETE | /api/users/{id} | Admin | 204 | 403, 404, 409 |
| GET | /api/stations | logged in | 200 | 400 |
| GET | /api/stations/{id} | logged in | 200 | 404 |
| POST | /api/stations | Admin | 201 | 400, 403, 409 |
| PUT | /api/stations/{id} | Admin | 200 | 400, 403, 404, 409 |
| DELETE | /api/stations/{id} | Admin | 204 | 403, 404 |
| GET | /api/messages | logged in | 200 | 400 |
| GET | /api/messages/{id} | logged in | 200 | 404 |
| POST | /api/messages | Admin | 201 | 400, 403 |
| PUT | /api/messages/{id} | Admin | 200 | 400, 403, 404 |
| DELETE | /api/messages/{id} | Admin | 204 | 403, 404 |

- **Stations:** `mac` (12 hex digits, unique), `ip`, `switchDetails`, `operatingSystem`, `faculty`, `blockType`. A new station is Blocked. `status` and `releasedUntil` change only through `POST /api/stations/release` and expiry.
- **Messages:** `type` (`StationReleased`, `StationsBlocked`, `User`, `Segment`, `Error`, `Success`) and `text` (up to 500 characters). The server sets the id and time, and only the newest 200 are kept.

Ready-made requests are in `backend/Dashop.Api/Dashop.Api.http`.

## How a message travels

When an admin presses Send, the browser sends a POST to /api/notifications. nginx (the web container) passes it to the api, which checks the token and the fields, adds the id, the time and the sender, and gives the message to Kafka (topic admin-notifications). The api answers 202 right away. That means "received", because at that moment the message is only in Kafka.

A consumer inside the api reads the topic, saves the message in a Redis list (the newest 20), pushes it to the open browsers through a WebSocket (SignalR) for the toast, and then commits. When I press "Show messages", the api reads the list from Redis and never asks Kafka. So Kafka carries and remembers the messages, and Redis is the quick shelf the screen reads.

## Stage 6: what happened to the messages and why

I stopped the api and sent 3 messages into Kafka with the console producer. They waited in the kafka container, in the topic admin-notifications, partition 0, at offsets 1 to 3 (offset 0 was an earlier message). They were not lost because Kafka keeps every message in its log and reading does not delete it, and only the api was stopped, not Kafka.

For each consumer group Kafka remembers the offset of the next message to read. Our group was at 1 and the log ended at 4, so the lag was 3 while the api was off (0 before). When the api started, the consumer read offsets 1 to 3, saved them to Redis and committed, so the lag went back to 0 and the messages showed up in the table. The consumer saves first and commits second, so a crash in between gives a duplicate, not a lost message.

## Extra challenge: two api replicas (docker compose up -d --scale api=2)

I removed the fixed port 5000 from the api, because two replicas cannot share it (the browser goes through nginx anyway). The messages were fine: only one replica owns the single partition, the other waits, and every message was saved once. The toast broke, because only the owner pushes and each replica only knows its own browsers, so only some browsers got it. Also, the negotiate request and the WebSocket could land on different replicas, and then the connection failed with a 404 (8 of 20 in my test).

I fixed the toast with a Redis backplane, so a push reaches the browsers of both replicas. I fixed the connection by skipping negotiate and using only WebSocket. The backplane alone would not fix the 404, and skipping negotiate means there is no fallback transport. If Redis is down there is no toast. At first the data was in JSON files on a shared volume, which were not safe for two writers. It is now in MySQL. When the replicas start together, a MySQL named lock lets only one of them create and fill the tables.
