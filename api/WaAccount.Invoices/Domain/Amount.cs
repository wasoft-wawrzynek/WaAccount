namespace WaAccount.Invoices.Domain;

public record Amount(double Net)
{
    public double Vat => Math.Round(Net * 0.23, 2);
    public double Gross => Net + Vat;

    public static Amount operator +(Amount left, Amount right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new Amount(left.Net + right.Net);
    }
}
