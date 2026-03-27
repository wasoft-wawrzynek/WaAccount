import type { ButtonHTMLAttributes, ReactNode } from 'react';

export type IconButtonVariant = 'default' | 'danger' | 'primary';

const variantClasses: Record<IconButtonVariant, string> = {
  default:
    'text-dark-500 dark:text-gray-400 hover:bg-primary-100/50 dark:hover:bg-primary-900/20 border border-transparent hover:border-primary-600/30 dark:hover:border-primary-500/30',
  danger:
    'text-red-500 hover:bg-red-100/50 dark:hover:bg-red-500/10',
  primary:
    'border border-primary-600/30 dark:border-primary-500/30 text-primary-700 dark:text-primary-300 hover:border-primary-600/60 dark:hover:border-primary-500/60',
};

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: IconButtonVariant;
  size?: 'sm' | 'md';
  children: ReactNode;
}

export function IconButton({ variant = 'default', size = 'md', className = '', children, ...rest }: Props) {
  const sizeClass = size === 'sm' ? 'h-9 w-9' : 'h-10 w-10';
  return (
    <button
      type="button"
      className={[
        'inline-flex items-center justify-center rounded-xl transition-colors',
        'disabled:opacity-50 disabled:cursor-not-allowed',
        variantClasses[variant],
        sizeClass,
        className,
      ]
        .filter(Boolean)
        .join(' ')}
      {...rest}
    >
      {children}
    </button>
  );
}
