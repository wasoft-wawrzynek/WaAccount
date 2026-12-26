import { ToolError, notConfigured } from "./config.ts";

export type FetchLike = (input: string | URL, init?: RequestInit) => Promise<Response>;

/** What every call needs: transport, a bearer token and the service account email for hints. */
export interface Api {
  fetch: FetchLike;
  token: () => Promise<string>;
  serviceAccount: string;
}

export interface SheetFile {
  id: string;
  name: string;
  modifiedTime: string;
  owner: string;
}

export interface Tab {
  index: number;
  title: string;
  rows: number;
  columns: number;
  hidden: boolean;
}

const SHEETS = "https://sheets.googleapis.com/v4/spreadsheets";
const DRIVE_FILES = "https://www.googleapis.com/drive/v3/files";

/** Accepts a bare id or a docs.google.com URL and returns the spreadsheet id. */
export function spreadsheetId(input: string): string {
  return /\/spreadsheets\/d\/([A-Za-z0-9_-]+)/.exec(input)?.[1] ?? input;
}

/** Spreadsheets shared with the service account, following Drive's pages. */
export async function listSheets(api: Api): Promise<SheetFile[]> {
  const files: SheetFile[] = [];
  let pageToken: string | undefined;
  do {
    const url = new URL(DRIVE_FILES);
    url.searchParams.set("q", "mimeType='application/vnd.google-apps.spreadsheet' and trashed=false");
    url.searchParams.set("fields", "nextPageToken,files(id,name,modifiedTime,owners(emailAddress))");
    url.searchParams.set("orderBy", "modifiedTime desc");
    url.searchParams.set("pageSize", "1000");
    url.searchParams.set("supportsAllDrives", "true");
    url.searchParams.set("includeItemsFromAllDrives", "true");
    if (pageToken) url.searchParams.set("pageToken", pageToken);

    const page = await getJson<{ nextPageToken?: string; files?: { id: string; name: string; modifiedTime?: string; owners?: { emailAddress?: string }[] }[] }>(api, url, "Drive");
    for (const f of page.files ?? [])
      files.push({ id: f.id, name: f.name, modifiedTime: f.modifiedTime ?? "", owner: f.owners?.[0]?.emailAddress ?? "" });
    pageToken = page.nextPageToken;
  } while (pageToken);
  return files;
}

/** The spreadsheet's title and its tabs with grid size and visibility. */
export async function getTabs(api: Api, id: string): Promise<{ title: string; tabs: Tab[] }> {
  const url = new URL(`${SHEETS}/${encodeURIComponent(id)}`);
  url.searchParams.set("fields", "properties.title,sheets.properties(index,title,hidden,gridProperties(rowCount,columnCount))");
  const meta = await getJson<{
    properties?: { title?: string };
    sheets?: { properties: { index?: number; title: string; hidden?: boolean; gridProperties?: { rowCount?: number; columnCount?: number } } }[];
  }>(api, url, "Sheets", id);
  return {
    title: meta.properties?.title ?? "",
    tabs: (meta.sheets ?? []).map(({ properties: p }) => ({
      index: p.index ?? 0,
      title: p.title,
      rows: p.gridProperties?.rowCount ?? 0,
      columns: p.gridProperties?.columnCount ?? 0,
      hidden: p.hidden ?? false,
    })),
  };
}

/** Cell values of one A1 range, as shown in the sheet or as formulas. */
export async function readRange(api: Api, id: string, range: string, formulas: boolean): Promise<{ range: string; values: string[][] }> {
  const url = new URL(`${SHEETS}/${encodeURIComponent(id)}/values/${encodeURIComponent(range)}`);
  url.searchParams.set("valueRenderOption", formulas ? "FORMULA" : "FORMATTED_VALUE");
  url.searchParams.set("majorDimension", "ROWS");
  const body = await getJson<{ range?: string; values?: unknown[][] }>(api, url, "Sheets", id);
  return { range: body.range ?? range, values: (body.values ?? []).map((row) => row.map((cell) => String(cell ?? ""))) };
}

async function getJson<T>(api: Api, url: URL, apiName: "Sheets" | "Drive", sheetId?: string): Promise<T> {
  let token: string;
  try {
    token = await api.token();
  } catch (e) {
    throw notConfigured(`Google rejected the service account key (${errorText(e)}); the key may be deleted or disabled.`);
  }

  let response: Response;
  try {
    response = await api.fetch(url, { headers: { authorization: `Bearer ${token}`, accept: "application/json" } });
  } catch (e) {
    throw new ToolError(`Google unreachable: ${errorText(e)}.`, 2);
  }
  if (response.ok) return (await response.json()) as T;
  throw await googleError(response, api.serviceAccount, apiName, sheetId);
}

async function googleError(response: Response, serviceAccount: string, apiName: string, sheetId?: string): Promise<ToolError> {
  const text = await response.text();
  let message = text.trim().slice(0, 300) || response.statusText;
  let reasons: string[] = [];
  try {
    const { error } = JSON.parse(text) as { error?: { message?: string; details?: { reason?: string }[]; errors?: { reason?: string }[] } };
    if (error?.message) message = error.message;
    reasons = [...(error?.details ?? []), ...(error?.errors ?? [])].map((d) => d.reason ?? "");
  } catch {
    // not JSON: keep the raw text
  }

  const what = sheetId ? `spreadsheet ${sheetId}` : "the request";
  if (response.status === 403 && (reasons.includes("SERVICE_DISABLED") || reasons.includes("accessNotConfigured") || /has not been used|is disabled/i.test(message)))
    return notConfigured(`The Google ${apiName} API is not enabled in the service account's project: enable it (${message}).`);
  if (response.status === 401) return notConfigured(`Google rejected the token (401: ${message}).`);
  if (response.status === 403)
    return new ToolError(`No access to ${what}: share it with ${serviceAccount} as Viewer (403: ${message}).`, 3);
  if (response.status === 404)
    return new ToolError(`Not found: ${what}. Check the id; a sheet that is not shared with ${serviceAccount} can also look missing (404: ${message}).`, 3);
  if (response.status === 429) return new ToolError(`Google quota exceeded; wait a minute and retry (429: ${message}).`, 3);
  return new ToolError(`Google ${apiName} API error ${response.status}: ${message}`, 3);
}

function errorText(e: unknown): string {
  return e instanceof Error ? e.message : String(e);
}
