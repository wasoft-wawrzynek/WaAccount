export type AppModule = 'invoices' | 'degiro' | 'mortgage';

export function getActiveModule(pathname: string): AppModule {
  if (pathname.startsWith('/invoices')) {
    return 'invoices';
  }

  if (pathname.startsWith('/mortgage')) {
    return 'mortgage';
  }

  return 'degiro';
}
