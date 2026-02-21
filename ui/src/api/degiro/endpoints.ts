/**
 * Degiro API Endpoints
 * Functions for Degiro-related operations
 */

import { apiClient } from '../client';
import type {
  Dividend,
  Fee,
  ImportDegiroCsvRequest,
  ImportDegiroCsvResponse,
  SaleDetails,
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