using System.ComponentModel.DataAnnotations;

namespace cgbc.Web.Models;

public class GriefShareInterestForm : IValidatableObject
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, ErrorMessage = "Name must be 100 characters or fewer.")]
    public string Name { get; set; } = "";

    [StringLength(254, ErrorMessage = "Email must be 254 characters or fewer.")]
    public string? Email { get; set; }

    [StringLength(30, ErrorMessage = "Phone number must be 30 characters or fewer.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Please select a month.")]
    [Range(1, 12, ErrorMessage = "Please select a month.")]
    public int? PreferredMonth { get; set; }

    /// <summary>Hidden honeypot field; any value means the submission is rejected.</summary>
    public string? Website { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasEmail = !string.IsNullOrWhiteSpace(Email);
        var hasPhone = !string.IsNullOrWhiteSpace(Phone);

        if (!hasEmail && !hasPhone)
            yield return new ValidationResult("Please enter an email address or a phone number.", [nameof(Email)]);

        if (hasEmail && !new EmailAddressAttribute().IsValid(Email!.Trim()))
            yield return new ValidationResult("Please enter a valid email address.", [nameof(Email)]);

        if (hasPhone && Phone!.Count(char.IsDigit) < 7)
            yield return new ValidationResult("Please enter a valid phone number.", [nameof(Phone)]);
    }
}
