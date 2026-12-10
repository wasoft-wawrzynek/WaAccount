import '../../i18n';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { Pagination } from './Pagination';

describe('Pagination', () => {
  it('marks the current page and disables the previous arrow on the first page', () => {
    render(<Pagination currentPage={1} totalPages={3} onPageChange={() => {}} />);

    expect(screen.getByRole('button', { name: '1' })).toHaveAttribute('aria-current', 'page');
    expect(screen.getByRole('button', { name: '2' })).not.toHaveAttribute('aria-current');
    expect(screen.getAllByRole('button')[0]).toBeDisabled();
  });

  it('reports the clicked page and the next page', async () => {
    const onPageChange = vi.fn();
    render(<Pagination currentPage={2} totalPages={3} onPageChange={onPageChange} />);
    const buttons = screen.getAllByRole('button');

    await userEvent.click(screen.getByRole('button', { name: '3' }));
    await userEvent.click(buttons[buttons.length - 1]);

    expect(onPageChange.mock.calls).toEqual([[3], [3]]);
  });
});
