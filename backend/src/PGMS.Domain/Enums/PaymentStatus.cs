namespace PGMS.Domain.Enums;

public enum PaymentStatus
{
    Initiated = 0,
    PendingVerification = 1,
    Successful = 2,
    Failed = 3,
    Refunded = 4
}
