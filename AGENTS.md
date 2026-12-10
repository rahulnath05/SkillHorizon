## Product UI

The product interface is React in `src/web`, built with Vite. Do not add product screens as Razor, Blazor, or HTML strings in `SkillHorizon.Web`. That host keeps the session, OpenID Connect, and health, and serves the React build.

Sign-in, refusal, and workspace entry are the React screens from slice 00a. Later slices add persona screens in the same app. See `docs/plans/00a-web.md`.

The application must look like the HTML in `docs/reference/persona-htmls`.

`SkillHorizon-Combined.html` is the full picture. `SkillHorizon-Shell.html` is the chrome. Each persona file is the screen for that workspace. Match layout, type, color, and spacing. Do not copy the prototype control that lets one login become every persona. Workspace entry follows `docs/plans/README.md` and ADR-011.

## Cursor Cloud specific instructions

Cloud agents build `.cursor/Dockerfile` first. That image has the .NET 10 SDK, Node.js 22, and Docker. `dotnet restore SkillHorizon.slnx` is the install step. When `src/web/package.json` exists, the same step installs its npm dependencies. Keep service startup out of that script.

Docker must be running before the app starts. `docker compose up --build` starts Postgres, Redis, the API, the worker, learning, and the web shell. The compose project name is `skillhorizon-v2` (containers are prefixed `skillhorizon-v2-`) so the legacy stack can keep the `skillhorizon` project name. The first boot migrates the domain, assessment, and progress databases and seeds workforce data for zone `local`.

- Web shell: http://localhost:8080/signin
- API health: http://localhost:8081/health
- Worker health: http://localhost:8083/health

Local sign-in identities, separated by who they are rather than by workspace:

- `person-multi` holds Employee and People manager, so the entry screen is shown.
- Demo line managers such as `mgr-apptech@local` (password `password`) also hold Employee and People manager and stop on the entry screen.
- `person-single` holds Employee only and opens that workspace directly.
- `person-unmapped` has legal entity `LE-OTHER` and no workspace grant (sign-in succeeds, no workspace opens).
- `person-nogrant` is mapped and has no workspace grant.
- `person-ld` holds L&D only and opens that workspace directly.
- `person-lead` holds Competency lead for the Data practice and opens that workspace directly.
- `admin` (email `admin`, password `password`) holds Platform admin only and opens the admin workspace.
- Legacy seeded `person-admin` still works for bearer-token tests.
Development signing values are in `.env.example`. They are local defaults, not production secrets.

Framework tests:

```
dotnet test tests/SkillHorizon.Framework.Tests/SkillHorizon.Framework.Tests.csproj
```

The tests start their own hosts. Set `SKILLHORIZON_TEST_DOMAIN` and `SKILLHORIZON_TEST_REDIS` when host port 5432 is not the compose Postgres.
