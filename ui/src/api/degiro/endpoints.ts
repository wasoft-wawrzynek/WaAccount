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
  PitYearSummary,
  SaleDetails,
  StartImportDegiroCsvResponse,
  YearExportResult,
} from './models';

const parseContentDispositionFileName = (contentDisposition: string): string | null => {
  if (!contentDisposition) {
    return null;
  }

  const filenameStarMatch = contentDisposition.match(/filename\*\s*=\s*([^;]+)/i);
  if (filenameStarMatch?.[1]) {
    const rawValue = filenameStarMatch[1].trim();
    const encodedPart = rawValue.includes("''") ? rawValue.split("''").slice(1).join("''") : rawValue;
    const cleaned = encodedPart.replace(/^"|"$/g, '');

    try {
      return decodeURIComponent(cleaned);
    } catch {
      return cleaned;
    }
  }

  const filenameMatch = contentDisposition.match(/filename\s*=\s*([^;]+)/i);
  if (!filenameMatch?.[1]) {
    return null;
  }

  return filenameMatch[1].trim().replace(/^"|"$/g, '');
};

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

/**
 * Get Degiro yearly PIT summaries for current user
 */
export const getDegiroPitYearSummaries = async (): Promise<PitYearSummary[]> => {
  return apiClient.get<PitYearSummary[]>('/degiro/reports/pit');
};

/**
 * Export Degiro yearly summary to Google Sheets
 */
export const exportDegiroYearSummaryGoogle = async (
  year: number
): Promise<YearExportResult> => {
  return apiClient.post<YearExportResult>(`/degiro/export/${year}`);
};

/**
 * Export Degiro yearly summary to Excel and trigger file download
 */
export const exportDegiroYearSummaryExcel = async (
  year: number
): Promise<{ fileName: string }> => {
  const response = await fetch(`${apiClient.baseUrl}/degiro/export/${year}/excel`, {
    method: 'POST',
    credentials: 'include',
  });

  if (!response.ok) {
    const contentType = response.headers.get('content-type');
    const data = contentType?.includes('application/json')
      ? await response.json()
      : await response.text();

    throw new Error(
      (typeof data === 'object' && data?.message) ||
        (typeof data === 'string' && data) ||
        `Failed to export Degiro Excel report: ${response.statusText}`
    );
  }

  const blob = await response.blob();
  const contentDisposition = response.headers.get('content-disposition') || '';
  const fileName = parseContentDispositionFileName(contentDisposition) || `Degiro_${year}.xlsx`;

  const url = window.URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.append(link);
  link.click();
  link.remove();
  window.URL.revokeObjectURL(url);

  return { fileName };
};