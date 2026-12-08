# Task: Docker, Kafka and Redis

English summary of the Hebrew task sheet (`task.pdf`, 5 pages, dated Dec 3, 2026, by Nava Hager).
Items marked **[unclear]** are not defined in the sheet.

## Goal

Add a "system notifications" screen to the existing admin system. An admin writes a message and sends it. It goes through Kafka and is saved in Redis. A "Show messages" button shows the latest messages.
At the end the whole system (Angular, C# API, Kafka, Redis) starts with one command: `docker compose up`.

## Schedule

| Days | What |
|---|---|
| 1 to middle of 2 | Learn Docker |
| middle of 2 to 3 | Learn Kafka |
| 3 (1-2 hours) | Learn Redis (Strings and Lists only) |
| 4-6 | Project, stages 1-6 |
| 7 | Bonus, for those who finished |
| announced separately | Presentation |

Learning material (run every command yourself): Docker Mastery on Udemy (selected chapters, skip Swarm and Kubernetes), Apache Kafka 101 and Apache Kafka for .NET Developers (Confluent), Redis University intro. Library docs: Confluent Kafka .NET Client, StackExchange.Redis, ASP.NET Core SignalR.

## Architecture (the diagram in words)

1. Angular (admin screen) sends POST and GET to the C# API.
2. The API is the **producer**: it writes each new message to the Kafka topic `admin-notifications`.
3. A **consumer** (a BackgroundService inside the API) reads the topic.
4. The consumer saves each message in Redis with LPUSH + LTRIM. Redis keeps the last 20.
5. GET reads those 20 from Redis. The "Show messages" button never reads from Kafka.
6. Bonus (dashed line): the consumer pushes the message to Angular with SignalR and a toast pops up on the main screen.

All services run in one docker compose.

## Angular screen

- A form with title, body and severity (Info / Warning / Critical), and a "Send" button.
- A "Show messages" button and a table of the last 20 messages.
- Part of the existing admin system, not a new app.

## API

| Method | Route | Does |
|---|---|---|
| POST | `/api/notifications` | Sends the message as JSON to the topic `admin-notifications` (producer) |
| GET | `/api/notifications` | Returns the last 20 messages from Redis |

Message fields: `id`, `title`, `body`, `severity`, `createdAt`, `sentBy`.
Libraries: `Confluent.Kafka` and `StackExchange.Redis`.

**[unclear]** Field types and formats, length limits, who may call the endpoints, response codes.

## Consumer and Redis

- A `BackgroundService` inside the API that listens to the topic with a **fixed GroupId**.
- Every message is saved in a Redis list (LPUSH, then LTRIM to 20 items) and written to the log.

**[unclear]** The GroupId value and the Redis key name.

## docker-compose.yml

One file that runs all services.

| Service | Image | Port | Note |
|---|---|---|---|
| kafka | `apache/kafka` (KRaft mode, no Zookeeper) | 9092 | single broker |
| kafka-ui | `provectuslabs/kafka-ui` | 8080 | to see topics and messages |
| redis | `redis:7-alpine` | 6379 | |
| api | our Dockerfile (multi-stage build) | 5000 | depends on kafka and redis |
| web | our Angular Dockerfile (build, then nginx) | 4200 | |

Kafka and Redis addresses come from environment variables in compose, never fixed in code.

## Kafka: two addresses (hint)

Containers connect to `kafka:29092`. Your computer connects to `localhost:9092`. Without this setting the API container cannot connect.

```yaml
kafka:
  image: apache/kafka:3.9.0
  ports: ["9092:9092"]
  environment:
    KAFKA_NODE_ID: 1
    KAFKA_PROCESS_ROLES: broker,controller
    KAFKA_LISTENERS: PLAINTEXT://:29092,CONTROLLER://:9093,PLAINTEXT_HOST://:9092
    KAFKA_ADVERTISED_LISTENERS: PLAINTEXT://kafka:29092,PLAINTEXT_HOST://localhost:9092
    KAFKA_LISTENER_SECURITY_PROTOCOL_MAP: CONTROLLER:PLAINTEXT,PLAINTEXT:PLAINTEXT,PLAINTEXT_HOST:PLAINTEXT
    KAFKA_CONTROLLER_LISTENER_NAMES: CONTROLLER
    KAFKA_CONTROLLER_QUORUM_VOTERS: 1@kafka:9093
    KAFKA_INTER_BROKER_LISTENER_NAME: PLAINTEXT
    KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR: 1
```

You write the rest of the file yourself.

## The 6 stages

Each stage ends with a commit that works end to end. Do not start the next one before the "done" condition holds.

| # | Stage | What | Done when |
|---|---|---|---|
| 1 | Docker infrastructure | Compose with only kafka, kafka-ui, redis. Create `admin-notifications` from the CLI and send a message with `kafka-console-producer` | The message appears in Kafka UI at `localhost:8080` |
| 2 | Producer | Add `Confluent.Kafka` and `POST /api/notifications` | A send from Swagger appears in Kafka UI |
| 3 | Consumer and Redis | The BackgroundService that reads the topic and saves to Redis, plus `GET /api/notifications` | A message sent with POST comes back in GET |
| 4 | Angular screen | Form, show button and table inside the existing system | Send from the screen and see it in the table |
| 5 | Everything in containers | Dockerfiles for API and Angular, added to compose, addresses in environment variables | In a new folder, `git clone` then `docker compose up --build` gives a working system with no manual step |
| 6 | Break test | Stop the API container, send 3 messages from the CLI, start it again | The README says what happened to the messages and why (hint: offsets and consumer group) |

## Bonus: live popup

When an admin sends a message, everyone with the main screen open sees a toast without clicking anything.

- Server: a SignalR Hub. After saving to Redis, the consumer sends the message to all clients with `IHubContext`.
- Client: the `@microsoft/signalr` package in an Angular service, and a toast component on the main screen.
- Behavior: color by severity. Info closes by itself after 5 seconds. Critical stays until closed.
- Test: two browsers open; sending in one pops a toast in the other.

**[unclear]** Which page is the "main screen". What a Warning toast does (close or stay). The colors.

**Extra step for fast finishers:** run two API replicas (`docker compose up --scale api=2`). What happens to the messages and the toast? Find the problem, explain it in the README and fix it.

## Submission

A repo link with `docker-compose.yml`, two Dockerfiles and a README. The README has run instructions, a drawing of the flow in your own words, and the answer to stage 6.

| Criterion | Weight |
|---|---|
| Starts from a clean clone with one command | 25% |
| Full flow: send, Kafka, Redis, show | 25% |
| Oral explanation | 30% |
| Order: environment variables, error handling, README | 20% |
| Bonus SignalR | up to 10% extra |

AI use is allowed and recommended. Rule: code you cannot explain line by line does not go into the repo. When something breaks, read `docker compose logs` before pasting it to an AI.
Questions during the work go to Nava Hager.

## Oral questions

The presentation is a 10 minute demo and then questions. Be ready to explain in your own words:

1. The difference between an image and a container, and what happens to the data when a container is deleted.
2. How services find each other on the compose network.
3. Topic, partition, offset and consumer group.
4. Why Kafka at all, and not a plain HTTP call between services.
5. Every line in your `docker-compose.yml`.

You may also be asked to make a small code change live.
