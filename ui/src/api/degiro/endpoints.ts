/**
 * Degiro API Endpoints
 * Functions for Degiro-related operations
 */

import { apiClient } from '../client';
import type {
  ImportDegiroCsvRequest,
  ImportDegiroCsvResponse,
  SaleDetailsResponse,
} from './models';

/**
 * Import Degiro transactions from CSV file
 */
export const importDegiroCsv = async (
  params: ImportDegiroCsvRequest
): Promise<ImportDegiroCsvResponse> => {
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
        `Failed to import Degiro CSV: ${response.statusText}`
    );
  }

  return data as ImportDegiroCsvResponse;
};

/**
 * Get Degiro sales details for current user
 */
export const getDegiroSales = async (): Promise<SaleDetailsResponse[]> => {
  return apiClient.get<SaleDetailsResponse[]>('/degiro/sales');
};