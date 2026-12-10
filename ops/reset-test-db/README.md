# Reset test database

Resets a remote **test** database, typically the Supabase test project, to a synthetic seed scenario. It is an operator tool for you, not for agents. Local Docker databases are reset with `app/local-stack/dev-up.ps1 -Seed <scenario>`.

## What it does
1. Reads the connection string only from `WAACCOUNT_TEST_DB_CONNECTION`.
2. Prints the host, database and user. You then type the Supabase project ref to confirm. The script takes the ref from the pooler user `postgres.<ref>` or the direct host `db.<ref>.supabase.co`; for any other server you type the host name.
3. Runs `WaAccount.LocalSeed --allow-remote`. It drops the `degiro`, `investments` and `mortgage` schemas, migrates them again and seeds the scenario: `default` (user `test-user-id`, all modules) or `empty`. Other schemas (`auth`, `storage`, `public`) are not touched.

## Run
```powershell
$env:WAACCOUNT_TEST_DB_CONNECTION = 'Host=<pooler-host>;Port=5432;Database=postgres;Username=postgres.<ref>;Password=<password>;SSL Mode=Require'
./ops/reset-test-db/reset-test-db.ps1 -WhatIf              # shows the target and what would be dropped, changes nothing
./ops/reset-test-db/reset-test-db.ps1 -Scenario default    # asks for the project ref, then resets
Remove-Item env:WAACCOUNT_TEST_DB_CONNECTION
```

> Never set this variable to the production connection string. The guard is the typed project ref, so read the printed target before you type it.

The Invoices time log is not reset: it lives in Google Sheets, and the local fixture the seeder writes only feeds the local fakes.
