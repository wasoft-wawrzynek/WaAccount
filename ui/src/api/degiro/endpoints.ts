/**
 * Degiro API Endpoints
 * Functions for Degiro-related operations
 */

import { apiClient } from '../client';
import type {
  Dividend,
  Fee,
  ImportDegiroCsvStatusResponse,
  ImportDegiroCsvRequest,
  SaleDetails,
  StartImportDegiroCsvResponse,
} from './models';

/**
 * Import Degiro transactions from CSV file
 */
export const startImportDegiroCsv = async (
  params: ImportDegiroCsvRequest
): Promise<StartImportDegiroCsvResponse> => {
  const formData = new FormData();
  formData.append('file', params.file);

  const response = await fetch(`${apiClient.baseUrl}/degiro/import`, {
    method: 'POST',
    credentials: 'include',
    body: formData,
  });

  const contentType = response.headers.get('content-type');
  const data = contentType?.includes('application/json')
    ? await response.json()
    : await response.text();

  if (!response.ok) {
    throw new Error(
      (typeof data === 'object' && data?.message) ||
        (typeof data === 'string' && data) ||
        `Failed to start Degiro CSV import: ${response.statusText}`
    );
  }

  return data as StartImportDegiroCsvResponse;
};

/**
 * Get Degiro CSV import status by job id
 */
export const getImportDegiroCsvStatus = async (
  jobId: string
): Promise<ImportDegiroCsvStatusResponse> => {
  return apiClient.get<ImportDegiroCsvStatusResponse>(`/degiro/import/${jobId}`);
};

/**
 * Get Degiro sales details for current user
 */
export const getDegiroSales = async (): Promise<SaleDetails[]> => {
  return apiClient.get<SaleDetails[]>('/degiro/sales');
};

/**
 * Get Degiro dividend history for current user
 */
export const getDegiroDividends = async (): Promise<Dividend[]> => {
  return apiClient.get<Dividend[]>('/degiro/dividends');
};

/**
 * Get Degiro fee history for current user
 */
export const getDegiroFees = async (): Promise<Fee[]> => {
  return apiClient.get<Fee[]>('/degiro/fees');
};