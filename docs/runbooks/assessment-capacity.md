# Runbook: assessment capacity

Slice 20.7. How one zone is shaped for exam-day load, what to watch, and what to scale first. Plan: [20 Assessment capacity](../plans/20-assessment-capacity.md).

## The shape

```
browser ──► lb (nginx) :8080 ──► web ×2 ──► lb :8085 ──► learning ×2 ──┐
                                   │                                    │
                                   └──► api ──────────────► pgbouncer ◄─┘──► postgres
```

Run it on one machine:

```
docker compose -f compose.yaml -f compose.localports.yaml -f compose.scale.yaml up -d
```

The two web replicas share their data-protection keys (volume `skillhorizon-v2-keys` under the `skillhorizon-v2` compose project), so a sign-in cookie or form token made by one replica is accepted by the other. Nothing a second replica needs is held in memory, except two things that are safe to keep per replica:

- the sitting grant cache in learning (60 s; sealing always reads the grant fresh);
- the rate-limit counters in web (60 sitting calls a minute per person). With two replicas, one person can reach at most twice that. A shared limiter in Redis is the next step if that matters.

## Connection table (20.1)

Every host talks to PgBouncer in transaction mode. PgBouncer keeps the real connections to Postgres.

| Layer | Setting | Value |
|---|---|---|
| Postgres | `max_connections` | 200 |
| Postgres | alarm line (80%) | 160 |
| PgBouncer | `pool_mode` | transaction |
| PgBouncer | `default_pool_size` per database | 25, plus 5 reserve |
| PgBouncer | `max_db_connections` per database | 40 |
| PgBouncer | databases | 3 (domain, assessment, progress): at most 3 × 40 = 120 server connections |
| api | `Maximum Pool Size` (domain) | 80, to PgBouncer |
| learning, each replica | assessment / progress | 60 / 30, to PgBouncer |
| worker | domain | 20, to PgBouncer |

Client pool sizes are connections to PgBouncer, not to Postgres, so they can add up to more than 200. What reaches Postgres is capped by PgBouncer at 160.

Every connection string through PgBouncer carries `No Reset On Close=true;Max Auto Prepare=0`, because a transaction-mode pooler cannot keep session state. The code takes no session-level locks and keeps no prepared statements. The one temp table (family import) lives inside a single transaction (`ON COMMIT DROP`).

Migrations run on start-up in every replica. On a fresh database, two learning replicas can race. One fails and restarts, and the journal makes the second attempt a no-op. For a real zone, run migrations once, before the replicas start.

## Alarms

| Alarm | Where | Meaning | First move |
|---|---|---|---|
| `assessment.pool_low` | learning log | A question family has used 80% of its versions | Import the next content release, or retire the family |
| `upstream.circuit_open` | learning log | Core failed 20 calls in a row; calls fail fast for 10 s | Look at api health and its database connections |
| `upstream.retry` | learning log | A read to core was retried | One or two are normal; a steady stream means api is slow |
| HTTP 429 on `/api/sittings/*` | web | A person passed 60 sitting calls a minute | Normal for a script; for a person, raise `SkillHorizon:RateLimit:SittingPerMinute` |
| Postgres connections over 160 | `pg_stat_activity` | The pooler is at its cap | See "What to scale first" |

## What to scale first

1. **Answers slow, CPU high on learning:** add learning replicas. Learning keeps nothing a replica needs, and the load balancer picks them up by name.
2. **Answers slow, learning waiting on the database:** raise PgBouncer `default_pool_size` for `assessment`, while total server connections stay under the 160 line. Then look at the Postgres CPU.
3. **Start slow, answers fine:** start reads the grant from core. Add api capacity or look at the domain database. The grant cache already spares core on every answer.
4. **Pages slow, sittings fine:** add web replicas.
5. **Postgres at its connection cap:** do not raise `max_connections` first. Lower the client pools, or move a database to its own server.

## Running the load test (20.5)

```
k6 run tests/load/sitting.js                                     # 1,000 sitters + 200 readers, about 25 minutes
SITTERS=20 READERS=5 THINK_MIN=1 THINK_MAX=2 RAMP=10s READ_FOR=1m OFFSET=100 k6 run tests/load/sitting.js   # smoke
```

