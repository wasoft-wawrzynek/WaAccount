namespace WaAccount.Investments.Contract;

public class ImportAccountRequest
{
    public required string FileName { get; set; }
    public required byte[] FileContent { get; set; }
}
