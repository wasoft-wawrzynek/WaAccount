/**
 * Invoice API Models
 * Requests and responses for invoice operations
 */

/**
 * Invoice details for generation and processing
 */
export interface InvoiceDetails {
  baseAmountNet: number;
  additionalServicesNet?: number | null;
  managementPercentage: number;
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
