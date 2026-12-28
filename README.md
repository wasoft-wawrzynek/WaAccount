# WaAccount

[![Backend Tests](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/pr-backend-tests.yml/badge.svg)](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/pr-backend-tests.yml)
[![Frontend Tests](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/pr-frontend-tests.yml/badge.svg)](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/pr-frontend-tests.yml)
[![E2E Tests](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/pr-e2e-tests.yml/badge.svg)](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/pr-e2e-tests.yml)
[![Deploy](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/deploy-swa.yml/badge.svg?branch=main)](https://github.com/wasoft-wawrzynek/WaAccount/actions/workflows/deploy-swa.yml)

A personal finance app that takes over four recurring money tasks: monthly invoicing, tax figures for a brokerage account, tracking net worth and planning mortgage overpayments. I built it for my own use and run it in production.

## Modules

| | |
|---|---|
| **Invoices**<br>Turns a time log in Google Sheets into a PDF invoice, stores it on Google Drive and emails it on schedule. Sends a reminder when the log has gaps. | **Degiro**<br>Imports a Degiro CSV, matches sales to purchases (FIFO), converts at NBP rates and prepares the yearly figures for the Polish PIT-38 tax return. |
| ![Invoices: preview of a monthly invoice](docs/images/invoices.png) | ![Degiro: sales grouped by year](docs/images/degiro.png) |
| **Investments**<br>A net-worth ledger across accounts and currencies, with a diversification view and loans taken from your own savings. | **Mortgage**<br>Simulates the installment schedule from rate changes and overpayments, and compares what-if scenarios on cost and end date. |
| ![Investments: diversification charts](docs/images/investments.png) | ![Mortgage: comparison of two scenarios](docs/images/mortgage.png) |

All data in the screenshots is synthetic.

## Architecture

```mermaid
flowchart TD
    User([Browser]) --> UI

    subgraph Azure
        UI["Static Web App<br>React + TypeScript"]
        Api["API<br>.NET 9 Azure Functions"]
        Schedules["Schedules<br>timer functions"]
        Modules["Modules<br>Invoices · Degiro · Investments · Mortgage"]
        UI --> Api
        Api --> Modules
        Schedules --> Modules
    end

    Modules --> Db[("Postgres<br>one schema per module")]
    Modules --> Google["Google Drive, Sheets"]
    Modules --> Resend["Resend (email)"]
    Modules --> NBP["NBP exchange rates"]
```

A modular monolith: each module owns its endpoints, logic and tables, and two thin hosts compose them. More in [architecture](docs/architecture.md) and the [decision records](docs/adr/README.md).

## Worth a look

- **One-command local stack:** Docker Postgres, synthetic data and fakes for Google, email and exchange rates, so the app runs without a single secret.
- **Tests at every level:** unit tests per module, database tests on a real Postgres, UI component tests and a Playwright smoke test of the whole stack.
- **CI/CD:** GitHub Actions test the areas a pull request touches; a merge to `main` migrates the databases and deploys.
- **AI agents in a defined process:** agents work in stages (brief, plan, implementation, review) with written rules, and I decide on scope and merges. See the [development process](docs/sdlc.md) and [AGENTS.md](AGENTS.md).

## Run it locally

You need the .NET 9 SDK, Node 22.12+, Azure Functions Core Tools v4, Docker and PowerShell 7.

```powershell
cd app/ui; npm ci; cd ../..
./app/local-stack/dev-up.ps1
```

Open http://localhost:4280 and log in with the user ID `test-user-id`. Details: [local development](docs/local-development.md).

## About this repository

This is a personal project, public so that the code can be read. It has no open-source license, and I don't take outside contributions.
