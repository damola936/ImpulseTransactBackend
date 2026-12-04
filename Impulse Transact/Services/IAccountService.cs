using Impulse_Transact.DTOs;

namespace Impulse_Transact.Services;

public interface IAccountService
{
    Task<IEnumerable<AccountResponseDto>> GetAllAccountsAsync(
        string? type,
        string? status,
        string? currency,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}