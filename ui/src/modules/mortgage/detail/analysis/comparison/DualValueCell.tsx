import { formatCurrency } from '../../../shared/helpers';

interface Props {
  mainValue: number | null;
  altValue: number | null;
  label?: string;
  mainEnded?: boolean;
  altEnded?: boolean;
}

export function DualValueCell({ mainValue, altValue, label, mainEnded, altEnded }: Props) {
  return (
    <div className="flex flex-col items-center">
      {/* Label — centered above values */}
      {label && (
        <span className="text-[12px] uppercase tracking-wider font-semibold text-dark-300 dark:text-gray-600 select-none mb-0.5">
          {label}
        </span>
      )}
      {/* Diagonal value pair */}
      <div className="relative grid grid-cols-2 grid-rows-2 w-full">
        {/* Main value — top-left cell, aligned bottom-right */}
        <span className={`col-start-1 row-start-1 flex items-end justify-end pr-1.5 pb-0.5 text-sm md:text-base tabular-nums text-dark-800 dark:text-white ${mainEnded ? 'opacity-40' : ''}`}>
          {mainValue !== null ? formatCurrency(mainValue) : '—'}
        </span>
        {/* Top-right cell empty */}
        <span className="col-start-2 row-start-1" />
        {/* Bottom-left cell empty */}
        <span className="col-start-1 row-start-2" />
        {/* Alt value — bottom-right cell, aligned top-left */}
        <span className={`col-start-2 row-start-2 flex items-start justify-start pl-1.5 pt-0.5 text-sm md:text-base tabular-nums text-dark-500 dark:text-gray-400 ${altEnded ? 'opacity-40' : ''}`}>
          {altValue !== null ? formatCurrency(altValue) : '—'}
        </span>
        {/* Diagonal line overlay — left-to-right */}
        <svg className="absolute inset-0 w-full h-full pointer-events-none" preserveAspectRatio="none">
          <line x1="35%" y1="75%" x2="65%" y2="25%" className="stroke-dark-300/40 dark:stroke-gray-600/40" strokeWidth="1.5" />
        </svg>
      </div>
    </div>
  );
}
