namespace Impulse_Transact.Models;

public class IdempotencyRecord
{
    public Guid Id { get; set; }
    public string Key { get; set; }
    public Guid TransactionId { get; set; }
    public Transaction Transaction { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}