using Microsoft.AspNetCore.Http.HttpResults;

namespace Impulse_Transact.Services
{
    
    public interface IImpulseCurrencyConvert
    {
        Task<decimal> Convert(string CBase, string CQuote, decimal amount,
          CancellationToken cancellationToken);
    }
}