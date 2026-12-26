export type AppModule = 'invoices' | 'degiro' | 'mortgage' | 'investments';

export function getActiveModule(pathname: string): AppModule {
  if (pathname.startsWith('/invoices')) {
    return 'invoices';
  }

  if (pathname.startsWith('/mortgage')) {
    return 'mortgage';
  }

  if (pathname.startsWith('/investments')) {
    return 'investments';
  }

  return 'degiro';
}
