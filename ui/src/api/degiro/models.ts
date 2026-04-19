/**
 * Degiro API Models
 * Requests and responses for Degiro operations
 */

/**
 * Import Degiro CSV request
 */
export interface ImportDegiroCsvRequest {
  file: File;
}

/**
 * Degiro import result
 */
export interface ImportDegiroCsvResponse {
  transactionsImported: number;
  purchaseLotsCreated: number;
  lotAllocationsCreated: number;
  duplicatesSkipped: number;
  warnings: string[];
  errors: string[];
}

/**
 * Start import response payload
 */
export interface StartImportDegiroCsvResponse {
  jobId: string;
  status: 'queued' | 'processing' | 'completed' | 'failed';
}

/**
 * Import progress response payload
 */
export interface ImportDegiroCsvStatusResponse {
  jobId: string;
  status: 'queued' | 'processing' | 'completed' | 'failed';
  processedRows: number;
  totalRows: number;
  percentage: number;
  result?: ImportDegiroCsvResponse | null;
  error?: string | null;
  createdAtUtc: string;
  completedAtUtc?: string | null;
}

/**
 * Exchange rate metadata used for calculations
 */
export interface ExchangeRateDetails {
  currencyCode: string;
  rateDate: string;
  publishDate: string;
  rate: number;
}

/**
 * Purchase allocation details for a sale
 */
export interface SaleAllocation {
  quantitySold: number;
  purchasePricePerUnit: number;
  purchaseDate: string;
  quantityPurchased: number;
  purchaseExchangeRate?: ExchangeRateDetails | null;
  resultPerUnit: number;
  resultPerUnitPln: number;
  totalResult: number;
  totalResultPln: number;
}

/**
 * Degiro sale details response item
 */
export interface SaleDetails {
  productName?: string | null;
  productIsin?: string | null;
  currencyCode: string;
  transactionDate: string;
  amount: number;
  price?: number | null;
  quantity?: number | null;
  exchangeRate?: ExchangeRateDetails | null;
  totalResult: number;
  totalResultPln: number;
  allocations: SaleAllocation[];
}

/**
 * Degiro dividend response item
 */
export interface Dividend {
  productName?: string | null;
  productIsin?: string | null;
  currencyCode: string;
  transactionDate: string;
  amount: number;
  description?: string | null;
  exchangeRate?: ExchangeRateDetails | null;
}

/**
 * Degiro fee response item
 */
export interface Fee {
  productName?: string | null;
  productIsin?: string | null;
  currencyCode: string;
  transactionDate: string;
  amount: number;
  description?: string | null;
  exchangeRate?: ExchangeRateDetails | null;
}

/**
 * Year export result payload for Google Sheets export
 */
export interface YearExportResult {
  year: number;
  spreadsheetUrl: string;
  salesCount: number;
  dividendsCount: number;
  feesCount: number;
}

/**
 * Loss from a previous year eligible for tax deduction
 */
export interface PreviousYearLoss {
  year: number;
  lossAmountPln: number;
  alreadySettledPln: number;
  settledThisYearPln: number;
}

/**
 * PIT-38 Section C: capital gains from buying/selling assets and transaction fees
 */
export interface PitCapitalGainsSummary {
  salesRevenuePln: number;
  salesCostPln: number;
  transactionFeesPln: number;
  taxDeductibleCostsPln: number;
  previousYearLosses: PreviousYearLoss[];
  totalLossToDeductPln: number;
}

/**
 * PIT-38 Section G: dividends
 */
export interface PitDividendsSummary {
  dividendsTotalPln: number;
  dividendTaxPln: number;
}

/**
 * Yearly PIT values derived from Degiro transactions
 */
export interface PitYearSummary {
  year: number;
  capitalGains: PitCapitalGainsSummary;
  dividends: PitDividendsSummary;
}