/**
 * API Models and Types
 * Centralized location for all API request/response interfaces
 */

/**
 * Invoice Processing Request
 */
export interface ProcessInvoiceRequest {
  month: number;
  year: number;
}

/**
 * Invoice Processing Response
 */
export interface ProcessInvoiceResponse {
  success: boolean;
  message?: string;
  data?: any;
  [key: string]: any;
}

/**
 * API Error Response
 */
export interface ApiError {
  message: string;
  status?: number;
  details?: any;
}
