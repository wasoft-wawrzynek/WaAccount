# One fake switch per external service

- **Context:** local runs and tests must never reach real Google, Resend or NBP, but you sometimes want to mix real and fake.
- **Decision:** booleans `ExternalServices__{Google,Email,Nbp}__UseFake`. A missing value means real, so prod needs no new setting. Fakes write under `.local/outbox/` (Drive, Sheets, mail) or return deterministic data (NBP). No single global switch, no `Fake|Real` enum.
- **Consequence:** a new external service gets its own `UseFake` switch and fake in the same change, and `dev-up` forces it to `true`.
