using System;
using System.Collections.Generic;
using System.Linq;
using BlockChain.Models;
using BlockChain.Services;

namespace BlockChain
{
    public class MyBlockChain
    {
        private int _difficulty = 1;

        public List<Block> Chain { get; set; }
        public Mempool Mempool { get; private set; }

        private readonly HashingService _hashingService;
        private readonly MiningService _miningService;
        private readonly WalletService _walletService;
        private readonly TransactionService _transactionService;
        private readonly BalanceService _balanceService;

        public readonly decimal _targetBlockTime = 2;
        public readonly int _adjustEveryNBlocks = 2;
        private readonly decimal _miningReward = 10;
        private readonly int _maxTransactionsPerBlock = 5;

        public MyBlockChain()
        {
            Chain = new List<Block>();
            _hashingService = new HashingService();
            _miningService = new MiningService();
            _walletService = new WalletService();
            _transactionService = new TransactionService();
            _balanceService = new BalanceService();
            Mempool = new Mempool(_transactionService);
            AddGenesisBlock();
        }

        // Створення першого блоку
        private void AddGenesisBlock()
        {
            var genesisBlock = new Block
            {
                Index = 0,
                Data = "Genesis Block",
                Author = "System",
                PrevHash = "0",
                TimeStamp = DateTime.UtcNow,
                DifficultyAtMining = _difficulty
            };

            _miningService.MineBlock(genesisBlock, _difficulty);
            Chain.Add(genesisBlock);
        }

        // Майнінг блоку з транзакціями з Mempool + комісії
        public void MineBlock(string minerAddress)
        {
            var pendingTransactions = Mempool.PeekTransactions(_maxTransactionsPerBlock);
            if (pendingTransactions.Count == 0)
            {
                Console.WriteLine("No transactions to mine.");
                return;
            }

            var totalFee = pendingTransactions.Sum(tx => tx.Fee);

            // Create a coinbase transaction for the miner
            var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(minerAddress, _miningReward + totalFee);
            pendingTransactions.Insert(0, coinbaseTransaction);

            AddBlock(pendingTransactions, minerAddress, "Mined Block");
            Mempool.RemoveTransactions(pendingTransactions);
        }

        // Додавання блоку з транзакціями
        public void AddBlock(List<Transaction> transactions, string author = "Miner", string data = "Transaction block")
        {
            foreach (var tx in transactions)
            {
                var isValid = _transactionService.ValidateTransaction(tx);
                if (!isValid.isValid)
                {
                    throw new ArgumentException($"Invalid transaction: {isValid.errorMessage}");
                }

                var balanceCheck = _transactionService.ValidateBalance(tx, Chain, Mempool.Pending.ToList());
                if (!balanceCheck.isValid)
                {
                    throw new ArgumentException($"Invalid transaction: {balanceCheck.errorMessage}");
                }
            }

            var transactionCopy = new List<Transaction>(transactions ?? new List<Transaction>());
            var lastBlock = Chain[Chain.Count - 1];

            var newBlock = new Block
            {
                Index = lastBlock.Index + 1,
                Data = data,
                Author = author,
                Transactions = transactionCopy,
                PrevHash = lastBlock.Hash,
                TimeStamp = DateTime.UtcNow,
                DifficultyAtMining = _difficulty
            };

            _miningService.MineBlock(newBlock, _difficulty);
            Chain.Add(newBlock);

            AdjustDifficulty();
        }

        public decimal GetBalance(string address)
        {
            return _balanceService.GetBalance(address, Chain);
        }

        // Автоматична зміна складності
        private void AdjustDifficulty()
        {
            var recentBlock = Chain
                .Where(b => b.Index > 0)
                .TakeLast(_adjustEveryNBlocks)
                .ToList();

            if (recentBlock.Count == 0)
                return;

            var avgTime = recentBlock.Average(b => b.MiningDuraction);

            if (avgTime < _targetBlockTime)
            {
                _difficulty++;
                Console.WriteLine($"Difficulty increased to {_difficulty}");
            }
            else if (avgTime > _targetBlockTime)
            {
                _difficulty = Math.Max(1, _difficulty - 1);
                Console.WriteLine($"Difficulty decreased to {_difficulty}");
            }
        }

        // Історія складності майнінгу
        public void PrintDifficultyHistory()
        {
            foreach (var block in Chain)
            {
                Console.WriteLine($"Block Index: {block.Index}");
                Console.WriteLine($"  - Difficulty: {block.DifficultyAtMining}");
                Console.WriteLine($"  - Attempts (Nonce): {block.Nonce}");
                Console.WriteLine($"  - Mining Duration: {block.MiningDuraction} seconds");
                Console.WriteLine(new string('-', 40));
            }
        }

        // Перевірка правильності блокчейна
        public bool IsChainValid()
        {
            for (int i = 0; i < Chain.Count; i++)
            {
                var currentBlock = Chain[i];

                // Перевірка хешу
                if (currentBlock.Hash != _hashingService.ComputerBlockHash(currentBlock))
                {
                    return false;
                }

                // Перевірка складності
                var target = new string('0', currentBlock.DifficultyAtMining);
                if (!currentBlock.Hash.StartsWith(target))
                {
                    return false;
                }

                // Перевірка зв'язку з попереднім блоком
                if (i > 0)
                {
                    var previousBlock = Chain[i - 1];

                    if (currentBlock.PrevHash != previousBlock.Hash)
                    {
                        return false;
                    }

                    if (currentBlock.Index != previousBlock.Index + 1)
                    {
                        return false;
                    }
                }
                else
                {
                    if (currentBlock.PrevHash != "0")
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // ================= АУДИТ БЛОКЧЕЙНА =================
        public AuditReport AuditBlockchain()
        {
            var report = new AuditReport { BlockCount = Chain.Count };
            var seenTransactionIds = new Dictionary<string, int>();
            var operations = new Dictionary<string, int>();

            for (int i = 0; i < Chain.Count; i++)
            {
                var block = Chain[i];
                var transactions = block.Transactions ?? new List<Transaction>();

                if (block.Index != i)
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason = $"Невірний Index: очікувався {i}, у блоці {block.Index}."
                    });
                }

                var recalculated = _hashingService.ComputerBlockHash(block);
                if (block.Hash != recalculated)
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason = $"Hash не збігається з вмістом блоку (збережений: {Short(block.Hash)}, " +
                                 $"перерахований: {Short(recalculated)}). Дані блоку змінено."
                    });
                }

