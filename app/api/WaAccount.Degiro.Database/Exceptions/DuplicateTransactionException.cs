namespace WaAccount.Degiro.Database.Exceptions;

public class DuplicateTransactionException(string userId, string? importKey, Exception? innerException = null)
	: Exception($"Duplicate transaction detected for user '{userId}' and import key '{importKey ?? "(null)"}'.", innerException)
{
	public string UserId { get; } = userId;
	public string? ImportKey { get; } = importKey;
}
