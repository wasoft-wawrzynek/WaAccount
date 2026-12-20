# Shared Warsaw clock

- **Why:** three places resolve the Europe/Warsaw zone on their own (one with a Windows-id fallback, two without), so the "today in Warsaw" logic can drift and each copy needs its own test.
- **Where:** `app/api/WaAccount.Schedules/Functions/InvestmentsScheduledFunctions.cs` (`GetWarsawNow`), `app/api/WaAccount.Investments/Services/YearlyInterestAccrualService.cs` (`GetWarsawYearEndUtc`), `app/api/WaAccount.LocalSeed/Scenarios/SeedClock.cs`; target `WaAccount.Common`
- **Size:** S · **Track:** Fix
- **Source:** 20261220-localseed-warsaw-today
