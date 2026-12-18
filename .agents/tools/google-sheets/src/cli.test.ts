import { test } from "node:test";
import assert from "node:assert/strict";
import { mkdtempSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { run, type Deps } from "./cli.ts";

const SA = "sheets-reader@waaccount-tools.iam.gserviceaccount.com";
const ID = "1AbCdEfGhIjKlMnOpQrStUvWxYz0123456789";

interface Setup {
  env?: string | null;
  key?: object | string | null;
}

function toolDir({ env, key }: Setup = {}): string {
  const dir = mkdtempSync(join(tmpdir(), "gs-tool-"));
  const keyPath = join(dir, "key.json");
  if (key !== null) {
    const content = typeof key === "string" ? key : JSON.stringify(key ?? { client_email: SA, private_key: "-----BEGIN PRIVATE KEY-----\nx\n-----END PRIVATE KEY-----\n" });
    writeFileSync(keyPath, content);
  }
  if (env !== null) writeFileSync(join(dir, ".env"), env ?? `GOOGLE_SHEETS_KEY_FILE=${keyPath}\n`);
  return dir;
}

type Route = (url: URL) => Response | undefined;

function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}

function googleError(code: number, message: string, status: string, reason?: string): Response {
  const details = reason ? [{ "@type": "type.googleapis.com/google.rpc.ErrorInfo", reason }] : [];
  return json(code, { error: { code, message, status, details } });
}

interface Harness {
  code: number;
  out: string[];
  err: string[];
  calls: { url: URL; headers: Headers }[];
}

async function cli(argv: string[], routes: Route[] = [], setup: Setup = {}, token?: () => Promise<string>): Promise<Harness> {
  const out: string[] = [];
  const err: string[] = [];
  const calls: Harness["calls"] = [];
  const deps: Deps = {
    toolDir: toolDir(setup),
    fetch: async (input, init) => {
      const url = new URL(String(input));
      calls.push({ url, headers: new Headers(init?.headers) });
      for (const route of routes) {
        const response = route(url);
        if (response) return response;
      }
      return googleError(500, `no fake route for ${url}`, "INTERNAL");
    },
    tokenFor: () => token ?? (async () => "fake-token"),
    out: (line) => out.push(line),
    err: (line) => err.push(line),
  };
  const code = await run(argv, deps);
  return { code, out, err, calls };
}

const valuesRoute = (values: string[][], range = "Sheet1!A1:C9"): Route => (url) =>
  url.pathname.includes("/values/") ? json(200, { range, majorDimension: "ROWS", values }) : undefined;

const rows = (n: number): string[][] => Array.from({ length: n }, (_, i) => [`r${i + 1}`, String(i + 1)]);

// --- configuration -------------------------------------------------------

test("missing .env exits 2 with a README pointer", async () => {
  const r = await cli(["list"], [], { env: null });
  assert.equal(r.code, 2);
  assert.match(r.err.join("\n"), /\.env/);
  assert.match(r.err.join("\n"), /README\.md/);
  assert.equal(r.calls.length, 0);
});

test("placeholder key path exits 2 naming the variable", async () => {
  const r = await cli(["list"], [], { env: "GOOGLE_SHEETS_KEY_FILE=C:/Users/<you>/.secrets/key.json\n" });
  assert.equal(r.code, 2);
  assert.match(r.err.join("\n"), /GOOGLE_SHEETS_KEY_FILE/);
  assert.match(r.err.join("\n"), /README\.md/);
});

test("missing key file exits 2 naming the path", async () => {
  const r = await cli(["list"], [], { key: null });
  assert.equal(r.code, 2);
  assert.match(r.err.join("\n"), /key\.json/);
  assert.match(r.err.join("\n"), /not found/);
});

test("key file that is not a service account key exits 2", async () => {
  const r = await cli(["list"], [], { key: '{"type":"authorized_user"}' });
  assert.equal(r.code, 2);
  assert.match(r.err.join("\n"), /client_email/);
});

test("rejected key (token failure) exits 2 with a README pointer", async () => {
  const r = await cli(["list"], [], {}, async () => {
    throw new Error("invalid_grant: Invalid JWT Signature.");
  });
  assert.equal(r.code, 2);
  assert.match(r.err.join("\n"), /invalid_grant/);
  assert.match(r.err.join("\n"), /README\.md/);
});

// --- Google errors -------------------------------------------------------

test("403 on a sheet names the service account email to share with", async () => {
  const r = await cli(["read", ID, "A1:B2"], [() => googleError(403, "The caller does not have permission", "PERMISSION_DENIED")]);
  assert.equal(r.code, 3);
  const err = r.err.join("\n");
  assert.match(err, /share/i);
  assert.ok(err.includes(SA), err);
});

