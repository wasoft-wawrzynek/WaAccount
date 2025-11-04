using RestSharp;

namespace WaAccount.Investments.Nbp;

internal class NbpApiClient
{
    private const string BaseUrl = "http://api.nbp.pl/api/exchangerates/rates";

    private readonly RestClient _client;

    public NbpApiClient()
    {
        _client = new RestClient(BaseUrl);
    }

    public async Task<ExchangeRateInfo?> GetDayRate(string code, DateOnly date)
    {
        var table = FindCurrencyTable(code);

        var request = new RestRequest($"{table}/{code}/{date:yyyy-MM-dd}");
        var response = await _client.ExecuteGetAsync<ExchangeRateInfo>(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.ThrowIfError();
        return response.Data;
    }

    private static string FindCurrencyTable(string code)
    {
        switch (code)
        {
            case "USD":
            case "GBP":
            case "EUR":
                return "a";

                // Most likely it's in "A" anyways. All reasonable currencies are...
            default:
                return "a";
        }
    }
}
