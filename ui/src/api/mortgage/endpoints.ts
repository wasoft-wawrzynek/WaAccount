/**
 * Mortgage API Endpoints
 */

import { apiClient } from '../client';
import type {
  MortgageListItem,
  CreateMortgageRequest,
  MortgageScheduleDto,
  AddInterestRateChangeRequest,
  AddOverpaymentRequest,
} from './models';

export const getMortgages = async (): Promise<MortgageListItem[]> => {
  return apiClient.get<MortgageListItem[]>('/mortgage');
};

export const createMortgage = async (request: CreateMortgageRequest): Promise<{ id: number }> => {
  return apiClient.post<{ id: number }>('/mortgage', request);
};

export const getMortgageSchedule = async (id: number): Promise<MortgageScheduleDto> => {
  return apiClient.get<MortgageScheduleDto>(`/mortgage/${id}/schedule`);
};

export const addInterestRateChange = async (
  id: number,
  request: AddInterestRateChangeRequest
): Promise<void> => {
  return apiClient.post<void>(`/mortgage/${id}/rate-changes`, request);
};

export const addOverpayment = async (
  id: number,
  request: AddOverpaymentRequest
): Promise<void> => {
  return apiClient.post<void>(`/mortgage/${id}/overpayments`, request);
};
