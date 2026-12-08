# Local setup, end to end

This guide takes you from nothing to a running SkillHorizon on your own machine, with the same data as the shared snapshot. It works on Windows and on Mac. Follow the steps in order.

Branch: `assessment-families-scoring`. Data snapshot: 7 December 2026, in the private repo `prasenjeit/SkillHorizon-data`.

## 1. What you need

| Tool | Why | Check it with |
|---|---|---|
| Docker Desktop, running | Runs the database, Redis and the five app services | `docker compose version` |
| Git | Gets the code and the data | `git --version` |
| A bash shell | Runs the restore script. On Windows use **Git Bash**, which comes with Git. On Mac use Terminal. | `bash --version` |
| Access to `prasenjeit/SkillHorizon-data` | The database snapshot. It is private: accept the GitHub invite first. | Open the repo page in a browser |

You do not need .NET or Node on your machine. Docker builds everything.

Free ports: 8080 to 8084 for the app. Postgres and Redis use 5432 and 6379, or 15432 and 16379 (see step 3).

## 2. Get the code

If you already have the SkillHorizon repo:

```bash
git remote add prasenjeit https://github.com/prasenjeit/SkillHorizon.git
git fetch prasenjeit
git checkout -b assessment-families-scoring prasenjeit/assessment-families-scoring
```

If the remote or the branch already exists, use `git checkout assessment-families-scoring` and `git pull prasenjeit assessment-families-scoring` instead.

New machine:

```bash
git clone -b assessment-families-scoring https://github.com/prasenjeit/SkillHorizon.git
cd SkillHorizon
```

Get the data next to it (same parent folder):

```bash
git clone https://github.com/prasenjeit/SkillHorizon-data.git ../SkillHorizon-data
```

## 3. Create `.env`

Create a file called `.env` in the SkillHorizon folder, next to `compose.yaml`. Git never shares this file, so everyone makes their own.

```
SKILLHORIZON_SIGNIN_PASSWORD=password
```

Without this line nobody can sign in. Every local account uses this one password.

**If Postgres or Redis already runs on your machine** (port 5432 or 6379 is taken), add these two lines too. They make every `docker compose` command use ports 15432 and 16379 instead:

```
COMPOSE_PATH_SEPARATOR=:
COMPOSE_FILE=compose.yaml:compose.localports.yaml
```

**Optional, for HALO's AI answers:** add your own OpenAI key and a model name it can use. Without them HALO still works with fixed answers.

```
ASSISTANT_PROVIDER=openai
ASSISTANT_MODEL=a-model-your-key-can-use
OPENAI_API_KEY=your-own-key
```

Never commit `.env`.

## 4. Build and start

From the SkillHorizon folder:

```bash
docker compose up -d --build
```

The first build takes 5 to 15 minutes. When it finishes, check:

```bash
docker compose ps
```

`postgres`, `redis`, `control`, `api`, `worker`, `learning` and `web` should all show `healthy`. `seed` runs once and exits; that is expected.

Open http://localhost:8080. You should see the sign-in page. The databases are still nearly empty, so load the data next.

## 5. Load the data

From the SkillHorizon folder (in Git Bash on Windows):

```bash
bash ../SkillHorizon-data/restore.sh
```

The script:
1. checks the four dump files against `SHA256SUMS.txt`;
2. stops the app services (Postgres keeps running);
3. drops and recreates the four databases;
4. loads the four dumps;
5. starts everything again.

It replaces your local SkillHorizon data and touches nothing else. It takes about a minute.

The four dumps are four separate databases, and the app needs all of them:

| Database | Holds |
|---|---|
| `skillhorizon_control` | Which services exist and how they find each other |
| `skillhorizon_domain` | Skills, job roles and targets, people, assignments, audit |
| `skillhorizon_assessment` | Questions and right answers, sittings, answers, sealed results |
| `skillhorizon_progress` | Learning paths, tasks, evidence, HALO conversations |

## 6. Sign in and try it

Open http://localhost:8080. Password for everyone: `password`.

| User ID | What you see |
|---|---|
| `person-ld` | L&D workspace: skill taxonomy (87 skills), benchmark workspace (44 roles), question studio, activation |
| `person-single` | Employee with a sealed Data Analyst result. Open **Assessment** and scroll down for "What happens next". |
| `person-multi` | Can switch between employee and people manager |
| `person-lead` | Competency lead |
| `person-admin` | Platform admin |
| `load-24` | Employee with a fresh Cloud Engineer assessment |
| `load-25` | SAP Consultant |
| `load-26` | Business Consultant |
| `load-27` | AI-Ready Professional |
| `load-28` | Banking Domain Consultant |
| `load-29` | Quality Engineer |

Each person can sit an assessment once per round. To try again, use another person. `load-19`, `load-30` and `load-31` have never sat one. To give someone an assessment, sign in as `person-ld`, open **Activation centre**, pick a published role, type the user IDs (one per line) and press **Launch assessment cycle**. The newest cycle is the one the person sees.

## 7. Day to day

| To | Run |
|---|---|
| Stop | `docker compose stop` |
| Start again | `docker compose up -d` |
| Pick up new code after `git pull` | `docker compose up -d --build` |
| Load a newer snapshot | `git -C ../SkillHorizon-data pull`, then `bash ../SkillHorizon-data/restore.sh` |
| See a service's log | `docker compose logs -f web` (or `api`, `learning`, `worker`, `control`) |

Restarting `web` signs everyone out. Sign in again.

## 8. When something goes wrong

| What you see | Do this |
|---|---|
| `port is already allocated` on 5432 or 6379 | Add the two `COMPOSE_` lines from step 3, then `docker compose up -d`. |
| `port is already allocated` on 8080 to 8084 | Stop whatever uses that port. These ports are fixed. |
| Sign-in says the password is wrong for every account | `.env` is missing or has no `SKILLHORIZON_SIGNIN_PASSWORD`. Fix it, then `docker compose up -d web`. |
| `restore.sh`: "Run this from the SkillHorizon repo folder" | `cd` into the folder that has `compose.yaml`, then run it again. |
| `restore.sh`: a checksum says `FAILED` | The dump is damaged or incomplete. `git -C ../SkillHorizon-data pull` and run again. |
| A service stays `unhealthy` | `docker compose logs <service>`. Most often Postgres was not ready; `docker compose up -d` again. |
| The Assessment page says targets were "Not loaded" | Press **Try again**. If it repeats, check `docker compose logs api`. |
| You want to start completely clean | `docker compose down -v` deletes all local data. Then repeat steps 4 and 5. |

## 9. Keep these private

- `SkillHorizon-data` holds every question with its right answer. Keep the repo private and never copy the dumps into this repo.
- `.env` holds your password and any API key. It is in `.gitignore`; keep it there.

## Not covered here

Running the services outside Docker (for example `dotnet run` from Cursor). The `appsettings.Development.json` files are for that. They expect Postgres on `localhost:5432` with user and password `postgres`, which is not how the Docker database is set up.
