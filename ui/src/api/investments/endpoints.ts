/**
 * Investments API Endpoints
 * Functions for investment-related operations
 */

import { apiClient } from '../client';
import type { ImportResult } from './models';

/**
 * Health check endpoint
 */
export const ping = async (): Promise<string> => {
  return apiClient.get<string>('/ping');
};

/**
 * Import Degiro account CSV file
 */
export const importDegiroAccount = async (file: File): Promise<ImportResult> => {
  const formData = new FormData();
  formData.append('file', file);

  const baseUrl = (apiClient as any).baseUrl;
  const response = await fetch(`${baseUrl}/investments/degiro/import`, {
    method: 'POST',
    body: formData,
  });

  if (!response.ok) {
    const errorData = await response.json();
    throw new Error(errorData.message || 'Failed to import account');
  }

  return response.json();
};

/**
 * Generate dividend report for given year
 */
export const getDividendReport = async (year: number): Promise<Blob> => {
  const baseUrl = (apiClient as any).baseUrl;
  const response = await fetch(`${baseUrl}/investments/reports/dividends/${year}`, {
    method: 'GET',
  });

  if (!response.ok) {
    throw new Error(`Failed to generate dividend report: ${response.statusText}`);
  }

  return response.blob();
};

/**
 * Generate fees report for given year
 */
export const getFeesReport = async (year: number): Promise<Blob> => {
  const baseUrl = (apiClient as any).baseUrl;
  const response = await fetch(`${baseUrl}/investments/reports/fees/${year}`, {
    method: 'GET',
  });

  if (!response.ok) {
    throw new Error(`Failed to generate fees report: ${response.statusText}`);
  }

  return response.blob();
};

/**
 * Generate sales report for given year
 */
export const getSalesReport = async (year: number): Promise<Blob> => {
  const baseUrl = (apiClient as any).baseUrl;
  const response = await fetch(`${baseUrl}/investments/reports/sales/${year}`, {
    method: 'GET',
  });

  if (!response.ok) {
    throw new Error(`Failed to generate sales report: ${response.statusText}`);
  }

  return response.blob();
};

/**
 * Generate year report for given year (Excel format)
 */
export const getYearReport = async (year: number): Promise<Blob> => {
  const baseUrl = (apiClient as any).baseUrl;
  const response = await fetch(`${baseUrl}/investments/reports/year/${year}`, {
    method: 'GET',
  });

  if (!response.ok) {
    throw new Error(`Failed to generate year report: ${response.statusText}`);
  }

  return response.blob();
};