test("403 because the API is disabled says to enable it, not to share", async () => {
  const r = await cli(["tabs", ID], [() => googleError(403, "Google Sheets API has not been used in project 123 before or it is disabled.", "PERMISSION_DENIED", "SERVICE_DISABLED")]);
  assert.equal(r.code, 2);
  const err = r.err.join("\n");
  assert.match(err, /enable/i);
  assert.match(err, /Sheets API/);
  assert.doesNotMatch(err, /share it with/i);
});

test("404 says not found and names the service account email", async () => {
  const r = await cli(["tabs", ID], [() => googleError(404, "Requested entity was not found.", "NOT_FOUND")]);
  assert.equal(r.code, 3);
  const err = r.err.join("\n");
  assert.match(err, /not found/i);
  assert.ok(err.includes(SA), err);
});

test("400 passes Google's message through (bad range)", async () => {
  const r = await cli(["read", ID, "Nope!A1"], [() => googleError(400, "Unable to parse range: Nope!A1", "INVALID_ARGUMENT")]);
  assert.equal(r.code, 3);
  assert.match(r.err.join("\n"), /Unable to parse range: Nope!A1/);
});

// --- read ----------------------------------------------------------------

test("read prints the range, TSV rows and a row count, with the bearer token", async () => {
  const r = await cli(["read", ID, "Sheet1!A1:C9"], [valuesRoute([["name", "amount"], ["rent", "1200"]])]);
  assert.equal(r.code, 0);
  assert.deepEqual(r.out, ["# range: Sheet1!A1:C9", "name\tamount", "rent\t1200", "(2 rows)"]);
  assert.equal(r.calls[0].headers.get("authorization"), "Bearer fake-token");
});

test("read caps output at 500 rows by default and says it was truncated", async () => {
  const r = await cli(["read", ID, "A:B"], [valuesRoute(rows(600))]);
  assert.equal(r.code, 0);
  const body = r.out.filter((l) => !l.startsWith("#") && !l.startsWith("[") && !l.startsWith("("));
  assert.equal(body.length, 500);
  assert.equal(body[499], "r500\t500");
  assert.equal(r.out.at(-2), "[truncated] showed 500 of 600 rows; pass --max-rows for more.");
  assert.equal(r.out.at(-1), "(600 rows)");
});

test("read --max-rows widens or narrows the cap", async () => {
  const r = await cli(["read", ID, "A:B", "--max-rows", "10"], [valuesRoute(rows(11))]);
  assert.equal(r.code, 0);
  assert.equal(r.out.filter((l) => /^r\d+\t/.test(l)).length, 10);
  assert.match(r.out.join("\n"), /\[truncated\] showed 10 of 11 rows/);

  const all = await cli(["read", ID, "A:B", "--max-rows", "600"], [valuesRoute(rows(600))]);
  assert.equal(all.out.filter((l) => /^r\d+\t/.test(l)).length, 600);
  assert.doesNotMatch(all.out.join("\n"), /truncated/);
});

test("read asks for formatted values by default and formulas with --formulas", async () => {
  const plain = await cli(["read", ID, "A1:B2"], [valuesRoute([["=SUM(B1:B2)"]])]);
  assert.equal(plain.calls[0].url.searchParams.get("valueRenderOption"), "FORMATTED_VALUE");

  const formulas = await cli(["read", ID, "A1:B2", "--formulas"], [valuesRoute([["=SUM(B1:B2)"]])]);
  assert.equal(formulas.calls[0].url.searchParams.get("valueRenderOption"), "FORMULA");
  assert.equal(formulas.out[1], "=SUM(B1:B2)");
});

test("read encodes a quoted tab name with spaces in the range", async () => {
  const r = await cli(["read", ID, "'Koszty 2026'!A1:D20"], [valuesRoute([["x"]])]);
  assert.equal(r.code, 0);
  const path = r.calls[0].url.pathname;
  const prefix = `/v4/spreadsheets/${ID}/values/`;
  assert.ok(path.startsWith(prefix), path);
  assert.equal(decodeURIComponent(path.slice(prefix.length)), "'Koszty 2026'!A1:D20");
  assert.ok(!path.includes(":D20"), `colon must be encoded: ${path}`);
});

test("read accepts a full sheet URL instead of an id", async () => {
  const r = await cli(["read", `https://docs.google.com/spreadsheets/d/${ID}/edit#gid=0`, "A1:B2"], [valuesRoute([["x"]])]);
  assert.equal(r.code, 0);
  assert.ok(r.calls[0].url.pathname.includes(`/spreadsheets/${ID}/values/`), r.calls[0].url.pathname);
});

