namespace BlockChain.Models
{
    public class AuditIssue
    {
        public int BlockIndex { get; set; }
        public string Reason { get; set; } = "";

        public override string ToString() => $"Блок #{BlockIndex}: {Reason}";
    }

    public class AuditReport
    {
        public int BlockCount { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
        public List<string> TopUsers { get; set; } = new();
        public int TopUserOperations { get; set; }
        public List<AuditIssue> Issues { get; set; } = new();

        public bool IsValid => Issues.Count == 0;
    }

    public class EconomyAuditReport
    {
        public Dictionary<string, decimal> WalletBalances { get; set; } = new();
        public decimal TotalWalletBalances { get; set; }
        public decimal TotalFeesPaid { get; set; }
        public decimal TotalMinedCoins { get; set; }
    }
}