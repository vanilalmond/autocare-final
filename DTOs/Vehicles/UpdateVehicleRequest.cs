namespace AutoCare.DTOs.Vehicles;

// Purpose:
// Defines the API request contract used when editing an existing customer vehicle.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
//
// The class inherits every validated vehicle field from VehicleInput and acts
// as a distinct API contract for the vehicle update endpoint.
public class UpdateVehicleRequest : VehicleInput
{
}
