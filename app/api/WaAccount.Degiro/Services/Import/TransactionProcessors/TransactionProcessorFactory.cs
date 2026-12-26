using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public interface ITransactionProcessorFactory
{
	/// <summary>
	/// Returns the processor for the transaction type, or null when the type is not supported.
	/// </summary>
	ITransactionProcessor? GetProcessor(TransactionType transactionType);
}

public class TransactionProcessorFactory : ITransactionProcessorFactory
{
	private readonly Dictionary<TransactionType, ITransactionProcessor> _processors;

	public TransactionProcessorFactory(IEnumerable<ITransactionProcessor> processors)
	{
		_processors = new Dictionary<TransactionType, ITransactionProcessor>();

		foreach (var processor in processors)
		{
			if (!_processors.ContainsKey(processor.TransactionType))
			{
				_processors.Add(processor.TransactionType, processor);
			}
		}

		if (_processors.ContainsKey(TransactionType.FxCredit) && !_processors.ContainsKey(TransactionType.FxWithdrawal))
		{
			_processors.Add(TransactionType.FxWithdrawal, _processors[TransactionType.FxCredit]);
		}

		if (_processors.ContainsKey(TransactionType.DepositTransfer))
		{
			if (!_processors.ContainsKey(TransactionType.WithdrawalTransfer))
				_processors.Add(TransactionType.WithdrawalTransfer, _processors[TransactionType.DepositTransfer]);
			if (!_processors.ContainsKey(TransactionType.Sweep))
				_processors.Add(TransactionType.Sweep, _processors[TransactionType.DepositTransfer]);
		}

		if (_processors.ContainsKey(TransactionType.FundConversionBuy) && !_processors.ContainsKey(TransactionType.FundConversionSell))
		{
			_processors.Add(TransactionType.FundConversionSell, _processors[TransactionType.FundConversionBuy]);
		}
	}

	public ITransactionProcessor? GetProcessor(TransactionType transactionType)
	{
		return _processors.TryGetValue(transactionType, out var processor) ? processor : null;
	}
}