test("read escapes tabs, newlines and backslashes inside cells", async () => {
  const r = await cli(["read", ID, "A1:B1"], [valuesRoute([["a\tb", "line1\nline2", "C:\\x"]])]);
  assert.equal(r.out[1], "a\\tb\tline1\\nline2\tC:\\\\x");
});

test("read of an empty range prints zero rows", async () => {
  const r = await cli(["read", ID, "Z1:Z9"], [(url) => (url.pathname.includes("/values/") ? json(200, { range: "Sheet1!Z1:Z9", majorDimension: "ROWS" }) : undefined)]);
  assert.equal(r.code, 0);
  assert.deepEqual(r.out, ["# range: Sheet1!Z1:Z9", "(0 rows)"]);
});

// --- tabs ----------------------------------------------------------------

test("tabs lists each tab with its size and visibility", async () => {
  const meta = {
    properties: { title: "Budget" },
    sheets: [
      { properties: { sheetId: 0, index: 0, title: "Koszty", gridProperties: { rowCount: 1000, columnCount: 26 } } },
      { properties: { sheetId: 7, index: 1, title: "Archive", hidden: true, gridProperties: { rowCount: 50, columnCount: 4 } } },
    ],
  };
  const r = await cli(["tabs", ID], [(url) => (url.pathname.endsWith(`/spreadsheets/${ID}`) ? json(200, meta) : undefined)]);
  assert.equal(r.code, 0);
  assert.deepEqual(r.out, ["# spreadsheet: Budget", "index\ttitle\trows\tcolumns\thidden", "0\tKoszty\t1000\t26\tno", "1\tArchive\t50\t4\tyes", "(2 rows)"]);
  assert.match(r.calls[0].url.searchParams.get("fields") ?? "", /sheets\.properties/);
});

// --- list ----------------------------------------------------------------

test("list queries Drive for spreadsheets only and follows pages", async () => {
  const r = await cli(["list"], [
    (url) => {
      if (!url.pathname.endsWith("/drive/v3/files")) return undefined;
      return url.searchParams.get("pageToken") === "p2"
        ? json(200, { files: [{ id: "b", name: "Second", modifiedTime: "2026-12-01T10:00:00.000Z", owners: [{ emailAddress: "owner@example.com" }] }] })
        : json(200, { nextPageToken: "p2", files: [{ id: "a", name: "First", modifiedTime: "2026-11-01T10:00:00.000Z", owners: [{ emailAddress: "owner@example.com" }] }] });
    },
  ]);
  assert.equal(r.code, 0);
  assert.equal(r.calls.length, 2);
  const q = r.calls[0].url.searchParams.get("q") ?? "";
  assert.match(q, /mimeType\s*=\s*'application\/vnd\.google-apps\.spreadsheet'/);
  assert.match(q, /trashed\s*=\s*false/);
  assert.deepEqual(r.out, [
    "id\tname\tmodified\towner",
    "a\tFirst\t2026-11-01T10:00:00.000Z\towner@example.com",
    "b\tSecond\t2026-12-01T10:00:00.000Z\towner@example.com",
    "(2 rows)",
  ]);
});

test("list with nothing shared names the service account email", async () => {
  const r = await cli(["list"], [(url) => (url.pathname.endsWith("/drive/v3/files") ? json(200, { files: [] }) : undefined)]);
  assert.equal(r.code, 0);
  assert.deepEqual(r.out, ["id\tname\tmodified\towner", "(0 rows)"]);
  assert.ok(r.err.join("\n").includes(SA));
});

test("Drive API disabled on list says to enable the Drive API", async () => {
  const r = await cli(["list"], [() => googleError(403, "Google Drive API has not been used in project 123 before or it is disabled.", "PERMISSION_DENIED", "SERVICE_DISABLED")]);
  assert.equal(r.code, 2);
  assert.match(r.err.join("\n"), /Drive API/);
});

// --- usage ---------------------------------------------------------------

test("no command or an unknown one prints usage and exits 1", async () => {
  for (const argv of [[], ["write", ID]]) {
    const r = await cli(argv);
    assert.equal(r.code, 1, argv.join(" "));
    assert.match(r.err.join("\n"), /usage/i);
    assert.equal(r.calls.length, 0);
  }
});

test("read without a range, or a bad --max-rows, exits 1", async () => {
  for (const argv of [["read", ID], ["read", ID, "A1:B2", "--max-rows", "0"], ["read", ID, "A1:B2", "--max-rows", "abc"]]) {
    const r = await cli(argv);
    assert.equal(r.code, 1, argv.join(" "));
    assert.equal(r.calls.length, 0);
  }
});
