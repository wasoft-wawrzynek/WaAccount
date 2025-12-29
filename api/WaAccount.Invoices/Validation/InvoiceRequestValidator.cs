using WaAccount.Invoices.Contract;

namespace WaAccount.Invoices.Validation;

public static class InvoiceRequestValidator
{
    public static IReadOnlyList<string> Validate(DownloadInvoiceRequest request)
    {
        var errors = new List<string>();
        if (request == null)
        {
            errors.Add("Invalid request payload.");
            return errors;
        }

        if (request.Year == 0) errors.Add("Missing required field: year");
        if (request.Month == 0) errors.Add("Missing required field: month");
        if (request.Invoice == null) errors.Add("Missing required field: invoice");
        return errors;
    }

    public static IReadOnlyList<string> Validate(ProcessInvoiceRequest request)
    {
        var errors = new List<string>();
        if (request == null)
        {
            return errors;
        }

        if (request.Year == 0) errors.Add("Missing required field: year");
        if (request.Month == 0) errors.Add("Missing required field: month");
        return errors;
    }
}
