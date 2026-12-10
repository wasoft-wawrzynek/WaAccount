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
  OverpaymentStats,
  SetInterestRatesRequest,
  AddOverpaymentRequest,
  UpdateOverpaymentRequest,
  SetDisbursementDateRequest,
  ScenarioSummary,
  CreateScenarioRequest,
  UpdateScenarioRequest,
  ScenarioComparison,
  ProjectedScheduleRequest,
  ProjectedScheduleResult,
  AdminUserListItem,
  UserMortgageItem,
  PagedResult,
  MortgageSettings,
  UpdateMortgageSettingsRequest,
} from './models';

export const getMortgages = async (): Promise<MortgageListItem[]> => {
  const cached = mortgageCache.get<MortgageListItem[]>(CACHE_KEYS.mortgageList);
  if (cached) return cached;
  const data = await apiClient.get<MortgageListItem[]>('/mortgage');
  mortgageCache.set(CACHE_KEYS.mortgageList, data);
  return data;
};

export const createMortgage = async (request: CreateMortgageRequest): Promise<number> => {
  const result = await apiClient.post<number>('/mortgage', request);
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
};

export const addOverpayment = async (
  id: number,
  request: AddOverpaymentRequest
): Promise<void> => {
  await apiClient.post<void>(`/mortgage/${id}/overpayments`, request);
  mortgageCache.invalidate(CACHE_KEYS.overpayments(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageStats(id));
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
};

export const deleteOverpayment = async (id: number, overpaymentId: number): Promise<void> => {
  await apiClient.delete<void>(`/mortgage/${id}/overpayments/${overpaymentId}`);
  mortgageCache.invalidate(CACHE_KEYS.overpayments(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageTimeline(id));
  mortgageCache.invalidate(CACHE_KEYS.mortgageStats(id));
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

export const getScenarios = async (id: number): Promise<ScenarioSummary[]> => {
  const key = CACHE_KEYS.scenarios(id);
  const cached = mortgageCache.get<ScenarioSummary[]>(key);
  if (cached) return cached;
  const data = await apiClient.get<ScenarioSummary[]>(`/mortgage/${id}/scenarios`);
  mortgageCache.set(key, data);
  return data;
};

export const createScenario = async (id: number, request: CreateScenarioRequest): Promise<number> => {
  const result = await apiClient.post<number>(`/mortgage/${id}/scenarios`, request);
  mortgageCache.invalidate(CACHE_KEYS.scenarios(id));
  return result;
};

export const updateScenario = async (id: number, scenarioId: number, request: UpdateScenarioRequest): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/scenarios/${scenarioId}`, request);
  mortgageCache.invalidate(CACHE_KEYS.scenarios(id));
  mortgageCache.invalidate(CACHE_KEYS.scenarioComparison(id, scenarioId));
};

export const deleteScenario = async (id: number, scenarioId: number): Promise<void> => {
  await apiClient.delete<void>(`/mortgage/${id}/scenarios/${scenarioId}`);
  mortgageCache.invalidate(CACHE_KEYS.scenarios(id));
  mortgageCache.invalidate(CACHE_KEYS.scenarioComparison(id, scenarioId));
};

export const getScenarioComparison = async (id: number, scenarioId: number): Promise<ScenarioComparison> => {
  const key = CACHE_KEYS.scenarioComparison(id, scenarioId);
  const cached = mortgageCache.get<ScenarioComparison>(key);
  if (cached) return cached;
  const data = await apiClient.get<ScenarioComparison>(`/mortgage/${id}/scenarios/${scenarioId}/comparison`);
  mortgageCache.set(key, data);
  return data;
};

export const getOverpaymentStats = async (id: number): Promise<OverpaymentStats> => {
  return apiClient.get<OverpaymentStats>(`/mortgage/${id}/overpayment-stats`);
};

export const getProjectedSchedule = async (id: number, request: ProjectedScheduleRequest): Promise<ProjectedScheduleResult> => {
  return apiClient.post<ProjectedScheduleResult>(`/mortgage/${id}/projected-schedule`, request);
};

// Admin endpoints

export const getAdminUsers = async (filter: string, skip: number, take: number): Promise<PagedResult<AdminUserListItem>> => {
  const params = new URLSearchParams({ skip: String(skip), take: String(take) });
  if (filter) params.set('filter', filter);
  return apiClient.get<PagedResult<AdminUserListItem>>(`/mortgage/admin/users?${params}`);
};

export const getAdminUser = async (userId: string): Promise<AdminUserListItem> => {
  return apiClient.get<AdminUserListItem>(`/mortgage/admin/users/${encodeURIComponent(userId)}`);
};

export const getUserMortgages = async (userId: string, filter?: string): Promise<UserMortgageItem[]> => {
  const params = new URLSearchParams();
  if (filter) params.set('filter', filter);
  return apiClient.get<UserMortgageItem[]>(`/mortgage/admin/users/${encodeURIComponent(userId)}/mortgages?${params}`);
};

export const assignMortgageToUser = async (userId: string, mortgageId: number): Promise<void> => {
  await apiClient.post<void>(`/mortgage/admin/users/${encodeURIComponent(userId)}/mortgages/${mortgageId}`, {});
};

export const unassignMortgageFromUser = async (userId: string, mortgageId: number): Promise<void> => {
  await apiClient.delete<void>(`/mortgage/admin/users/${encodeURIComponent(userId)}/mortgages/${mortgageId}`);
};

export const getMortgageSettings = async (id: number): Promise<MortgageSettings> => {
  const key = CACHE_KEYS.mortgageSettings(id);
  const cached = mortgageCache.get<MortgageSettings>(key);
  if (cached) return cached;
  const data = await apiClient.get<MortgageSettings>(`/mortgage/${id}/settings`);
  mortgageCache.set(key, data);
  return data;
};

export const updateMortgageSettings = async (id: number, request: UpdateMortgageSettingsRequest): Promise<void> => {
  await apiClient.put<void>(`/mortgage/${id}/settings`, request);
  mortgageCache.invalidate(CACHE_KEYS.mortgageSettings(id));
};