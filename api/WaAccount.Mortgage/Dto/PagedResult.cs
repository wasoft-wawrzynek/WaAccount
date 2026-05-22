namespace WaAccount.Mortgage.Dto;

public class PagedResult<T>
{
    public List<T> Items { get; init; } = new();
    public int TotalCount { get; init; }
    public bool HasMore { get; init; }
}
