import { IconChevronLeft, IconChevronRight } from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import { getPaginationItems } from './paginationItems';

const arrowButtonClass =
  'h-9 w-9 inline-flex items-center justify-center rounded-lg border border-dark-300/80 dark:border-dark-700 bg-white/70 dark:bg-dark-900/35 text-dark-700 dark:text-gray-300 disabled:opacity-50 disabled:cursor-not-allowed';
const pageButtonClass = 'h-9 min-w-9 px-2 rounded-lg border text-sm font-semibold transition-colors';
const activePageClass =
  'border-primary-600/60 dark:border-primary-500/60 bg-primary-500/15 dark:bg-primary-500/20 text-primary-700 dark:text-primary-300';
const inactivePageClass =
  'border-dark-300/80 dark:border-dark-700 bg-white/70 dark:bg-dark-900/35 text-dark-700 dark:text-gray-300 hover:border-primary-500/40';

interface PaginationProps {
  currentPage: number;
  totalPages: number;
  onPageChange: (page: number) => void;
}

export function Pagination({ currentPage, totalPages, onPageChange }: PaginationProps) {
  const { t } = useTranslation();

  return (
    <nav aria-label={t('common.pagination.label')} className="flex items-center gap-1.5 min-w-0 overflow-x-auto">
      <button
        type="button"
        onClick={() => onPageChange(currentPage - 1)}
        disabled={currentPage <= 1}
        aria-label={t('common.pagination.previous')}
        title={t('common.pagination.previous')}
        className={arrowButtonClass}
      >
        <IconChevronLeft className="w-4 h-4" aria-hidden="true" />
      </button>

      {getPaginationItems(currentPage, totalPages).map((item) => (
        typeof item === 'number' ? (
          <button
            key={item}
            type="button"
            onClick={() => onPageChange(item)}
            aria-current={item === currentPage ? 'page' : undefined}
            className={`${pageButtonClass} ${item === currentPage ? activePageClass : inactivePageClass}`}
          >
            {item}
          </button>
        ) : (
          <span key={item} className="px-2 text-dark-400 dark:text-dark-500" aria-hidden="true">…</span>
        )
      ))}

      <button
        type="button"
        onClick={() => onPageChange(currentPage + 1)}
        disabled={currentPage >= totalPages}
        aria-label={t('common.pagination.next')}
        title={t('common.pagination.next')}
        className={arrowButtonClass}
      >
        <IconChevronRight className="w-4 h-4" aria-hidden="true" />
      </button>
    </nav>
  );
}
