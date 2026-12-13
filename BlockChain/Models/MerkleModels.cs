namespace BlockChain.Models
{
    public class MerkleProofStep
    {
        public string Hash { get; set; } = string.Empty;
        public bool IsRightSibling { get; set; }
    }

    public class MerkleProofResponse
    {
        public bool Found { get; set; }
        public string Error { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
        public int BlockIndex { get; set; }
        public string BlockHash { get; set; } = string.Empty;
        public string MerkleRoot { get; set; } = string.Empty;
        public Transaction? Transaction { get; set; }
        public List<MerkleProofStep> ProofSteps { get; set; } = new();
    }
}