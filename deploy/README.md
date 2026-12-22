# deploy

Deployment files of the showcase application (`site/`), never of the NuGet package.

| File | Role |
| --- | --- |
| `compose/dev-db.compose.yml` | Local development PostgreSQL, started by the local launcher. Not a deployment file. |
| `compose/remote.compose.yml` | Production and QA stack: front, API, PostgreSQL, every published port on the loopback only. |
| `docker/Dockerfile.front` | Publishes the WebAssembly showcase (locked restore, fingerprinted assets) and serves it with `StaticServer.Program.cs`. |
| `docker/StaticServer.Program.cs` | Static host of the front: every rule of the published `wwwroot/_headers` (CSP included), the API origin added to `connect-src`, `appsettings.json` written from `API_BASE_URL`, and the cache policy of every response. |
| `docker/Dockerfile.back` | Publishes the showcase API (locked restore); it applies its EF migrations itself at start-up. |

## Environment of the stack

`remote.compose.yml` holds no value and no secret: every variable comes from the environment, for example an env file.

| Variable | Value |
| --- | --- |
| `APP_VERSION` | the version being deployed |
| `FRONT_URL`, `API_BASE_URL` | the public addresses of the front and of the API |
| `DOTNET_SDK_VERSION` | the SDK of the build images, the version of `global.json` |
| `PORT_FRONT`, `PORT_BACK` | the loopback ports the front and the API are published on |
| `APPNAME`, `ENV` | the prefix of the container names (`<APPNAME>-<ENV>-front`); `APPNAME` also names the database |
| `DB_USER`, `DB_PASSWORD` | the PostgreSQL account; the password is a secret |
| `DEPLOYED_AT` (optional) | the moment this release was deployed (ISO 8601); the front writes it to `wwwroot/appsettings.json` as `DeployedAt`, the tooltip of the version. Empty, absent or not a moment: no tooltip (a value that is not a moment logs a warning) |

The API (`site/LyraEuropa.Blazor.Showcase.Back`) reads `ConnectionStrings__DefaultConnection`,
`Cors__Origins__0` (the front's origin, no path, no trailing slash) and `ForwardedHeaders__Enabled`; the compose
file sets them. Its health probes are `/health/live` and `/health/ready` (PostgreSQL included).

## Local proof of the stack

```text
docker compose -p oe-proof --env-file <untracked env file> -f deploy/compose/remote.compose.yml build
docker compose -p oe-proof --env-file <untracked env file> -f deploy/compose/remote.compose.yml up -d --wait
docker compose -p oe-proof --env-file <untracked env file> -f deploy/compose/remote.compose.yml down -v
```

The env file holds the ten required variables above, plus the optional `DEPLOYED_AT`, eleven in all (for example `PORT_FRONT=18080`, `PORT_BACK=18081`,
`API_BASE_URL=http://127.0.0.1:18081/`, `FRONT_URL=http://127.0.0.1:18080`); keep it outside the repository.
