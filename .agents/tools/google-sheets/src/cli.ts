import { parseArgs } from "node:util";
import { README, ToolError, loadConfig, type Config } from "./config.ts";
import { getTabs, listSheets, readRange, spreadsheetId, type Api, type FetchLike } from "./google.ts";

export type { FetchLike };

export interface Deps {
  /** Folder holding `.env`; the key path in it may be relative to this folder. */
  toolDir: string;
  fetch: FetchLike;
  /** Builds the token source for a configured service account. */
  tokenFor: (config: Config) => () => Promise<string>;
  out: (line: string) => void;
  err: (line: string) => void;
}

export const DEFAULT_MAX_ROWS = 500;

const USAGE = `Usage (read-only; details in ${README}):
  list [--max-rows N]                               spreadsheets shared with the service account
  tabs <id|url>                                     tabs with grid size and visibility
  read <id|url> <range> [--formulas] [--max-rows N] cell values of an A1 range, e.g. 'Koszty 2026'!A1:H50`;

/** Runs one command and returns the process exit code: 0 ok, 1 usage, 2 setup, 3 Google refused the request. */
export async function run(argv: string[], deps: Deps): Promise<number> {
  let command: string | undefined;
  let args: string[];
  let formulas: boolean;
  let maxRows: number;
  try {
    const parsed = parseArgs({
      args: argv,
      allowPositionals: true,
      options: { formulas: { type: "boolean", default: false }, "max-rows": { type: "string" } },
    });
    [command, ...args] = parsed.positionals;
    formulas = parsed.values.formulas ?? false;
    maxRows = parseMaxRows(parsed.values["max-rows"]);
    const arity: Record<string, number> = { list: 0, tabs: 1, read: 2 };
    if (command === undefined || !(command in arity)) throw new Error(command ? `unknown command '${command}'` : "no command");
    if (args.length !== arity[command]) throw new Error(`'${command}' takes ${arity[command]} argument(s), got ${args.length}`);
  } catch (e) {
    deps.err(`[x] ${e instanceof Error ? e.message : String(e)}`);
    deps.err(USAGE);
    return 1;
  }

  try {
    const config = loadConfig(deps.toolDir);
    const api: Api = { fetch: deps.fetch, token: deps.tokenFor(config), serviceAccount: config.clientEmail };

    if (command === "list") {
      const files = await listSheets(api);
      table(deps, ["id", "name", "modified", "owner"], files.map((f) => [f.id, f.name, f.modifiedTime, f.owner]), maxRows);
      if (files.length === 0) deps.err(`[i] Nothing is shared with ${config.clientEmail} yet: share a sheet with it as Viewer.`);
    } else if (command === "tabs") {
      const { title, tabs } = await getTabs(api, spreadsheetId(args[0]));
      deps.out(`# spreadsheet: ${cell(title)}`);
      table(deps, ["index", "title", "rows", "columns", "hidden"], tabs.map((t) => [String(t.index), t.title, String(t.rows), String(t.columns), t.hidden ? "yes" : "no"]), Infinity);
    } else {
      const { range, values } = await readRange(api, spreadsheetId(args[0]), args[1], formulas);
      deps.out(`# range: ${cell(range)}`);
      table(deps, null, values, maxRows);
    }
    return 0;
  } catch (e) {
    if (e instanceof ToolError) {
      deps.err(`[x] ${e.message}`);
      return e.exitCode;
    }
    throw e;
  }
}

function parseMaxRows(value: string | undefined): number {
  if (value === undefined) return DEFAULT_MAX_ROWS;
  const n = Number(value);
  if (!Number.isInteger(n) || n < 1) throw new Error(`--max-rows must be a positive whole number, got '${value}'`);
  return n;
}

/** TSV body capped at maxRows, then a truncation line if cut, then the total like psql: `(N rows)`. */
function table(deps: Deps, header: string[] | null, rows: string[][], maxRows: number): void {
  if (header) deps.out(header.join("\t"));
  for (const row of rows.slice(0, maxRows)) deps.out(row.map(cell).join("\t"));
  if (rows.length > maxRows) deps.out(`[truncated] showed ${maxRows} of ${rows.length} rows; pass --max-rows for more.`);
  deps.out(`(${rows.length} rows)`);
}

/** Keeps one cell on one TSV field: backslash, tab, CR and LF are escaped. */
function cell(value: string): string {
  return value.replace(/\\/g, "\\\\").replace(/\t/g, "\\t").replace(/\r/g, "\\r").replace(/\n/g, "\\n");
}
