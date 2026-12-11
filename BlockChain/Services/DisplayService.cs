
using System;
using BlockChain.Models;

namespace BlockChain
{
    public class DisplayService
    {
        public void DisplayChain(MyBlockChain blockChain)
        {
            Console.WriteLine("\n========== BLOCKCHAIN ==========\n");

            foreach (var block in blockChain.Chain)
            {
                Console.WriteLine($"Index: {block.Index}");
                Console.WriteLine($"Author: {block.Author}");
                Console.WriteLine($"Data: {block.Data}");
                Console.WriteLine($"Hash: {block.Hash}");
                Console.WriteLine($"PrevHash: {block.PrevHash}");
                Console.WriteLine($"TimeStamp: {block.TimeStamp:O}");
                Console.WriteLine($"Nonce: {block.Nonce}");
                Console.WriteLine(
                    $"Mining Duration: {block.MiningDuraction} seconds"
                );
                Console.WriteLine(
                    $"Difficulty: {block.DifficultyAtMining}"
                );

                if (block.Transactions != null &&
                    block.Transactions.Count > 0)
                {
                    Console.WriteLine("Transactions:");

                    foreach (var transaction in block.Transactions)
                    {
                        Console.WriteLine($"  - {transaction}");
                    }
                }

                Console.WriteLine(new string('-', 50));
            }
        }

        public void DisplayMempool(Mempool mempool)
        {
            Console.WriteLine("\n========== MEMPOOL ==========");

            Console.WriteLine(
                $"Кількість транзакцій: {mempool.Count}"
            );

            Console.WriteLine(
                $"Усього видалено прострочених транзакцій: " +
                $"{mempool.TotalExpiredTransactions}"
            );

            if (mempool.Count == 0)
            {
                Console.WriteLine("Mempool is empty.");
                return;
            }

            foreach (var transaction in mempool.Pending)
            {
                var waitingTime =
                    DateTime.UtcNow - transaction.Timestamp;

                Console.WriteLine($"  - {transaction}");

                Console.WriteLine(
                    $"    Час очікування: " +
                    $"{Math.Max(0, waitingTime.TotalSeconds):F1} сек. " +
                    "(ліміт 60 сек.)"
                );
            }
        }
    }
}
