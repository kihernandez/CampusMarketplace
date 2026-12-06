
using System.ComponentModel.DataAnnotations;

namespace CampusMarketplace.Web.Services;

public class ContactFormModel
{
    [Required(ErrorMessage = "First name is required.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(
        @"^(?=(?:\D*\d){7,15}\D*$)[0-9+().\-\s]+$",
        ErrorMessage = "Enter a valid phone number using 7 to 15 digits. Letters are not allowed.")]
    public string PhoneNumber { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = "General Inquiry";

    public string Description { get; set; } = string.Empty;
}

public class ContactFormState
{
    public ContactFormModel? Submission { get; private set; }

    public string TicketNumber { get; private set; } = string.Empty;

    public void SaveSubmission(ContactFormModel submission)
    {
        Submission = new ContactFormModel
        {
            FirstName = submission.FirstName,
            LastName = submission.LastName,
            Email = submission.Email,
            PhoneNumber = submission.PhoneNumber,
            Title = submission.Title,
            Category = submission.Category,
            Description = submission.Description
        };

        TicketNumber = $"CM-{Random.Shared.Next(1000, 10000)}";
    }

    public void Clear()
    {
        Submission = null;
        TicketNumber = string.Empty;
    }
}
