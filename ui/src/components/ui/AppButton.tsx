import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { BusySpinnerIcon } from '../../modules/mortgage/shared/components/EditorCommon';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'softPrimary' | 'danger';
export type ButtonSize = 'sm' | 'md' | 'lg';

const variantClasses: Record<ButtonVariant, string> = {
  primary:
    'bg-gradient-to-r from-primary-500 to-primary-400 text-black font-black hover:from-primary-400 hover:to-primary-500 shadow-lg shadow-primary-500/20',
  secondary:
    'border border-light-400 dark:border-dark-500 text-dark-700 dark:text-gray-300 hover:border-light-500 dark:hover:border-dark-400 bg-transparent',
  ghost:
    'bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 text-dark-700 dark:text-gray-300',
  danger:
    'text-red-600 dark:text-red-400 hover:bg-red-100/50 dark:hover:bg-red-500/10 border border-red-400/40 dark:border-red-500/40 hover:border-red-400/70 dark:hover:border-red-500/70',
  softPrimary:
    'bg-primary-600/10 dark:bg-primary-500/15 text-primary-700 dark:text-primary-400 hover:bg-primary-600/20 dark:hover:bg-primary-500/25 border border-primary-600/20 dark:border-primary-500/20',
};

const sizeClasses: Record<ButtonSize, string> = {
  sm: 'px-3 py-1.5 text-sm',
  md: 'px-4 py-2 text-sm',
  lg: 'px-6 py-3 text-base',
};

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  size?: ButtonSize;
  isLoading?: boolean;
  fullWidth?: boolean;
  children: ReactNode;
}

export function AppButton({
  variant = 'secondary',
  size = 'md',
  isLoading = false,
  fullWidth = false,
  disabled,
  className = '',
  children,
  ...rest
}: Props) {
  return (
    <button
      type="button"
      disabled={disabled || isLoading}
      className={[
        'inline-flex items-center justify-center gap-2 rounded-xl font-bold transition-all',
        'disabled:opacity-50 disabled:cursor-not-allowed',
        variantClasses[variant],
        sizeClasses[size],
        fullWidth ? 'w-full' : '',
        className,
      ]
        .filter(Boolean)
        .join(' ')}
      {...rest}
    >
      {isLoading && <BusySpinnerIcon />}
      {children}
    </button>
  );
}
