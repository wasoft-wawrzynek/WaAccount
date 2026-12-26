# QuestPDF font registration logs to the console

- **Why:** `AddQuestPdf` reports font registration success and errors with `Console.WriteLine`, so they skip `ILogger` levels and Application Insights, and a font failure in Azure goes unnoticed.
- **Where:** `app/api/WaAccount.Invoices/Extensions/ServiceCollectionExtensions.cs:87,91`
- **Size:** S · **Track:** Fix
- **Source:** 20261203-phase2-local-stack
