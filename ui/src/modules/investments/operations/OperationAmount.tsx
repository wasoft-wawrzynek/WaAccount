import { MAIN_CURRENCY_CODE, haveSameCurrencyCodes, normalizeCurrencyCode } from '../shared/currency';
import { formatCurrency, formatSignedCurrency, getSignedAmountClass } from '../shared/helpers';
import { OPERATION_KINDS, getAccountSides, getSignedAmount, type OperationKind, type OperationLike } from './operationKinds';

interface Props {
  kind: OperationKind;
  operation: OperationLike;
}

/**
 * The operation amount, followed or preceded by the converted amount when the money changed currency.
 * The converted amount is placed on the side of the account it belongs to, so the row reads source → destination.
 */
export function OperationAmount({ kind, operation }: Props) {
  const config = OPERATION_KINDS[kind];
  const signedAmount = getSignedAmount(kind, operation.amount);
  const { amountCurrency, convertedCurrency } = getCurrencies(kind, operation);

  const amount = (
    <span className={getSignedAmountClass(signedAmount)}>
      {config.amountSign === 'unsigned'
        ? formatCurrency(operation.amount, amountCurrency)
        : formatSignedCurrency(signedAmount, amountCurrency)}
    </span>
  );

  const showConverted = operation.destinationAmount !== null && !haveSameCurrencyCodes(amountCurrency, convertedCurrency);
  if (!showConverted) {
    return amount;
  }

  const converted = <span className="font-semibold">{formatCurrency(operation.destinationAmount, convertedCurrency)}</span>;
  const arrow = <span className="mx-1.5 text-light-500 dark:text-gray-500">→</span>;
  // External flows store the main-currency amount; a withdrawal's converted amount is on the (source) account side.
  const convertedFirst = config.isExternalFlow && getAccountSides(kind) === 'source';

  return convertedFirst
    ? <>{converted}{arrow}{amount}</>
    : <>{amount}{arrow}{converted}</>;
}

function getCurrencies(kind: OperationKind, operation: OperationLike) {
  const { isExternalFlow } = OPERATION_KINDS[kind];
  const accounts = getAccountSides(kind);
  const sourceCurrency = normalizeCurrencyCode(operation.sourceAccount?.currencyCode);
  const destinationCurrency = normalizeCurrencyCode(operation.destinationAccount?.currencyCode);

  if (isExternalFlow) {
    return {
      amountCurrency: MAIN_CURRENCY_CODE,
      convertedCurrency: accounts === 'source' ? sourceCurrency : destinationCurrency,
    };
  }

  if (accounts === 'both') {
    return { amountCurrency: sourceCurrency, convertedCurrency: destinationCurrency };
  }

  const accountCurrency = normalizeCurrencyCode(
    operation.destinationAccount?.currencyCode ?? operation.sourceAccount?.currencyCode
  );
  return { amountCurrency: accountCurrency, convertedCurrency: accountCurrency };
}
