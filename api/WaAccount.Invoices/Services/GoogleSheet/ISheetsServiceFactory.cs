using Google.Apis.Sheets.v4;

namespace WaAccount.Invoices.Services.GoogleSheet;

public interface ISheetsServiceFactory
{
    SheetsService CreateSheetsService();
}