- On a Mac with Colima, run k6 **inside the Docker network**, not from the Mac. The Mac-to-VM port forward is not built for 1,200 open connections: on 3 Dec 2026 it collapsed six minutes into a run and took the Docker socket with it, while every container inside stayed healthy. Inside the network:

  ```
  docker run --rm --network skillhorizon-v2_default -v "$PWD/tests/load:/scripts" \
    -e BASE_URL=http://lb:8080 -e OFFSET=1400 grafana/k6:0.54.0 run /scripts/sitting.js
  ```

  Start the stack with `LOAD_PEOPLE=8000` when a run needs people above 1,400.
- Each sitter is a different person (`load-N`), so a person used once is sealed. `OFFSET` moves a new run to fresh people, and `compose.scale.yaml` creates 1,400.
- In CI the test runs only on a manual start (`ci.yml`, input `load_test`).

### Reading the report

| Line | Limit | What it means |
|---|---|---|
| `sitting_start_ms` p95 | < 2,000 ms | Opening or resuming a sitting |
| `sitting_answer_ms` p95 | < 500 ms | Saving one answer and choosing the next question |
| `sitting_errors` | < 0.1% | Any start, answer or seal that was not 200, or a sitting that did not reach seal |
| `http_req_failed{scenario:readers}` | < 0.1% | Dashboard reads |
| `sittings_sealed` | = sitters | Every person finished |

Database connections are not in the k6 report. Sample them while the test runs:

```
psql -h localhost -p 15432 -U skillhorizon -d skillhorizon_domain -Atc "select count(*) from pg_stat_activity where backend_type='client backend'"
```

After the run, prove no version was served twice:

```sql
-- assessment database: must be 0 rows
SELECT instance_id FROM assessment.served WHERE instance_id IS NOT NULL GROUP BY 1 HAVING count(*) > 1;
-- and no person met the same family twice
SELECT s.subject_id, i.family_id FROM assessment.served v
JOIN assessment.sitting s USING (sitting_id) JOIN assessment.instance i USING (instance_id)
GROUP BY 1, 2 HAVING count(*) > 1;
```

## Results

### 3 Dec 2026, one laptop (Intel i5, 4 cores; Colima VM with 6 vCPU, 10 GB), `compose.scale.yaml`, k6 inside the Docker network

Not a pass yet. These numbers show where the code stood, not what a server can carry, because k6, both replicas of each host, Postgres and the pooler shared four cores.

| Run | Start p95 | Answer p95 | Errors | Sealed | Note |
|---|---|---|---|---|---|
| 1. k6 on the Mac | - | - | - | - | The Mac-to-VM tunnel collapsed after 6 minutes; the containers inside stayed healthy. Void. |
| 2. Inside the network, before fixes | 2.42 s | 15.4 s | 9.4% | 43 / 1,000 | Every serve bumped `exposure_count` on the same rows: a lock queue |
| 3. Counter removed (migration 0008) | **0.26 s** ✓ | 5.3 s ✗ | 1.9% ✗ | 706 / 1,000 | Readers 0 errors ✓; peak 67 database connections of 200 ✓ |
| 4. Family selection 31 ms → 3 ms | smoke run only (30 sitters): answer p95 0.29 s, 0 errors | | | | The full 1,000-person run is not yet repeated with this build |

Harder test (5-10 s think time, about 6 times the target traffic): the VM was fully busy (1% idle, load average 45, Postgres about 2 cores). That is beyond this laptop, not a code fault.

What is left: repeat run 4 at full size; if answers still miss 500 ms, look at the per-answer transaction (it locks the sitting, closes the served row, reads the estimates, and picks the next question in one transaction) and at running the load test on a machine that is not also running k6.

No-repeat check over every sitting run that day (5,845 sittings; 4,203 family versions served in 1,437 of them): 0 versions served twice, 0 people meeting a family or a bank item twice, highest family exposure 2.6% of sittings (limit 15%), 0 families past the 80% pool alarm.
