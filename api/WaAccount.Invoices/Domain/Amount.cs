namespace WaAccount.Invoices.Domain;

public record Amount(double Net)
{
    private const double TaxRate = 0.23;

    public double Vat => Math.Round(Net * TaxRate, 2);
    public double Gross => Net + Vat;

    public static Amount operator +(Amount left, Amount right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new Amount(left.Net + right.Net);
    }

    public static Amount operator -(Amount left, Amount right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new Amount(left.Net - right.Net);
    }

    public static Amount operator *(Amount left, double right)
    {
        ArgumentNullException.ThrowIfNull(left);
        return new Amount(left.Net * right);
    }
}
