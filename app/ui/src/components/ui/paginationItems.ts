const MAX_PAGES_WITHOUT_GAPS = 7;
const SIBLING_PAGES = 2;

export type PaginationItem = number | 'gap-start' | 'gap-end';

/** Page numbers to show around `currentPage`, with gaps (…) replacing skipped ranges. */
export function getPaginationItems(currentPage: number, totalPages: number): PaginationItem[] {
  if (totalPages <= MAX_PAGES_WITHOUT_GAPS) {
    return Array.from({ length: totalPages }, (_, index) => index + 1);
  }

  const items: PaginationItem[] = [];
  const start = Math.max(1, currentPage - SIBLING_PAGES);
  const end = Math.min(totalPages, currentPage + SIBLING_PAGES);

  if (start > 1) {
    items.push(1);
    if (start > 2) {
      items.push('gap-start');
    }
  }

  for (let page = start; page <= end; page += 1) {
    items.push(page);
  }

  if (end < totalPages) {
    if (end < totalPages - 1) {
      items.push('gap-end');
    }
    items.push(totalPages);
  }

  return items;
}
