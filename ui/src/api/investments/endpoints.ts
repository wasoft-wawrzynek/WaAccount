import { apiClient } from '../client';
import type {
  AccountDto,
  AccountAccessDto,
  CreateAccountRequest,
  UpdateAccountRequest,
  GrantAccountAccessRequest,
  ReorderAccountsRequest,
  TransactionDto,
  ExternalTransactionDto,
  RecordExternalDepositRequest,
  RecordExternalWithdrawalRequest,
  RecordInternalTransferRequest,
  RecordInterestCreditRequest,
  RecordPortfolioSnapshotRequest,
  PortfolioSummaryDto,
  DiversificationDto,
  ProfitabilityDto,
  SelfLoanDto,
  SelfLoanDetailDto,
  CreateSelfLoanRequest,
  UpdateSelfLoanRequest,
  RecordLoanRepaymentRequest,
  RecordLoanWithdrawalRequest,
} from './models';

export const getAccounts = (): Promise<AccountDto[]> =>
  apiClient.get<AccountDto[]>('/investments/accounts');

export const createAccount = (request: CreateAccountRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>('/investments/accounts', request);

export const updateAccount = (id: number, request: UpdateAccountRequest): Promise<void> =>
  apiClient.put<void>(`/investments/accounts/${id}`, request);

export const deactivateAccount = (id: number): Promise<void> =>
  apiClient.delete<void>(`/investments/accounts/${id}`);

export const reorderAccounts = (request: ReorderAccountsRequest): Promise<void> =>
  apiClient.put<void>('/investments/accounts/reorder', request);

export const getAccountAccess = (id: number): Promise<AccountAccessDto[]> =>
  apiClient.get<AccountAccessDto[]>(`/investments/accounts/${id}/access`);

export const grantAccountAccess = (id: number, request: GrantAccountAccessRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>(`/investments/accounts/${id}/access`, request);

export const revokeAccountAccess = (accountId: number, accessId: number): Promise<void> =>
  apiClient.delete<void>(`/investments/accounts/${accountId}/access/${accessId}`);

export const getAccountTransactions = (id: number): Promise<TransactionDto[]> =>
  apiClient.get<TransactionDto[]>(`/investments/accounts/${id}/transactions`);

export const recordDeposit = (request: RecordExternalDepositRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>('/investments/deposit', request);

export const recordWithdrawal = (request: RecordExternalWithdrawalRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>('/investments/withdrawal', request);

export const recordTransfer = (request: RecordInternalTransferRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>('/investments/transfer', request);

export const recordInterest = (id: number, request: RecordInterestCreditRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>(`/investments/accounts/${id}/interest`, request);

export const recordSnapshot = (id: number, request: RecordPortfolioSnapshotRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>(`/investments/accounts/${id}/snapshot`, request);

export const getPortfolioSummary = (): Promise<PortfolioSummaryDto> =>
  apiClient.get<PortfolioSummaryDto>('/investments/summary');

export const getDiversification = (): Promise<DiversificationDto> =>
  apiClient.get<DiversificationDto>('/investments/diversification');

export const getProfitability = (): Promise<ProfitabilityDto> =>
  apiClient.get<ProfitabilityDto>('/investments/profitability');

export const getHistory = (): Promise<ExternalTransactionDto[]> =>
  apiClient.get<ExternalTransactionDto[]>('/investments/history');

export const getLoans = (): Promise<SelfLoanDto[]> =>
  apiClient.get<SelfLoanDto[]>('/investments/loans');

export const getLoanDetail = (id: number): Promise<SelfLoanDetailDto> =>
  apiClient.get<SelfLoanDetailDto>(`/investments/loans/${id}`);

export const createLoan = (request: CreateSelfLoanRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>('/investments/loans', request);

export const updateLoan = (id: number, request: UpdateSelfLoanRequest): Promise<void> =>
  apiClient.put<void>(`/investments/loans/${id}`, request);

export const recordLoanRepayment = (request: RecordLoanRepaymentRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>('/investments/loan-repayment', request);

export const recordLoanWithdrawal = (request: RecordLoanWithdrawalRequest): Promise<{ id: number }> =>
  apiClient.post<{ id: number }>('/investments/loan-withdrawal', request);

export const capitaliseLoanInterest = (id: number): Promise<{ interest: number }> =>
  apiClient.post<{ interest: number }>(`/investments/loans/${id}/capitalise-interest`);
