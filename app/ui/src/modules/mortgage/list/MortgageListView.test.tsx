import '../../../i18n';
import { StrictMode } from 'react';
import { act, render } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getMortgages } from '../../../api/mortgage/endpoints';
import type { MortgageListItem } from '../../../api/mortgage/models';
import { AuthContext } from '../../../context/AuthContext';
import { MortgageListView } from './MortgageListView';

vi.mock('../../../api/mortgage/endpoints', () => ({ getMortgages: vi.fn() }));

const MORTGAGE: MortgageListItem = { id: 1, name: 'Test mortgage', totalInstallments: 360, totalLoanAmount: 100000, createdAt: '2026-01-01' };
const AUTH = { user: null, loading: false, hasRole: () => false, login: () => {}, logout: () => {} };

function renderList(onSelectMortgage: (mortgage: MortgageListItem) => void) {
  return render(
    <StrictMode>
      <AuthContext.Provider value={AUTH}>
        <MortgageListView onSelectMortgage={onSelectMortgage} onCreateNew={() => {}} onOpenAdmin={() => {}} autoSelect />
      </AuthContext.Provider>
    </StrictMode>,
  );
}

describe('MortgageListView auto-select', () => {
  let respond: () => void;

  beforeEach(() => {
    const response = new Promise<MortgageListItem[]>((resolve) => {
      respond = () => resolve([MORTGAGE]);
    });
    vi.mocked(getMortgages).mockReturnValue(response);
  });

  it('opens the only mortgage once', async () => {
    const onSelectMortgage = vi.fn();
    renderList(onSelectMortgage);

    await act(async () => respond());

    expect(onSelectMortgage.mock.calls).toEqual([[MORTGAGE]]);
  });

  it('ignores a response that arrives after the user left the module', async () => {
    const onSelectMortgage = vi.fn();
    const { unmount } = renderList(onSelectMortgage);

    unmount();
    await act(async () => respond());

    expect(onSelectMortgage).not.toHaveBeenCalled();
  });
});
