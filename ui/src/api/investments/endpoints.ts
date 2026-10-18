import { apiClient } from '../client';
import { investmentsCache, CACHE_KEYS } from './investmentsCache';
import type {
  InvestmentsSummary,
  OperationItem,
  LoanItem,
  LoanDetails,
  CreateLoanRequest,
  UpdateLoanRequest,
  CreateOperationRequest,
  UpdateOperationRequest,
} from './models';

export const getInvestmentsSummary = async (): Promise<InvestmentsSummary> => {
  const cached = investmentsCache.get<InvestmentsSummary>(CACHE_KEYS.summary);
  if (cached) return cached;

  const data = await apiClient.get<InvestmentsSummary>('/investments/summary');
  investmentsCache.set(CACHE_KEYS.summary, data);
  return data;
};

export const getInvestmentsHistory = async (): Promise<OperationItem[]> => {
  const cached = investmentsCache.get<OperationItem[]>(CACHE_KEYS.history);
  if (cached) return cached;

  const data = await apiClient.get<OperationItem[]>('/investments/history');
  investmentsCache.set(CACHE_KEYS.history, data);
  return data;
};

export const getInvestmentsLoans = async (): Promise<LoanItem[]> => {
  const cached = investmentsCache.get<LoanItem[]>(CACHE_KEYS.loans);
  if (cached) return cached;

  const data = await apiClient.get<LoanItem[]>('/investments/loans');
  investmentsCache.set(CACHE_KEYS.loans, data);
  return data;
};

export const getInvestmentsLoanDetails = async (loanId: number): Promise<LoanDetails> => {
  const key = CACHE_KEYS.loanDetails(loanId);
  const cached = investmentsCache.get<LoanDetails>(key);
  if (cached) return cached;

  const data = await apiClient.get<LoanDetails>(`/investments/loans/${loanId}`);
  investmentsCache.set(key, data);
  return data;
};

export const createInvestmentsLoan = async (request: CreateLoanRequest): Promise<number> => {
  const id = await apiClient.post<number>('/investments/loans', request);
  investmentsCache.invalidate(CACHE_KEYS.loans);
  investmentsCache.invalidate(CACHE_KEYS.summary);
  return id;
};

export const updateInvestmentsLoan = async (loanId: number, request: UpdateLoanRequest): Promise<void> => {
  await apiClient.put<void>(`/investments/loans/${loanId}`, request);
  investmentsCache.invalidate(CACHE_KEYS.loans);
  investmentsCache.invalidate(CACHE_KEYS.summary);
  investmentsCache.invalidate(CACHE_KEYS.loanDetails(loanId));
};

export const deleteInvestmentsLoan = async (loanId: number): Promise<void> => {
  await apiClient.delete<void>(`/investments/loans/${loanId}`);
  investmentsCache.invalidate(CACHE_KEYS.loans);
  investmentsCache.invalidate(CACHE_KEYS.summary);
  investmentsCache.invalidate(CACHE_KEYS.history);
  investmentsCache.invalidate(CACHE_KEYS.loanDetails(loanId));
};

export const createInvestmentOperation = async (request: CreateOperationRequest): Promise<number> => {
  const id = await apiClient.post<number>('/investments/operations', request);
  investmentsCache.invalidateAll();
  return id;
};

export const updateInvestmentOperation = async (operationId: number, request: UpdateOperationRequest): Promise<void> => {
  await apiClient.put<void>(`/investments/operations/${operationId}`, request);
  investmentsCache.invalidateAll();
};

export const deleteInvestmentOperation = async (operationId: number): Promise<void> => {
  await apiClient.delete<void>(`/investments/operations/${operationId}`);
  investmentsCache.invalidateAll();
};
