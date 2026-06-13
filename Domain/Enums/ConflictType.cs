namespace SortSchedule.Domain.Enums;

public enum ConflictType
{
    GuestNoSlot = 0,
    RequiredNotPlaced = 1,
    ElectiveConflict = 2,
    StudentGroupOverload = 3,
    TimezoneViolation = 4,
    RequiredSingleSectionOverlap = 5,
    LunchBreakViolation = 6,
    RoomNotAssigned = 7,
    AutoPlaceFailed = 8,
    TeacherDoubleBooking = 9,
    StudentDoubleBooking = 10,
    RoomDoubleBooking = 11,
    RoomCapacityViolation = 12,
    RoomTypeViolation = 13,
    TeacherAvailabilityViolation = 14,
    TeacherMaxSlotsViolation = 15,
    LateSlotPenalty = 16,
    SaturdayPenalty = 17,
    TeacherConstraintViolation = 18,
    TeacherSessionCompactness = 19,
    StudentIdleGap = 20,
    MultiSessionGap = 21
}
