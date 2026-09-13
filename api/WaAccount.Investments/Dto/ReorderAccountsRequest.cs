namespace WaAccount.Investments.Dto;

public record ReorderAccountsRequest(
    IReadOnlyList<int> OrderedIds
);
