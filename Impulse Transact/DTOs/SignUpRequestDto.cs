using Impulse_Transact.Enums;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Impulse_Transact.DTOs;

public sealed record SignUpRequestDto(
    [property: Description("First Name of the User.")][Required][StringLength(250)] string FirstName,
    [property: Description("Last Name of the User.")][Required][StringLength(250)] string LastName,
    [property: Description("Email address of the User.")][EmailAddress] [Required] string Email,
    [property: Description("Password of the User.")][Required] string Password,
    [property: Description("Currency type. Naira, Dollar, Pound, Euro, Yen.")] CurrencyType Currency,
    [property: Description("Account type. Child, Current, Savings")] AccountType AccountType,
    [property: Description("Account Name of the User.")][Required] string AccountName,
    [property: Description("Optional image URL.")][StringLength(250)] string? ImageUrl = null,
    [property: Description("Optional profile image upload.")] CreateFileDto? Image = null
    );
