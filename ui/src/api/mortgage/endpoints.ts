/**
 * Mortgage API Endpoints
 */

import { apiClient } from '../client';
import { mortgageCache, CACHE_KEYS } from './mortgageCache';
import type {
  MortgageListItem,
  CreateMortgageRequest,
  MortgageSchedule,
  MortgageTimeline,
  SetInterestRatesRequest,
  AddOverpaymentRequest,
  UpdateOverpaymentRequest,
  SetDisbursementDateRequest,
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

export const getMortgageTimeline = async (id: number): Promise<MortgageTimeline> => {
  const key = CACHE_KEYS.mortgageTimeline(id);
  const cached = mortgageCache.get<MortgageTimeline>(key);
  if (cached) return cached;
  const data = await apiClient.get<MortgageTimeline>(`/mortgage/${id}/timeline`);
  mortgageCache.set(key, data);
  return data;
};

export const setInterestRates = async (
  id: number,
  request: SetInterestRatesRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/rate-changes`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
};

export const addOverpayment = async (
  id: number,
  request: AddOverpaymentRequest
): Promise<void> => {
  await apiClient.post<void>(`/mortgage/${id}/overpayments`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
};

export const updateOverpayment = async (
  id: number,
  overpaymentId: number,
  request: UpdateOverpaymentRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/overpayments/${overpaymentId}`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
};

export const deleteOverpayment = async (id: number, overpaymentId: number): Promise<void> => {
  await apiClient.delete<void>(`/mortgage/${id}/overpayments/${overpaymentId}`);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
};

export const setDisbursementDate = async (
  id: number,
  disbursementId: number,
  request: SetDisbursementDateRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/disbursements/${disbursementId}`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSchedule(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
};

