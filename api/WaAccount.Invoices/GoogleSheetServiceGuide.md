# Google Sheets Service - Documentation

## Description

`GoogleSheetService` is a service that enables reading data from Google Sheets in the WaAccount.Invoices project. The service supports various authentication methods (OAuth, Service Account JSON, Service Account File).

## Configuration

### Configuration Structure

In the `local.settings.json` file, add the `GoogleSheet` section within the `Invoices` section:

```json
{
  "Invoices": {
    "GoogleSheet": {
      "SpreadsheetId": "1ABC123def456GHI789jkl",
      "ApplicationName": "WaAccount Invoices",
      "OAuth": {
        "ClientId": "your-client-id.apps.googleusercontent.com",
        "ClientSecret": "your-client-secret",
        "RefreshToken": "your-refresh-token"
      }
    }
  }
}
```

### Configuration Parameters

- **SpreadsheetId** (required) - Google Sheets spreadsheet ID (can be found in URL: `https://docs.google.com/spreadsheets/d/{SpreadsheetId}/edit`)
- **ApplicationName** (optional) - Application name (default: "WaAccount Invoices")

### Authentication Methods

Choose one of three authentication methods:

#### 1. OAuth (recommended for users)

```json
"OAuth": {
  "ClientId": "your-client-id.apps.googleusercontent.com",
  "ClientSecret": "your-client-secret",
  "RefreshToken": "your-refresh-token"
}
```

#### 2. Service Account JSON (recommended for server applications)

```json
"ServiceAccountJson": {
  "KeyJson": "{\"type\":\"service_account\",\"project_id\":\"your-project\",...}"
}
```

#### 3. Service Account File (for local development)

```json
"ServiceAccountFile": {
  "KeyPath": "C:\\path\\to\\service-account-key.json"
}
```

**Note:** OAuth configuration for Google Sheets can use the same credentials as Google Drive if the spreadsheet is on the same account.

## Usage

### Dependency Injection

The service is automatically registered in the DI container when calling `services.AddInvoices(configuration)`.

### Usage Examples

#### 1. Getting a value from a single cell

```csharp
public class InvoiceService
{
    private readonly IGoogleSheetService _googleSheetService;

    public InvoiceService(IGoogleSheetService googleSheetService)
    {
        _googleSheetService = googleSheetService;
    }

    public async Task<string?> GetInvoiceNumberAsync()
    {
        // Get value from cell A1 in "Invoices" sheet
        var invoiceNumber = await _googleSheetService.GetCellValueAsync("Invoices", "A1");
        return invoiceNumber;
    }
}
```

#### 2. Getting a value using A1 notation

```csharp
public async Task<string?> GetClientNameAsync()
{
    // Get value using full A1 notation
    var clientName = await _googleSheetService.GetCellValueByA1NotationAsync("Invoices!B5");
    return clientName;
}
```

#### 3. Getting a range of values

```csharp
public async Task<IList<IList<object>>?> GetInvoiceDataAsync()
{
    // Get range of cells from A1 to E10
    var data = await _googleSheetService.GetRangeValuesAsync("Invoices", "A1:E10");
    
    if (data != null)
    {
        foreach (var row in data)
        {
            foreach (var cell in row)
            {
                Console.WriteLine(cell?.ToString() ?? "empty");
            }
        }
    }
    
    return data;
}
```

#### 4. Complete example of fetching invoice data

```csharp
public async Task<InvoiceData> GetInvoiceDataFromSheetAsync()
{
    var invoiceData = new InvoiceData
    {
        InvoiceNumber = await _googleSheetService.GetCellValueAsync("Data", "A2"),
        ClientName = await _googleSheetService.GetCellValueAsync("Data", "B2"),
        ClientAddress = await _googleSheetService.GetCellValueAsync("Data", "C2"),
        ClientEmail = await _googleSheetService.GetCellValueAsync("Data", "D2"),
        IssueDate = DateTime.Parse(await _googleSheetService.GetCellValueAsync("Data", "E2") ?? DateTime.Now.ToString()),
        Amount = decimal.Parse(await _googleSheetService.GetCellValueAsync("Data", "F2") ?? "0")
    };
    
    return invoiceData;
}
```

## IGoogleSheetService Interface

### Methods

#### GetCellValueAsync

```csharp
Task<string?> GetCellValueAsync(string sheetName, string cellReference)
```

Gets value from a specified cell in a specified sheet.

**Parameters:**
- `sheetName` - Sheet name (e.g., "Sheet1", "Invoices")
- `cellReference` - Cell reference (e.g., "A1", "B5")

**Returns:** Cell value as string, or `null` if cell is empty

#### GetRangeValuesAsync

```csharp
Task<IList<IList<object>>?> GetRangeValuesAsync(string sheetName, string range)
```

Gets values from a specified range of cells in a specified sheet.

**Parameters:**
- `sheetName` - Sheet name (e.g., "Sheet1", "Invoices")
- `range` - Cell range (e.g., "A1:B5", "C3:F10")

**Returns:** Two-dimensional list of values from the range, or `null` if range is empty

#### GetCellValueByA1NotationAsync

```csharp
Task<string?> GetCellValueByA1NotationAsync(string a1Notation)
```

Gets value from a specified cell using A1 notation.

**Parameters:**
- `a1Notation` - Full A1 notation containing sheet name and cell reference (e.g., "Sheet1!A1", "Invoices!B5")

**Returns:** Cell value as string, or `null` if cell is empty

## Error Handling

The service logs all operations and errors using `ILogger<GoogleSheetService>`. In case of Google Sheets API communication errors, an exception will be thrown with an appropriate message.

### Common Errors

1. **SpreadsheetId not configured** - Missing spreadsheet ID configuration
2. **Invalid authentication** - Invalid authentication configuration
3. **Permission denied** - No permission to read the spreadsheet (make sure you've shared the spreadsheet with the service account or OAuth user)
4. **Spreadsheet not found** - Spreadsheet with the given ID doesn't exist
5. **Sheet name not found** - Sheet with the given name doesn't exist in the document

## Google Sheets API Permissions

### For Service Account

1. Share the Google Sheets spreadsheet with the service account email address (found in the JSON key file)
2. Grant read permissions (Viewer) or higher

### For OAuth

1. Log in with an account that has access to the spreadsheet
2. Generate refresh token with appropriate scopes

## API Scope

The service uses the `SheetsService.Scope.SpreadsheetsReadonly` scope - read-only access to spreadsheets. If you need write access in the future, change to `SheetsService.Scope.Spreadsheets`.

## Testing

### Test Example

```csharp
[Fact]
public async Task GetCellValue_ShouldReturnValue()
{
    // Arrange
    var googleSheetService = // inject or create mock
    
    // Act
    var result = await googleSheetService.GetCellValueAsync("TestSheet", "A1");
    
    // Assert
    Assert.NotNull(result);
    Assert.Equal("Expected Value", result);
}
```

## More Information

- [Google Sheets API Documentation](https://developers.google.com/sheets/api)
- [Google.Apis.Sheets.v4 NuGet Package](https://www.nuget.org/packages/Google.Apis.Sheets.v4/)
- [OAuth 2.0 Configuration Guide](./GoogleDriveOAuthSetup.md)
