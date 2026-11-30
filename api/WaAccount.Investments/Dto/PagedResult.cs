namespace WaAccount.Investments.Dto;

public class PagedResult<T>
{
    public List<T> Items { get; init; } = [];

    public int TotalCount { get; init; }

    public bool HasMore { get; init; }
}
