/**
 * Invoice API Endpoints
 * Functions for invoice-related operations
 */

import { apiClient } from '../client';
import type {
  DownloadInvoiceRequest,
  ProcessInvoiceRequest,
  ProcessInvoiceResponse,
} from './models';

/**
 * Download invoice PDF for given month and year
 */
export const downloadInvoice = async (
  params: DownloadInvoiceRequest
): Promise<Blob> => {
  const response = await fetch(`${apiClient['baseUrl']}/invoices/download`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(params),
  });

  if (!response.ok) {
    throw new Error(`Failed to download invoice: ${response.statusText}`);
  }

  return response.blob();
};

/**
 * Process invoice for given month and year
 */
export const processInvoice = async (
  params: ProcessInvoiceRequest
): Promise<ProcessInvoiceResponse> => {
  return apiClient.post<ProcessInvoiceResponse>('/invoices/process', params);
};
