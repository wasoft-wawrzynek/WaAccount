import { existsSync, readFileSync } from "node:fs";
import { homedir } from "node:os";
import { isAbsolute, join, resolve } from "node:path";
import { parseEnv } from "node:util";

export const README = ".agents/tools/google-sheets/README.md";

/** An error the CLI reports as one `[x]` line and turns into an exit code. */
export class ToolError extends Error {
  constructor(
    message: string,
    readonly exitCode: number,
  ) {
    super(message);
  }
}

/** Not configured, key rejected, API disabled: the owner has to fix setup. */
export const notConfigured = (message: string) => new ToolError(`${message} See ${README} (Setup).`, 2);

export interface Config {
  keyFile: string;
  clientEmail: string;
  privateKey: string;
}

/** Reads `<toolDir>/.env` and the service account key file it points to. */
export function loadConfig(toolDir: string): Config {
  const envPath = join(toolDir, ".env");
  if (!existsSync(envPath)) throw notConfigured(`Not configured: ${envPath} is missing; copy .env.example to .env.`);

  const env = parseEnv(readFileSync(envPath, "utf8"));
  const raw = env.GOOGLE_SHEETS_KEY_FILE?.trim();
  if (!raw || raw.includes("<")) throw notConfigured(`Not configured: set GOOGLE_SHEETS_KEY_FILE in ${envPath} to the service account key JSON.`);

  const expanded = raw.startsWith("~") ? join(homedir(), raw.slice(1)) : raw;
  const keyFile = isAbsolute(expanded) ? expanded : resolve(toolDir, expanded);
  if (!existsSync(keyFile)) throw notConfigured(`Key file not found: ${keyFile} (GOOGLE_SHEETS_KEY_FILE).`);

  let key: { client_email?: unknown; private_key?: unknown };
  try {
    key = JSON.parse(readFileSync(keyFile, "utf8"));
  } catch {
    throw notConfigured(`Key file is not valid JSON: ${keyFile}.`);
  }
  if (typeof key.client_email !== "string" || typeof key.private_key !== "string")
    throw notConfigured(`Key file has no client_email or private_key; it must be a service account key: ${keyFile}.`);

  return { keyFile, clientEmail: key.client_email, privateKey: key.private_key };
}
