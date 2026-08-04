using AutoCare.Common.Time;
using AutoCare.DTOs.Bookings;
using AutoCare.Models;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.Bookings;

// Purpose:
// Defines the view-model contract used by AutoCare's bookings user interface
// to present or collect information related to create customer booking.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CreateCustomerBookingViewModel
{
    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required(ErrorMessage = "Select a vehicle.")]
    [Display(Name = "Vehicle")]
    public Guid? VehicleId { get; set; }

    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required(ErrorMessage = "Select a service centre.")]
    [Display(Name = "Service Centre")]
    public Guid? ServiceCentreId { get; set; }

    // Purpose:
    // Stores the requested appointment at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required(ErrorMessage = "Select a future appointment date and time.")]
    [Display(Name = "Preferred Appointment")]
    [DataType(DataType.DateTime)]
    public DateTime? RequestedAppointmentAt { get; set; }

    // Purpose:
    // Stores the identifiers selected for selected service type records.
    [MinLength(1, ErrorMessage = "Select at least one service.")]
    public List<Guid> SelectedServiceTypeIds { get; set; } = new();

    // Purpose:
    // Carries the customer notes value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(1000)]
    [Display(Name = "Notes for the Service Centre")]
    public string? CustomerNotes { get; set; }

    // Purpose:
    // Contains the vehicles displayed or processed by the current page or operation.
    public IReadOnlyList<Vehicle> Vehicles { get; set; }
        = Array.Empty<Vehicle>();

    // Purpose:
    // Contains the service centres displayed or processed by the current page or operation.
    public IReadOnlyList<ServiceCentre> ServiceCentres { get; set; }
        = Array.Empty<ServiceCentre>();

    // Purpose:
    // Carries the service types value between the MVC controller and Razor view.
    public IReadOnlyList<ServiceType> ServiceTypes { get; set; }
        = Array.Empty<ServiceType>();

    // Purpose:
    // Maps internal data into the to request representation expected by the caller.
    //
    // Called by:
    // A controller, service, or helper calls this method before returning or forwarding data.
    //
    // Process:
    // It copies only the required fields and keeps persistence or infrastructure details outside the public contract.
    //
    // Returns:
    // It returns the newly constructed mapped value.
    public CreateBookingRequest ToRequest()
    {
        return new CreateBookingRequest
        {
            VehicleId = VehicleId!.Value,
            ServiceCentreId = ServiceCentreId!.Value,
            RequestedAppointmentAt =
                AutoCareTime.FromAutoCareLocalDateTime(
                    RequestedAppointmentAt!.Value
                ),
            ServiceTypeIds = SelectedServiceTypeIds,
            CustomerNotes = CustomerNotes
        };
    }
}
