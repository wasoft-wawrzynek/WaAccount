/**
 * Invoice API endpoints
 */

import { apiClient } from './client';
import type { ProcessInvoiceRequest, ProcessInvoiceResponse } from './models';

/**
 * Process invoice for given month and year
 */
export const processInvoice = async (
  params: ProcessInvoiceRequest
): Promise<ProcessInvoiceResponse> => {
  return apiClient.post<ProcessInvoiceResponse>('/invoices/process', params);
};
