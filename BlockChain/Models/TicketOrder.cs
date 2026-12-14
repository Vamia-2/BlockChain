namespace BlockChain.Models
{
    public class TicketOrder
    {
        public string TransactionId { get; set; }
        public decimal Price { get; set; }
        public decimal Fee { get; set; }
        public string BuyerAddress { get; set; }
        public string CashierAddress { get; set; }

        public string Status { get; set; } = "Очікує підтвердження";

        public string? TicketNumber { get; set; }

        public TicketOrder(
            string transactionId,
            decimal price,
            decimal fee,
            string buyerAddress,
            string cashierAddress)
        {
            TransactionId = transactionId;
            Price = price;
            Fee = fee;
            BuyerAddress = buyerAddress;
            CashierAddress = cashierAddress;
        }
    }
}