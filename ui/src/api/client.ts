/**
 * API Client for Azure Functions
 */

import type { ApiError } from './index';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

/**
 * Extracts a readable message from an error response body: a plain string,
 * a validation result (`{ errors: string[] }`) or an object with a `message`.
 */
function getErrorMessage(data: unknown): string | undefined {
  if (typeof data === 'string') {
    return data.trim() || undefined;
  }

  if (data && typeof data === 'object') {
    const { errors, message } = data as { errors?: unknown; message?: unknown };
    if (Array.isArray(errors) && errors.length > 0) {
      return errors.join(' ');
    }

    if (typeof message === 'string' && message) {
      return message;
    }
  }

  return undefined;
}

export class ApiClient {
  baseUrl: string;

  constructor(baseUrl: string = API_BASE_URL) {
    this.baseUrl = baseUrl.endsWith('/') ? baseUrl.slice(0, -1) : baseUrl;
  }

  /**
   * Makes a request to the API
   */
  private async request<T>(
    endpoint: string,
    options: RequestInit = {}
  ): Promise<T> {
    const url = `${this.baseUrl}${endpoint}`;
    
    const config: RequestInit = {
      ...options,
      credentials: 'include',
      headers: {
        'Content-Type': 'application/json',
        ...options.headers,
      },
    };

    try {
      const response = await fetch(url, config);
      
      // Try to parse JSON response
      let data: unknown;
      const contentType = response.headers.get('content-type');
      if (contentType && contentType.includes('application/json')) {
        data = await response.json();
      } else {
        data = await response.text();
      }

      if (!response.ok) {
        throw {
          message: getErrorMessage(data) || `Request failed with status ${response.status}`,
          status: response.status,
          details: data,
        } as ApiError;
      }

      return data as T;
    } catch (error) {
      if ((error as ApiError).status) {
        throw error;
      }
      
      throw {
        message: error instanceof Error ? error.message : 'Network error occurred',
        details: error,
      } as ApiError;
    }
  }

  /**
   * GET request
   */
  async get<T>(endpoint: string, options?: RequestInit): Promise<T> {
    return this.request<T>(endpoint, { ...options, method: 'GET' });
  }

  /**
   * POST request
   */
  async post<T>(endpoint: string, data?: unknown, options?: RequestInit): Promise<T> {
    return this.request<T>(endpoint, {
      ...options,
      method: 'POST',
      body: data ? JSON.stringify(data) : undefined,
    });
  }

  /**
   * PUT request
   */
  async put<T>(endpoint: string, data?: unknown, options?: RequestInit): Promise<T> {
    return this.request<T>(endpoint, {
      ...options,
      method: 'PUT',
      body: data ? JSON.stringify(data) : undefined,
    });
  }

  /**
   * DELETE request
   */
  async delete<T>(endpoint: string, options?: RequestInit): Promise<T> {
    return this.request<T>(endpoint, { ...options, method: 'DELETE' });
  }
}

// Export singleton instance
export const apiClient = new ApiClient();

// Export base URL for reference
export { API_BASE_URL };
