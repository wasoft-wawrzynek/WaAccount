/**
 * Mortgage API Endpoints
 */

import { apiClient } from '../client';
import { mortgageCache, CACHE_KEYS } from './mortgageCache';
import type {
  MortgageListItem,
  CreateMortgageRequest,
  RateChangesResult,
  Overpayment,
  Disbursement,
  MortgageTimeline,
  MortgageStats,
  SetInterestRatesRequest,
  AddOverpaymentRequest,
  UpdateOverpaymentRequest,
  SetDisbursementDateRequest,
  MortgageScenario,
  CreateScenarioRequest,
  UpdateScenarioRequest,
  ComparisonTimeline,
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

export const getDisbursements = async (id: number): Promise<Disbursement[]> => {
  const key = CACHE_KEYS.disbursements(id);
  const cached = mortgageCache.get<Disbursement[]>(key);
  if (cached) return cached;
  const data = await apiClient.get<Disbursement[]>(`/mortgage/${id}/disbursements`);
  mortgageCache.set(key, data);
  return data;
};

export const getOverpayments = async (id: number): Promise<Overpayment[]> => {
  const key = CACHE_KEYS.overpayments(id);
  const cached = mortgageCache.get<Overpayment[]>(key);
  if (cached) return cached;
  const data = await apiClient.get<Overpayment[]>(`/mortgage/${id}/overpayments`);
  mortgageCache.set(key, data);
  return data;
};

export const getRateChanges = async (id: number): Promise<RateChangesResult> => {
  const key = CACHE_KEYS.rateChanges(id);
  const cached = mortgageCache.get<RateChangesResult>(key);
  if (cached) return cached;
  const data = await apiClient.get<RateChangesResult>(`/mortgage/${id}/rate-changes`);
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

export const getMortgageStats = async (id: number): Promise<MortgageStats> => {
  const key = CACHE_KEYS.mortgageStats(id);
  const cached = mortgageCache.get<MortgageStats>(key);
  if (cached) return cached;
  const data = await apiClient.get<MortgageStats>(`/mortgage/${id}/stats`);
  mortgageCache.set(key, data);
  return data;
};

export const setInterestRates = async (
  id: number,
  request: SetInterestRatesRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/rate-changes`, request);
  mortgageCache.invalidate(CACHE_KEYS.rateChanges(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageStats(id));
  // Invalidate all cached comparisons since rate changes affect all schedules
  mortgageCache.invalidatePrefix(`mortgage:comparison:${id}:`);
};

export const addOverpayment = async (
  id: number,
  request: AddOverpaymentRequest
): Promise<void> => {
  await apiClient.post<void>(`/mortgage/${id}/overpayments`, request);
  mortgageCache.invalidate(CACHE_KEYS.overpayments(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageStats(id));
  // Overpayments are only added to main, but scenario comparisons need to reflect new main schedule
  mortgageCache.invalidatePrefix(`mortgage:comparison:${id}:`);
};

export const updateOverpayment = async (
  id: number,
  overpaymentId: number,
  request: UpdateOverpaymentRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/overpayments/${overpaymentId}`, request);
  mortgageCache.invalidate(CACHE_KEYS.overpayments(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageStats(id));
  mortgageCache.invalidatePrefix(`mortgage:comparison:${id}:`);
};

export const deleteOverpayment = async (id: number, overpaymentId: number): Promise<void> => {
  await apiClient.delete<void>(`/mortgage/${id}/overpayments/${overpaymentId}`);
  mortgageCache.invalidate(CACHE_KEYS.overpayments(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageStats(id));
  mortgageCache.invalidatePrefix(`mortgage:comparison:${id}:`);
};

export const setDisbursementDate = async (
  id: number,
  disbursementId: number,
  request: SetDisbursementDateRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/disbursements/${disbursementId}`, request);
  mortgageCache.invalidate(CACHE_KEYS.disbursements(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageStats(id));
};


export const getScenarios = async (id: number): Promise<MortgageScenario[]> => {
  const key = CACHE_KEYS.scenarios(id);
  const cached = mortgageCache.get<MortgageScenario[]>(key);
  if (cached) return cached;
  const data = await apiClient.get<MortgageScenario[]>(`/mortgage/${id}/scenarios`);
  mortgageCache.set(key, data);
  return data;
};

export const createScenario = async (
  id: number,
  request: CreateScenarioRequest
): Promise<{ id: number }> => {
  const result = await apiClient.post<{ id: number }>(`/mortgage/${id}/scenarios`, request);
  mortgageCache.invalidate(CACHE_KEYS.scenarios(id));
  return result;
};

export const updateScenario = async (
  id: number,
  scenarioId: number,
  request: UpdateScenarioRequest
): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/scenarios/${scenarioId}`, request);
  mortgageCache.invalidate(CACHE_KEYS.scenarios(id));
  mortgageCache.invalidate(CACHE_KEYS.comparison(id, scenarioId));
};

export const deleteScenario = async (id: number, scenarioId: number): Promise<void> => {
  await apiClient.delete<void>(`/mortgage/${id}/scenarios/${scenarioId}`);
  mortgageCache.invalidate(CACHE_KEYS.scenarios(id));
  mortgageCache.invalidate(CACHE_KEYS.comparison(id, scenarioId));
};

export const getComparisonTimeline = async (
  id: number,
  scenarioId: number
): Promise<ComparisonTimeline> => {
  const key = CACHE_KEYS.comparison(id, scenarioId);
  const cached = mortgageCache.get<ComparisonTimeline>(key);
  if (cached) return cached;
  const data = await apiClient.get<ComparisonTimeline>(`/mortgage/${id}/comparison/${scenarioId}`);
  mortgageCache.set(key, data);
  return data;
};
