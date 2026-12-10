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
  HolidayFundCalculation,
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

const holidayFundPromiseCache: Record<string, Promise<HolidayFundCalculation | null> | undefined> = {};

/**
 * Get holiday fund status for given month and year
 */
export const getHolidayFundStatus = async (
  year: number,
  month: number
): Promise<HolidayFundCalculation | null> => {
  const cacheKey = `${year}-${month}`;
  
  const cachedPromise = holidayFundPromiseCache[cacheKey];
  if (cachedPromise) {
    return cachedPromise;
  }

  const promise = (async () => {
    try {
      // A 204 / empty body comes back from the client as an empty string.
      const result = await apiClient.get<HolidayFundCalculation | ''>(`/invoices/holiday-fund/${year}/${month}`);
      if (!result) {
        return null;
      }
      return result;
    } catch (err) {
      const error = err as { status?: number; response?: { status?: number } } | undefined;
      if (error?.response?.status === 204 || error?.status === 204) {
        return null;
      }
      throw err;
    } finally {
      // Clear cache shortly after resolving to allow future refetches
      setTimeout(() => {
        delete holidayFundPromiseCache[cacheKey];
      }, 2000);
    }
  })();
  
  holidayFundPromiseCache[cacheKey] = promise;
  return promise;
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
