/**
 * Mortgage API Endpoints
 */

import { apiClient } from '../client';
import { mortgageCache, CACHE_KEYS } from './mortgageCache';
import type {
  MortgageListItem,
  CreateMortgageRequest,
  MortgageSchedule,
  SetInterestRatesRequest,
  AddOverpaymentRequest,
  RecordDisbursementRequest,
} from './models';

export const getMortgages = async (): Promise<MortgageListItem[]> => {
  const cached = mortgageCache.get<MortgageListItem[]>(CACHE_KEYS.mortgageList);
  if (cached) return cached;
  const data = await apiClient.get<MortgageListItem[]>('/mortgage');
  mortgageCache.set(CACHE_KEYS.mortgageList, data);
  return data;
};

export const createMortgage = async (request: CreateMortgageRequest): Promise<{ id: number }> => {
  const result = await apiClient.post<{ id: number }>('/mortgage', request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageList);
  return result;
};

export const getMortgageSchedule = async (id: number): Promise<MortgageSchedule> => {
  const key = CACHE_KEYS.mortgageSchedule(id);
  const cached = mortgageCache.get<MortgageSchedule>(key);
  if (cached) return cached;
  const data = await apiClient.get<MortgageSchedule>(`/mortgage/${id}/schedule`);
  mortgageCache.set(key, data);
  return data;
};

export const recordDisbursement = async (
  id: number,
  request: RecordDisbursementRequest
): Promise<void> => {
  await apiClient.post<void>(`/mortgage/${id}/disbursements`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
};

export const setInterestRates = async (
  id: number,
  request: SetInterestRatesRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/rate-changes`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
};

export const addOverpayment = async (
  id: number,
  request: AddOverpaymentRequest
): Promise<void> => {
  await apiClient.post<void>(`/mortgage/${id}/overpayments`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
};

export const removeLastOverpayment = async (id: number): Promise<void> => {
  await apiClient.delete<void>(`/mortgage/${id}/overpayments/last`);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
};
