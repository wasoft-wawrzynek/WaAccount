# Google Drive and Sheets services live in Common

- **Context:** Invoices and Degiro each had their own Google client code, so fakes and fixes had to be written twice.
- **Decision:** `WaAccount.Common/Google/` holds module-agnostic Drive and Sheets services (options, credential and service factories, fakes) that take ids explicitly. Modules build their domain services on top (`InvoiceStorage`, `YearSummaryWriter`). Google SDK `Request` types are allowed only in the Sheets formatting method; an own formatting model would be too big for its one caller.
- **Consequence:** a new Google use goes through Common; don't add Google packages or `GoogleApiOptions` to a module.
