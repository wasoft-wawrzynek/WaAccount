# google-sheets

Reads Google Sheets that the owner has shared with this tool's service account. Agents use it to extract data, or to plan features from the layout of sheets the app doesn't use yet. It is read-only and sees only the sheets shared with it. Shared rules for every tool: [../README.md](../README.md).

## Setup (owner, once)
1. In the [Google Cloud console](https://console.cloud.google.com/), create a project, for example `waaccount-tools`.
2. Under APIs & Services → Library, enable the **Google Sheets API** and the **Google Drive API**.
3. Under IAM & Admin → Service accounts, create a service account, for example `sheets-reader`. Give it no roles: sharing a sheet is all the access it needs.
4. On the service account, open Keys → Add key → Create new key → JSON. Store the file **outside the repo**, for example `C:\Users\<you>\.secrets\waaccount-sheets-reader.json`.
5. Copy `.env.example` to `.env` in this folder (`.env` is git-ignored), and set `GOOGLE_SHEETS_KEY_FILE` to the key's path.
6. Install the dependencies once: `npm ci --prefix .agents/tools/google-sheets`. npm may warn that it skipped esbuild's install script. The tool works without that script.
7. Share each sheet the agents may read with the service account's email (`client_email` in the key, `…@<project>.iam.gserviceaccount.com`). Give it **Viewer** access and untick "Notify people".
8. Check the setup: `npm --prefix .agents/tools/google-sheets -s run sheets -- list` should list the shared sheet.

To revoke access, unshare the sheet. To revoke the tool, delete the key in the console.

## Cloud setup
Not available in a cloud session (`CLAUDE_CODE_REMOTE=true`). The tool needs the service account's key file. The cloud environment holds no secret, because the repo will be public and environment variables are not masked ([ops/cloud-setup/](../../../ops/cloud-setup/README.md)). The shared sheets also hold real data, which stays off the cloud VM. Reading sheets runs in a local session.

## Use
Run from the repo root. `<id>` is the spreadsheet id, or the whole `docs.google.com/spreadsheets/d/…` URL.
```
npm --prefix .agents/tools/google-sheets -s run sheets -- list
npm --prefix .agents/tools/google-sheets -s run sheets -- tabs <id>
npm --prefix .agents/tools/google-sheets -s run sheets -- read <id> "'Koszty 2026'!A1:H50"
npm --prefix .agents/tools/google-sheets -s run sheets -- read <id> "Koszty 2026" --formulas
npm --prefix .agents/tools/google-sheets -s run sheets -- read <id> A:Z --max-rows 2000   # wider output, only on request
```

- **Commands:**
  - `list` shows the spreadsheets shared with the service account: id, name, last modified, owner.
  - `tabs` shows each tab's index, title, grid rows and columns, and whether it is hidden.
  - `read` shows the cell values of an A1 range. A tab name alone reads the whole tab. Quote tab names that contain spaces, as `'Tab name'!A1:B2`.
- **Values or formulas:** `read` prints values as the sheet shows them, with number and date formatting applied. Pass `--formulas` to see the formulas instead. Cells without a formula show their value either way.
- **Output:** tab-separated, one sheet row per line. A backslash, tab or line break inside a cell is escaped as `\\`, `\t` or `\n`. `read` starts with a `# range: …` line that gives the range Google resolved, so you can work out row numbers from it. Google leaves out empty cells at the end of a row, and empty rows at the end of the range. Every result ends with `(N rows)`.
- **Capped output:** `list` and `read` show at most 500 rows. When a result is cut, a `[truncated] showed 500 of N rows` line comes before the footer. Use a narrower range, or pass `--max-rows` only on request.
- **Exit codes:**
  - `0` = success.
  - `1` = wrong arguments.
  - `2` = setup: not configured, the key was rejected, an API is disabled, or Google can't be reached. The message points to Setup.
  - `3` = Google refused the request: the sheet isn't shared (the message names the email to share with), the sheet wasn't found, or the range is bad.

  On any failure an `[x]` line goes to stderr.
- **Data:** shared sheets hold the owner's real data. Read them only for the task at hand. Their contents go into repo files only as synthetic or anonymised data, and only on request (`AGENTS.md` hard rule 4).

## Tests
`npm --prefix .agents/tools/google-sheets test` runs `node --test` with a fake `fetch`. The tests need no key and no network. `npm --prefix .agents/tools/google-sheets run typecheck` checks the types.

## Why
- **A service account, not the app's OAuth token:** the app's token can reach the owner's whole Drive. The service account sees only what is shared with it, and it has no roles in the Google Cloud project.
- **Read-only scopes:** the tool asks for `spreadsheets.readonly` and `drive.metadata.readonly`. Drive is used only to list the shared spreadsheets. The tool can't read any other file's content, and it can't write anything.
- **`fetch` against the REST API, with `google-auth-library` for the token:** this keeps one small dependency, not the whole `googleapis` package. `tsx` runs the TypeScript directly, so the tool has no build step.
- **Formatted values by default:** they match what the owner sees in the sheet. Use `--formulas` when you need to understand how a sheet calculates.
