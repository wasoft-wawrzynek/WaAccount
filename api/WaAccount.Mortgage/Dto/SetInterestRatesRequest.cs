namespace WaAccount.Mortgage.Dto;

public class SetInterestRatesRequest
{
    /// <summary>
    /// Effective date of the first WIBOR rate.
    /// Required when no rates have been set yet. If omitted on subsequent calls, the existing first-rate date is preserved.
    /// </summary>
    public DateTime? FirstRateDate { get; set; }

    /// <summary>
    /// Ordered list of WIBOR rate values. Each subsequent rate's effective date is auto-calculated
    /// from <see cref="FirstRateDate"/> by adding one WIBOR frequency period per step.
    /// </summary>
    public List<decimal> Rates { get; set; } = [];
}
