using LastroApp.Domain.Enums;
using LastroApp.Domain.Exceptions;

namespace LastroApp.Domain.Entities
{
    public class Boleto
    {
        private const int ExpirationDays = 3;

        public Guid Id { get; private set; }
        public Guid ChargeId { get; private set; }
        public Guid SellerId { get; private set; }
        public string CodeBoleto { get; private set; }
        public long AmountInCents { get; private set; }
        public DateTime CreationDate { get; private set; }
        public DateTime ExpirationDate { get; private set; }
        public BoletoStatus Status { get; private set; }
        public StatusPayment PaymentStatus { get; private set; }

        // The payment was received and has not started processing yet.
        public bool IsReceived => PaymentStatus == StatusPayment.Received;

        //The payment is being processed.
        public bool IsProcessing => PaymentStatus == StatusPayment.Processing;

        //The payment was accepted.
        public bool IsAccepted => PaymentStatus == StatusPayment.Accepted;

        // The payment was rejected.
        public bool IsRejected => PaymentStatus == StatusPayment.Rejected;

        // The payment failed.
        public bool IsFailed => PaymentStatus == StatusPayment.Failed;

        //The payment was reversed (refunded)
        public bool IsReversed => PaymentStatus == StatusPayment.Reversed;

        private Boleto(
            Guid chargeId,
            Guid sellerId,
            string codeBoleto,
            long amountInCents,
            DateTime creationDate)
        {
            Id = Guid.NewGuid();
            ChargeId = chargeId;
            SellerId = sellerId;
            CodeBoleto = codeBoleto;
            AmountInCents = amountInCents;
            CreationDate = creationDate;
            ExpirationDate = creationDate.AddDays(ExpirationDays);
            Status = BoletoStatus.Issued;
            PaymentStatus = StatusPayment.Received;
        }

        public static Boleto Issue(Charge charge, Seller seller, string codeBoleto, DateTime creationDate)
        {
            ArgumentNullException.ThrowIfNull(charge);
            ArgumentNullException.ThrowIfNull(seller);

            seller.EnsureCanIssueBoleto();

            if (charge.SellerId != seller.Id)
                throw new DomainException("The charge does not belong to this seller.");

            if (string.IsNullOrWhiteSpace(codeBoleto))
                throw new DomainException("The boleto code is required.");

            return new Boleto(
                charge.Id,
                seller.Id,
                codeBoleto,
                charge.AmountInCents,
                creationDate);
        }

        public bool CanBePaid(DateTime now) =>
            Status == BoletoStatus.Issued
            && PaymentStatus == StatusPayment.Received
            && now <= ExpirationDate;

        public void MarkAsProcessing(DateTime now)
        {
            if (Status != BoletoStatus.Issued)
                throw new DomainException("Only issued boletos can be paid.");

            if (PaymentStatus != StatusPayment.Received)
                throw new DomainException("This boleto already has a payment in progress or finished.");

            if (now > ExpirationDate)
                throw new DomainException("The boleto is expired.");

            PaymentStatus = StatusPayment.Processing;
        }
        public void Accept()
        {
            if (PaymentStatus != StatusPayment.Processing)
                throw new DomainException("Only processing payments can be accepted.");

            PaymentStatus = StatusPayment.Accepted;
        }
        public void Reject()
        {
            if (PaymentStatus != StatusPayment.Processing)
                throw new DomainException("Only processing payments can be rejected.");

            PaymentStatus = StatusPayment.Rejected;
        }
        public void Fail()
        {
            if (PaymentStatus != StatusPayment.Processing)
                throw new DomainException("Only processing payments can fail.");

            PaymentStatus = StatusPayment.Failed;
        }
        public void Reverse()
        {
            if (PaymentStatus != StatusPayment.Accepted)
                throw new DomainException("Only accepted payments can be reversed.");

            PaymentStatus = StatusPayment.Reversed;
        }
    }
}