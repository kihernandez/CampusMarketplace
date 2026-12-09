
using System.ComponentModel.DataAnnotations;

namespace CampusMarketplace.Web.Services;

/// <summary>
/// Represents the information a buyer provides when contacting a seller.
/// Data annotation attributes validate the required fields and limit input
/// lengths before the form can be submitted.
/// </summary>
public sealed class SellerContactModel
{
    /// <summary>
    /// Gets or sets the buyer's name.
    /// </summary>
    [Required(ErrorMessage = "Your name is required.")]
    [StringLength(100, ErrorMessage = "Your name cannot exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the buyer's email address.
    /// </summary>
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the message the buyer wants to send to the seller.
    /// </summary>
    [Required(ErrorMessage = "Please enter a message for the seller.")]
    [StringLength(2000, ErrorMessage = "Your message cannot exceed 2,000 characters.")]
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Temporarily stores a seller-contact submission and its associated listing
/// details while the buyer navigates to the confirmation page.
/// 
/// This is a demonstration workflow. Messages are not actually delivered
/// to sellers or permanently stored in the database.
/// </summary>
public sealed class SellerContactState
{
    /// <summary>
    /// Gets the submitted buyer information, or null when no submission exists.
    /// </summary>
    public SellerContactModel? Submission { get; private set; }

    /// <summary>
    /// Gets the ID of the listing associated with the inquiry.
    /// </summary>
    public int ListingId { get; private set; }

    /// <summary>
    /// Gets the name of the listing associated with the inquiry.
    /// </summary>
    public string ListingName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the price of the listing when the inquiry was submitted.
    /// </summary>
    public decimal ListingPrice { get; private set; }

    /// <summary>
    /// Gets the generated confirmation number for the inquiry.
    /// </summary>
    public string ConfirmationNumber { get; private set; } = string.Empty;

    /// <summary>
    /// Copies the submitted form information and associated listing details
    /// into this scoped service. A confirmation number is generated so the
    /// buyer can identify the inquiry on the confirmation page.
    /// </summary>
    /// <param name="submission">The buyer's validated contact information.</param>
    /// <param name="listingId">The ID of the listing being discussed.</param>
    /// <param name="listingName">The name of the listing being discussed.</param>
    /// <param name="listingPrice">The listing price at the time of submission.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the submitted form or listing name is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the listing name is empty or contains only whitespace.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the listing ID is not positive or the price is negative.
    /// </exception>
    public void SaveSubmission(
        SellerContactModel submission,
        int listingId,
        string listingName,
        decimal listingPrice)
    {
        // Reject invalid arguments before changing the stored submission.
        ArgumentNullException.ThrowIfNull(submission);
        ArgumentNullException.ThrowIfNull(listingName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(listingId);
        ArgumentOutOfRangeException.ThrowIfNegative(listingPrice);

        if (string.IsNullOrWhiteSpace(listingName))
        {
            throw new ArgumentException(
                "A listing name is required.",
                nameof(listingName));
        }

        // Copy the submitted values so later changes to the form model
        // cannot unexpectedly modify the saved confirmation information.
        Submission = new SellerContactModel
        {
            Name = submission.Name.Trim(),
            Email = submission.Email.Trim(),
            Message = submission.Message.Trim()
        };

        // Preserve the listing details associated with this inquiry.
        ListingId = listingId;
        ListingName = listingName.Trim();
        ListingPrice = listingPrice;

        // Generate a six-digit reference number for the confirmation page.
        ConfirmationNumber = $"SC-{Random.Shared.Next(100000, 1000000)}";
    }

    /// <summary>
    /// Clears the current inquiry and its associated listing information.
    /// This prevents an earlier submission from appearing in a new form.
    /// </summary>
    public void Clear()
    {
        Submission = null;
        ListingId = 0;
        ListingName = string.Empty;
        ListingPrice = 0;
        ConfirmationNumber = string.Empty;
    }
}
