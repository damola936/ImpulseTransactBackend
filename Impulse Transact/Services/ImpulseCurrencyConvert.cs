namespace Impulse_Transact.Services
{
    public class ImpulseCurrencyConvert(HttpClient httpClient) : IImpulseCurrencyConvert
    {
        public async Task<decimal> Convert(string CBase, string CQuote,
         decimal amount, CancellationToken cancellationToken)
        {
            const string api = "https://api.frankfurter.dev";
            var url = $"{api}/v2/rate/{Uri.EscapeDataString(CBase)}/{Uri.EscapeDataString(CQuote)}";

            var response = await httpClient.GetFromJsonAsync<ConvertAPIResponseDto>(url, cancellationToken);
            Console.WriteLine(response);

            if(response is null)
            {
                throw new InvalidOperationException("The currency API returned an empty response");
            }

            return amount * response.Rate;
        }
    }
}