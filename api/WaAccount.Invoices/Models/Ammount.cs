namespace WaAccount.Invoices.Models;

public record Ammount(double Net)
{
    public double Vat => Math.Round(Net * 0.23, 2);
    public double Gross => Net + Vat;
}
