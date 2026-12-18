import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { JWT } from "google-auth-library";
import { run } from "./cli.ts";

// Read-only scopes: cell values and Drive file metadata (for `list`), nothing else.
const SCOPES = ["https://www.googleapis.com/auth/spreadsheets.readonly", "https://www.googleapis.com/auth/drive.metadata.readonly"];

const toolDir = join(dirname(fileURLToPath(import.meta.url)), "..");

process.exitCode = await run(process.argv.slice(2), {
  toolDir,
  fetch: (input, init) => fetch(input, init),
  tokenFor: ({ clientEmail, privateKey }) => {
    const client = new JWT({ email: clientEmail, key: privateKey, scopes: SCOPES });
    return async () => {
      const { token } = await client.getAccessToken();
      if (!token) throw new Error("no access token returned");
      return token;
    };
  },
  out: (line) => process.stdout.write(`${line}\n`),
  err: (line) => process.stderr.write(`${line}\n`),
});
