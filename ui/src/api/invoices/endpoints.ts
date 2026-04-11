/**
 * Invoice API Endpoints
 * Functions for invoice-related operations
 */

import { apiClient } from '../client';
import type {
  DownloadInvoiceRequest,
  InvoiceStatusResponse,
  ProcessInvoiceRequest,
  ProcessInvoiceResponse,
} from './models';

/**
 * Get invoice status and preview for given month and year
 */
export const getInvoiceStatus = async (
  year: number,
  month: number
): Promise<InvoiceStatusResponse> => {
  return apiClient.get<InvoiceStatusResponse>(`/invoices/status/${year}/${month}`);
};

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
