using BlockChain.Models;
using BlockChain.Services;

namespace BlockChain.Services
{
    public class MerkleService
    {
        private readonly HashingService _hashingService = new HashingService();

        public string ComputeMerkleRoot(List<Transaction> transactions)
        {
            if (transactions == null || transactions.Count == 0)
                return string.Empty;

            var transactionHashes = transactions.Select(t => _hashingService.ComputeHash(t.ToRawString())).ToList(); // Розрахунок хешів транзакцій

            while (transactionHashes.Count > 1)
            {
                var newLevel = new List<string>();
                for (int i = 0; i < transactionHashes.Count; i += 2)
                {
                    if (i + 1 < transactionHashes.Count)
                    {
                        // Об'єднуємо два хеші та обчислюємо їхній хеш
                        var combinedHash = _hashingService.ComputeHash(transactionHashes[i] + transactionHashes[i + 1]);
                        newLevel.Add(combinedHash);
                    }
                    else
                    {
                        // Якщо кількість хешів непарна, дублюємо останній хеш
                        newLevel.Add(transactionHashes[i]);
                    }
                }
                transactionHashes = newLevel;
            }

            return transactionHashes[0]; // Повертаємо корінь дерева Меркла
        }
    }
}