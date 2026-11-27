import { useLocation, useNavigate } from 'react-router-dom';
import type { WorkspaceMode } from '../../components/WorkspaceModeSwitch';

const BASE_PATH = '/investments';

export const ANALYSIS_TABS = ['overview', 'external-flows', 'diversification'] as const;
export type AnalysisTab = (typeof ANALYSIS_TABS)[number];
export const DEFAULT_ANALYSIS_TAB: AnalysisTab = 'overview';

export function isAnalysisTab(value: string | undefined): value is AnalysisTab {
  return ANALYSIS_TABS.includes(value as AnalysisTab);
}

export const investmentsPaths = {
  analysis: (tab: AnalysisTab = DEFAULT_ANALYSIS_TAB) => `${BASE_PATH}/analysis/${tab}`,
  edit: () => `${BASE_PATH}/edit`,
  list: (mode: WorkspaceMode) => (mode === 'analysis' ? investmentsPaths.analysis() : investmentsPaths.edit()),
  accountDetails: (mode: WorkspaceMode, accountId: number) => `${BASE_PATH}/${mode}/accounts/${accountId}`,
  loanDetails: (mode: WorkspaceMode, loanId: number) => `${BASE_PATH}/${mode}/loans/${loanId}`,
};

export function getModeFromPath(pathname: string): WorkspaceMode {
  return pathname.startsWith(investmentsPaths.edit()) ? 'edit' : 'analysis';
}

const DETAILS_PATH_PATTERN = /^\/investments\/(?:analysis|edit)\/((?:accounts|loans)\/\d+)/;

/** Keeps the user on the same account/loan when switching mode; otherwise opens the mode's list. */
export function switchModePath(pathname: string, nextMode: WorkspaceMode): string {
  const detailsSegment = pathname.match(DETAILS_PATH_PATTERN)?.[1];
  return detailsSegment ? `${BASE_PATH}/${nextMode}/${detailsSegment}` : investmentsPaths.list(nextMode);
}

/** Router state set by links that open a details view from a list. */
export const OPENED_FROM_LIST_STATE = { openedFromList: true } as const;

/**
 * Returns to the list the details view was opened from (keeping e.g. the analysis tab),
 * or replaces the details entry with `fallbackPath` when the view was opened directly
 * (deep link, mode switch), so browser back does not return to the details.
 *
 * Mode and tab switches replace the current entry too, so opening details is the only
 * navigation that adds a history step.
 */
export function useBackToList(fallbackPath: string) {
  const navigate = useNavigate();
  const location = useLocation();
  const openedFromList = (location.state as typeof OPENED_FROM_LIST_STATE | null)?.openedFromList === true;

  return () => {
    if (openedFromList) {
      navigate(-1);
    } else {
      navigate(fallbackPath, { replace: true });
    }
  };
}
