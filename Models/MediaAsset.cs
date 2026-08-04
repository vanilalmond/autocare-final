using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the media asset domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class MediaAsset
{
    // Purpose:
    // Stores the unique identifier for the related media asset record.
    [Key]
    public Guid MediaAssetId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the owner type value used by the media asset contract.
    // Validation: The submitted value must be supplied.
    [Required]
    public MediaAssetOwnerType OwnerType { get; set; }

    // Purpose:
    // Stores the unique identifier for the related owner entity record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid OwnerEntityId { get; set; }

    // Purpose:
    // Stores the unique identifier for the related uploaded by user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string UploadedByUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the uploaded by user value used by the media asset contract.
    public ApplicationUser UploadedByUser { get; set; } = null!;

    // Purpose:
    // Stores the original file name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    // Purpose:
    // Stores the object key value used by the media asset contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(500)]
    public string ObjectKey { get; set; } = string.Empty;

    // Purpose:
    // Stores the content type value used by the media asset contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    // Purpose:
    // Stores the file size bytes value used by the media asset contract.
    public long FileSizeBytes { get; set; }

    // Purpose:
    // Stores the purpose value used by the media asset contract.
    public MediaAssetPurpose Purpose { get; set; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public MediaAssetStatus Status { get; set; }
        = MediaAssetStatus.PendingUpload;

    // Purpose:
    // Stores the uploaded at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? UploadedAt { get; set; }

    // Purpose:
    // Stores the deleted at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? DeletedAt { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
