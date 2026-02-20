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
  warnings: string[];
  errors: string[];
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
  gainLossPerUnit: number;
  totalGainLoss: number;
}

/**
 * Degiro sale details response item
 */
export interface SaleDetailsResponse {
  productName?: string | null;
  productIsin?: string | null;
  currencyCode: string;
  transactionDate: string;
  amount: number;
  price?: number | null;
  quantity?: number | null;
  exchangeRate?: ExchangeRateDetails | null;
  totalGainLoss: number;
  allocations: SaleAllocation[];
}