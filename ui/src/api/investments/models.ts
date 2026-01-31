/**
 * Investments API Models
 * Requests and responses for investment operations
 */

/**
 * Import account file request
 */
export interface ImportAccountRequest {
  fileName: string;
  fileContent: Uint8Array;
}

/**
 * Import result summary
 */
export interface ImportResult {
  purchases: number;
  sales: number;
  fees: number;
  dividends: number;
  ignored: number;
}
