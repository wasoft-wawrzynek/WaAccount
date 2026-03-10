namespace WaAccount.Mortgage.Dto;

public class TrancheDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime? DisbursementDate { get; set; }
}

public class RecordTrancheDisbursementRequest
{
    public int TrancheId { get; set; }
    public DateTime DisbursementDate { get; set; }
    public decimal? TargetInstallmentAmount { get; set; }
}
