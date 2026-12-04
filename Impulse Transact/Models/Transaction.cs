using Impulse_Transact.Enums;

namespace Impulse_Transact.Models;

public class Transaction
{
    public Guid Id { get; set; }
    
    public Guid SenderAccountId { get; set; }
    public Account SenderAccount { get; set; } = null!;
    
    public Guid RecipientAccountId { get; set; }
    public Account RecipientAccount { get; set; } = null!;
    
    public decimal Amount { get; set; }
    public decimal? FxAmount { get; set; }
    
    public DateTimeOffset CreatedAt { get; set; }
    
    public IdempotencyRecord IdempotencyRecord { get; set; } = null!;

    public TransactionStatus Status { get; set; }
    
    public TransactionType Type { get; set; }

    public string? Description { get; set; } = null!;
    
    public string? Reference { get; set; } = null!;

}