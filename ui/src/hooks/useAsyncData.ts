import { useCallback, useEffect, useRef, useState, type DependencyList } from 'react';
import type { ApiError } from '../api';

export interface AsyncData<T> {
  /** Last successfully loaded value; kept while reloading so views can stay on screen. */
  data: T | undefined;
  error: ApiError | null;
  loading: boolean;
  reload: () => Promise<void>;
}

interface AsyncState<T> {
  data: T | undefined;
  error: ApiError | null;
  loading: boolean;
}

/**
 * Runs `load` on mount and whenever `deps` change (like `useEffect`), tracking loading and error state.
 * Responses of superseded requests are ignored, so fast-changing deps (filters, paging) cannot race.
 */
export function useAsyncData<T>(load: () => Promise<T>, deps: DependencyList): AsyncData<T> {
  const [state, setState] = useState<AsyncState<T>>({ data: undefined, error: null, loading: true });
  const latestRequestId = useRef(0);

  // `deps` are the caller's dependencies of `load`; eslint checks them at the call site (see eslint.config.js).
  // eslint-disable-next-line react-hooks/exhaustive-deps
  const memoizedLoad = useCallback(load, deps);

  const reload = useCallback(async () => {
    const requestId = ++latestRequestId.current;
    setState((previous) => ({ ...previous, error: null, loading: true }));

    try {
      const data = await memoizedLoad();
      if (requestId === latestRequestId.current) {
        setState({ data, error: null, loading: false });
      }
    } catch (err) {
      if (requestId === latestRequestId.current) {
        setState((previous) => ({ ...previous, error: toApiError(err), loading: false }));
      }
    }
  }, [memoizedLoad]);

  useEffect(() => {
    reload();
  }, [reload]);

  return { ...state, reload };
}

/** The API client always throws an `ApiError` with a message; anything else (a bug in `load`) is normalized. */
function toApiError(err: unknown): ApiError {
  if (err instanceof Error) {
    return { message: err.message };
  }

  const apiError = err as Partial<ApiError> | null;
  return { ...apiError, message: apiError?.message || String(err) };
}
