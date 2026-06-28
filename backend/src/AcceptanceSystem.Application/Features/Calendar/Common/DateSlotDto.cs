namespace AcceptanceSystem.Application.Features.Calendar.Common;

public sealed record DateSlotDto(DateOnly Date, string Status);

public enum DateSlotStatus
{
    Free = 1,
    Blocked = 2,
    Booked = 3,
    Weekend = 4,
    Holiday = 5
}
