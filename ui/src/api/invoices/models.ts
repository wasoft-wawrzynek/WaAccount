/**
 * Invoice API Models
 * Requests and responses for invoice operations
 */

/**
 * Invoice details for generation and processing
 */
export interface InvoiceDetails {
  hourlyRate: number;
  codingHours: number;
  managementHours: number;
  additionalServicesNet?: number | null;
  purchaseNumber: string;
}

/**
 * Download invoice request
 */
export interface DownloadInvoiceRequest {
  year: number;
  month: number;
  invoice: InvoiceDetails;
}

/**
 * Process invoice request
 * Details are optional - if not provided, will be read from configured source
 */
export interface ProcessInvoiceRequest {
  year: number;
  month: number;
  invoiceDate?: string;
  saleDate?: string;
  invoice?: InvoiceDetails;
  recipientEmail?: string;
  recipientName?: string;
  baseFolderId?: string;
}

/**
 * Process invoice response
 */
export interface ProcessInvoiceResponse {
  success: boolean;
  message?: string;
  data?: any;
  [key: string]: any;
}

/**
 * Invoice status/preview response
 */
export interface InvoiceStatusResponse {
  year: number;
  month: number;
  isTimeLogReady: boolean;
  isAlreadyGenerated: boolean;
  timeLogSheetUrl?: string | null;
  driveFileUrl?: string | null;
  invoice?: InvoicePreview;
}

/**
 * Invoice preview with calculated amounts
 */
export interface InvoicePreview {
  invoiceNumber: string;
  invoiceDate: string;
  paymentDueBy: string;
  hourlyRate: number;
  managementHours: number;
  codingHours: number;
  baseAmountNet: number;
  managementNet: number;
  managementGross: number;
  codingNet: number;
  codingGross: number;
  additionalServicesNet?: number | null;
  totalNet: number;
  totalGross: number;
  purchaseNumber: string;
  holidayFund?: HolidayFundCalculation;
}

export interface HolidayFundCalculation {
  baselineGrossIncome: number;
  currentGrossIncome: number;
  grossIncomePercentage: number;
  estimatedBaselineNetIncome: number;
  estimatedCurrentNetIncome: number;
  estimatedFundActionAmount: number;
  fundActionPercentage: number;
}
