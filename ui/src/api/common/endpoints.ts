/**
 * Investments API Endpoints
 * Functions for investment-related operations
 */

import { apiClient } from '../client';

/**
 * Health check endpoint
 */
export const ping = async (): Promise<string> => {
  return apiClient.get<string>('/ping');
};