                if (!block.Hash.StartsWith(new string('0', block.DifficultyAtMining)))
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason = $"Hash не відповідає складності майнінгу ({block.DifficultyAtMining} нулів на початку)."
                    });
                }

                if (i == 0)
                {
                    if (block.PrevHash != "0")
                    {
                        report.Issues.Add(new AuditIssue
                        {
                            BlockIndex = block.Index,
                            Reason = $"У genesis-блоку PrevHash має бути \"0\", а не \"{Short(block.PrevHash)}\"."
                        });
                    }
                }
                else if (block.PrevHash != Chain[i - 1].Hash)
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason = $"PreviousHash ({Short(block.PrevHash)}) не збігається з Hash блоку #{Chain[i - 1].Index} " +
                                 $"({Short(Chain[i - 1].Hash)}). Ланцюг розірвано."
                    });
                }

                foreach (var tx in transactions)
                {
                    report.TransactionCount++;

                    if (!tx.IsCoinbase)
                    {
                        report.TotalAmount += tx.Amount;
                        Count(operations, tx.From);
                        if (tx.To != tx.From) Count(operations, tx.To);
                    }

                    var (isValid, error) = ValidateTransactionForAudit(tx);
                    if (!isValid)
                    {
                        report.Issues.Add(new AuditIssue
                        {
                            BlockIndex = block.Index,
                            Reason = $"Невалідна транзакція {tx.Id}: {error}"
                        });
                    }

                    if (seenTransactionIds.TryGetValue(tx.Id, out var firstBlock))
                    {
                        var where = firstBlock == block.Index
                            ? "у цьому ж блоці"
                            : $"раніше вже був у блоці #{firstBlock}";
                        report.Issues.Add(new AuditIssue
                        {
                            BlockIndex = block.Index,
                            Reason = $"Дубльований Transaction Id {tx.Id} ({where})."
                        });
                    }
                    else
                    {
                        seenTransactionIds[tx.Id] = block.Index;
                    }
                }
            }

            if (operations.Count > 0)
            {
                report.TopUserOperations = operations.Values.Max();
                report.TopUsers = operations
                    .Where(kv => kv.Value == report.TopUserOperations)
                    .Select(kv => kv.Key)
                    .OrderBy(k => k)
                    .ToList();
            }

            PrintAuditReport(report);
            return report;
        }

        private (bool isValid, string error) ValidateTransactionForAudit(Transaction tx)
        {
            if (string.IsNullOrWhiteSpace(tx.Id))
                return (false, "відсутній Transaction Id.");

            if (tx.IsCoinbase)
            {
                if (tx.From != "COINBASE")
                    return (false, "coinbase-транзакція має відправника, відмінного від COINBASE.");
                if (string.IsNullOrWhiteSpace(tx.To))
                    return (false, "не вказано адресу отримувача.");
                if (tx.Amount <= 0)
                    return (false, $"сума має бути більшою за нуль (Amount = {tx.Amount}).");
                return (true, string.Empty);
            }

            var (isValid, error) = _transactionService.ValidateTransaction(tx);
            if (!isValid)
            {
                if (error == "Invalid signature.")
                    return (false, "підпис недійсний - дані транзакції (наприклад, Amount) змінено після підписання.");
                return (false, error);
            }

            if (!_walletService.AddressMatchesPublicKey(tx.From, tx.PublicKey))
                return (false, "адреса відправника не відповідає публічному ключу.");

            return (true, string.Empty);
        }

        private void PrintAuditReport(AuditReport report)
        {
            Console.WriteLine("\n========== BLOCKCHAIN AUDIT ==========");

            if (report.IsValid)
            {
                Console.WriteLine("Порушень не виявлено.");
            }
            else
            {
                Console.WriteLine($"Виявлено проблем: {report.Issues.Count}");
                foreach (var issue in report.Issues)
                    Console.WriteLine($"  [!] {issue}");
            }

            Console.WriteLine($"Кількість блоків:            {report.BlockCount}");
            Console.WriteLine($"Загальна кількість транзакцій: {report.TransactionCount}");
            Console.WriteLine($"Загальна сума переказів:     {report.TotalAmount}");

            if (report.TopUsers.Count == 0)
                Console.WriteLine("Найактивніший користувач:    немає операцій");
            else
                Console.WriteLine($"Найактивніший користувач:    {string.Join(", ", report.TopUsers)} " +
                                  $"({report.TopUserOperations} операцій)");

            Console.WriteLine($"Результат перевірки:         {(report.IsValid ? "BLOCKCHAIN VALID" : "BLOCKCHAIN INVALID")}");
        }

        private static void Count(Dictionary<string, int> map, string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            map[key] = map.TryGetValue(key, out var c) ? c + 1 : 1;
        }

        private static string Short(string? hash) =>
            string.IsNullOrEmpty(hash) ? "<порожньо>" : (hash.Length > 12 ? hash[..12] + "..." : hash);
    }
}