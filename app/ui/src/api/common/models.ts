/**
 * Common API Models and Types
 * Shared types across all API modules
 */

/**
 * API Error Response
 */
export interface ApiError {
  message: string;
  status?: number;
  details?: unknown;
}

/**
 * Generic API Response wrapper
 */
export interface ApiResponse<T> {
  success: boolean;
  message?: string;
  data?: T;
  [key: string]: unknown;
}
