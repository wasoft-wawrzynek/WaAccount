# Two local run modes; dev-up settings are fixed

- **Context:** a half-edited `local.settings.json` or a caller environment variable could send the local stack, also run by agents, to real services or a remote DB.
- **Decision:** (1) The IDE run uses the user's `local.settings.json` alone (real DB and per-service fakes as set there); the `*.example.json` files are its template. (2) `app/local-stack/dev-up.ps1` uses Docker Postgres, all fakes and admin `test-user-id`, defined in the script, generated into `.local/dev/build/<host>/` and also passed as environment variables. It never reads the IDE file. The only knob is `WAACCOUNT_DB_PORT`.
- **Consequence:** don't add a committed stack settings file, a personal override with merge, `-AllowRealServices` or launchSettings profiles to dev-up; all were rejected as too much to remember. Agents use only mode 2.
