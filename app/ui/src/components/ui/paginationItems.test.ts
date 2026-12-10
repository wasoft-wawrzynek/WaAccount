import { describe, expect, it } from 'vitest';
import { getPaginationItems } from './paginationItems';

describe('getPaginationItems', () => {
  it('lists every page when there are few', () => {
    expect(getPaginationItems(1, 1)).toEqual([1]);
    expect(getPaginationItems(4, 7)).toEqual([1, 2, 3, 4, 5, 6, 7]);
  });

  it('shows a gap only after the current pages near the start', () => {
    expect(getPaginationItems(1, 20)).toEqual([1, 2, 3, 'gap-end', 20]);
    expect(getPaginationItems(4, 20)).toEqual([1, 2, 3, 4, 5, 6, 'gap-end', 20]);
  });

  it('shows gaps on both sides in the middle', () => {
    expect(getPaginationItems(10, 20)).toEqual([1, 'gap-start', 8, 9, 10, 11, 12, 'gap-end', 20]);
  });

  it('shows a gap only before the current pages near the end', () => {
    expect(getPaginationItems(20, 20)).toEqual([1, 'gap-start', 18, 19, 20]);
  });

  it('joins the first/last page directly when it is adjacent to the current pages', () => {
    expect(getPaginationItems(4, 9)).toEqual([1, 2, 3, 4, 5, 6, 'gap-end', 9]);
    expect(getPaginationItems(6, 9)).toEqual([1, 'gap-start', 4, 5, 6, 7, 8, 9]);
  });
});
