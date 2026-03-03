/**
 * Common API Endpoints
 * Functions for shared API operations
 */

import { apiClient } from '../client';

/**
 * Health check endpoint
 */
export const ping = async (): Promise<string> => {
  return apiClient.get<string>('/ping');
};
