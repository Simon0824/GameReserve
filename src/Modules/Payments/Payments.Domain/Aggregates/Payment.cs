using Payments.Domain.Enums;
using Payments.Domain.Primitives;
using SharedKernel.Domain.Abstractions;

namespace Payments.Domain.Aggregates;
public class Payment : Entity<PaymentId>
{
    public ReservationId ReservationId {get; private set;}
    public ExternalPaymentId? ExternalPaymentId {get; private set;}
    public decimal Amount {get; private set;}
    public PaymentStatus Status {get; private set;}

    private Payment(PaymentId paymentId, ReservationId reservationId, decimal amount)
    {
        Id = paymentId;
        ReservationId = reservationId;
        Amount = amount;
        Status = PaymentStatus.Pending;
    }

    public static Payment CreatePayment(ReservationId reservationId, decimal amount) =>
                                                            new Payment(new PaymentId(Guid.NewGuid()), reservationId, amount);

    public Result Complete()
    {
        if(Status == PaymentStatus.Completed)
        {
            return Result.Success;
        }
        else if(Status == PaymentStatus.Failed)
        {
            return Result.Failure(PaymentErrors.PaymentAlreadyFailed);
        }

        Status = PaymentStatus.Completed;
        return Result.Success;
    }

    public Result Failed()
    {
        if(Status == PaymentStatus.Failed)
        {
            return Result.Success;
        }
        else if(Status == PaymentStatus.Completed)
        {
            return Result.Failure(PaymentErrors.PaymentAlreadyFailed);
        }

        Status = PaymentStatus.Failed;
        return Result.Success;
    }

    private Payment() {}
}