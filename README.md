# DASHOP

A fullstack course project: an admin dashboard in the style of a network access control system (ASP.NET Core 10 API + Angular 22), with a system notifications screen for Admins.
A notification goes Angular → API → Kafka → a consumer inside the API → Redis → back to the screen. Everything runs in Docker.

## Run it

**Prerequisites:** Docker Desktop (running) and Git. Nothing else: no .NET, no Node.

```
git clone https://github.com/yonimomi9/Assignment_docker_kafka_redis.git
cd Assignment_docker_kafka_redis
docker compose up --build
```

That one command builds and starts all five services (kafka, kafka-ui, redis, api, web). It takes about a minute, and a few minutes the first time (it downloads the images). The ports are bound to `127.0.0.1`, so they are open to this computer only.

| What | Address |
|---|---|
| The app | http://localhost:4200 |
| Kafka UI (topics, messages, consumer group) | http://localhost:8080 |
| The API (for curl; no Swagger, it runs as Production). It has no port of its own: it is reached through the app | http://localhost:4200/api/... |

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

Redis is pinned to `redis:7.4-alpine` (the task says `redis:7-alpine`, but that tag moves with every 7.x release).

Architecture: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## The flow, in my words

> *To write yourself: a drawing of the flow from the browser to Kafka and Redis and back, explained in your own words.*

## Stage 6: what happened to the messages and why

I stopped the api container and sent 3 messages straight into Kafka with the console producer. They waited in the kafka container, in the topic admin-notifications, partition 0, at offsets 1, 2 and 3. Offset 0 was a normal message I sent before the stop.

Nothing was lost because Kafka writes every message to its own log and keeps it. Reading a message does not delete it, and the kafka container kept running the whole time. Only the api was stopped. A normal HTTP call to a stopped service would just have failed.

For each consumer group Kafka remembers one number per partition: the offset of the next message to read. Our group dashop-notifications was at 1, and the log ended at 4, so the lag (log end minus current offset) was 3 while the api was off. Before the stop it was 0.

When I started the api again, the consumer rejoined the group and read offsets 1, 2 and 3. It saved them to Redis and committed. The position went to 4, the lag went back to 0, and the messages showed up in the table.

The consumer saves to Redis first and commits second. If the app crashes between the two, the message is read again and I get a duplicate. If it committed first and crashed before saving, Kafka would think the message was done and it would be lost for good.
