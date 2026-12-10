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

## How a message travels

When an admin presses Send, the browser sends a POST to /api/notifications. It goes to nginx first (the web container), because that is the only door open to the browser, and nginx passes anything that starts with /api to the api container. The api checks the login token and the fields, adds the id, the time and who sent it, and gives the message to Kafka (the topic admin-notifications). Then it answers 202 right away. 202 means "got it", not "it is saved", because at that moment the message is only in Kafka.

The consumer is a background service inside the api. It reads the topic as part of the group dashop-notifications. For each message it checks that the JSON is fine, puts it at the front of a list in Redis (and keeps only the newest 20), and then tells Kafka it is done with that message. After the save it also pushes the message to every open browser through a WebSocket (SignalR), and the browser shows a toast.

The table works in a different way. When I press "Show messages", the browser asks GET /api/notifications, the api reads the list from Redis and answers. It never asks Kafka. So Kafka is the pipe that carries and remembers the messages, and Redis is the quick shelf the screen reads from. If Redis is down the table gives an error, but the messages are still waiting in Kafka and they are saved when Redis comes back.

## Stage 6: what happened to the messages and why

I stopped the api container and sent 3 messages straight into Kafka with the console producer. They waited in the kafka container, in the topic admin-notifications, partition 0, at offsets 1, 2 and 3. Offset 0 was a normal message I sent before the stop.

Nothing was lost because Kafka writes every message to its own log and keeps it. Reading a message does not delete it, and the kafka container kept running the whole time. Only the api was stopped. A normal HTTP call to a stopped service would just have failed.

For each consumer group Kafka remembers one number per partition: the offset of the next message to read. Our group dashop-notifications was at 1, and the log ended at 4, so the lag (log end minus current offset) was 3 while the api was off. Before the stop it was 0.

When I started the api again, the consumer rejoined the group and read offsets 1, 2 and 3. It saved them to Redis and committed. The position went to 4, the lag went back to 0, and the messages showed up in the table.

The consumer saves to Redis first and commits second. If the app crashes between the two, the message is read again and I get a duplicate. If it committed first and crashed before saving, Kafka would think the message was done and it would be lost for good.

## Extra challenge: two api replicas (docker compose up -d --scale api=2)

The first thing that broke was the port. The api had a fixed port 5000 on my computer, and two replicas cannot both use it, so I removed that port. The browser goes through nginx anyway.

With two replicas the messages themselves were fine. Both replicas are in the same Kafka group, and the topic has only one partition, so only one replica gets it and the other one just waits. Every message was saved in Redis once, and when I stopped the working replica the other took over. The toast was the problem. Only the replica that owns the partition pushes, and each replica only knows its own browsers. So in my test only the browsers connected to that replica got the toast, and the rest got nothing. The second problem was the connection itself. SignalR first sends a negotiate request and then opens the WebSocket, and nginx can send them to different replicas. The second replica does not know the connection and answers 404. In my test 8 of 20 connections failed.

I fixed the toast with a Redis backplane. Each replica publishes the push to a Redis channel and listens to it, so the push reaches the browsers on both replicas. I fixed the connection by skipping the negotiate request and using only WebSocket, so there is nothing that can land on the wrong replica. The backplane alone does not fix the 404, because the connection id still lives on one replica. What I lose is the fallback to other transports when WebSockets are blocked. Also, if Redis is down there is no toast, and right after Redis comes back one push can miss a replica that did not subscribe yet (the message is still in the table).

One thing I did not fix: users, stations and messages are JSON files on one shared volume, and the lock only works inside one process. With two replicas writing at the same time I saw failed requests and some lost writes. A real fix needs a database or Redis for that data, which is too big for this project, so I keep one replica when writing.
