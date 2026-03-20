using System;

namespace TxModel
{
    public class POSTransaction
    {
        public required int TransactionId { get; set; }
        public required string CardNumber { get; set; }
        public required string LocationCode { get; set; }
        public required string ProductName { get; set; }
        public required double Amount { get; set; }
        public required DateTime Timestamp { get; set; }
    }
}