
using BlockChain.Models;

namespace BlockChain.Services
{
    public class MerkleService
    {
        private readonly HashingService _hashingService =
            new HashingService();

        public class ProofStep
        {
            public string Hash { get; set; }
            public bool IsLeft { get; set; }

            public ProofStep(string hash, bool isLeft)
            {
                Hash = hash;
                IsLeft = isLeft;
            }
        }

        public string ComputeMerkleRoot(List<Transaction> transactions)
        {
            if (transactions == null || transactions.Count == 0)
                return string.Empty;

            var transactionHashes = transactions
                .Select(t => _hashingService.ComputeHash(t.ToRawString()))
                .ToList();

            while (transactionHashes.Count > 1)
            {
                var newLevel = new List<string>();

                for (int i = 0; i < transactionHashes.Count; i += 2)
                {
                    if (i + 1 < transactionHashes.Count)
                    {
                        var combinedHash = _hashingService.ComputeHash(
                            transactionHashes[i] + transactionHashes[i + 1]);

                        newLevel.Add(combinedHash);
                    }
                    else
                    {
                        // Останній вузол без пари переходить на наступний рівень.
                        newLevel.Add(transactionHashes[i]);
                    }
                }

                transactionHashes = newLevel;
            }

            return transactionHashes[0];
        }

        public List<ProofStep> BuildProof(
            List<Transaction> transactions,
            int transactionIndex)
        {
            var proof = new List<ProofStep>();

            if (transactions == null ||
                transactionIndex < 0 ||
                transactionIndex >= transactions.Count)
            {
                return proof;
            }

            var currentLevel = transactions
                .Select(t => _hashingService.ComputeHash(t.ToRawString()))
                .ToList();

            int index = transactionIndex;

            while (currentLevel.Count > 1)
            {
                if (index % 2 == 0)
                {
                    // Якщо правий сусід існує, додаємо його до доказу.
                    if (index + 1 < currentLevel.Count)
                    {
                        proof.Add(new ProofStep(
                            currentLevel[index + 1],
                            false));
                    }
                }
                else
                {
                    // Для непарного індексу сусід знаходиться ліворуч.
                    proof.Add(new ProofStep(
                        currentLevel[index - 1],
                        true));
                }

                var nextLevel = new List<string>();

                for (int i = 0; i < currentLevel.Count; i += 2)
                {
                    if (i + 1 < currentLevel.Count)
                    {
                        nextLevel.Add(_hashingService.ComputeHash(
                            currentLevel[i] + currentLevel[i + 1]));
                    }
                    else
                    {
                        nextLevel.Add(currentLevel[i]);
                    }
                }

                index /= 2;
                currentLevel = nextLevel;
            }

            return proof;
        }

        public bool VerifyProof(
            Transaction transaction,
            List<ProofStep> proof,
            string expectedMerkleRoot)
        {
            if (transaction == null ||
                proof == null ||
                string.IsNullOrEmpty(expectedMerkleRoot))
            {
                return false;
            }

            string currentHash =
                _hashingService.ComputeHash(transaction.ToRawString());

            foreach (var step in proof)
            {
                if (step.IsLeft)
                {
                    currentHash = _hashingService.ComputeHash(
                        step.Hash + currentHash);
                }
                else
                {
                    currentHash = _hashingService.ComputeHash(
                        currentHash + step.Hash);
                }
            }

            return currentHash == expectedMerkleRoot;
        }
    }
}
