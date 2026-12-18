using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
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
        private readonly MerkleService _merkleService;

        public readonly decimal _targetBlockTime = 2;
        public readonly int _adjustEveryNBlocks = 2;
        private readonly decimal _miningReward = 10;
        private readonly int _maxTransactionsPerBlock = 4;

        public MyBlockChain()
        {
            Chain = new List<Block>();
            _hashingService = new HashingService();
            _miningService = new MiningService();
            _walletService = new WalletService();
            _transactionService = new TransactionService();
            _balanceService = new BalanceService();
            _merkleService = new MerkleService();
            Mempool = new Mempool(_transactionService);
            AddGenesisBlock();
        }

        private void AddGenesisBlock()
        {
            var genesisBlock = new Block
            {
                Index = 0,
                Data = "Genesis Block",
                Author = "System",
                Transactions = new List<Transaction>(),
                PrevHash = "0",
                TimeStamp = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                MerkleRoot = _merkleService.ComputeMerkleRoot(new List<Transaction>()),
                DifficultyAtMining = _difficulty
            };

            _miningService.MineBlock(genesisBlock, 1);
            Chain.Add(genesisBlock);
        }

        public decimal GetCurrentReward()
        {

            int minedBlocks = Chain.Count - 1;
            int halvings = minedBlocks / 5;

            decimal reward = _miningReward;

            for (int i = 0; i < halvings; i++)
            {
                reward /= 2;
            }

            return reward;
        }


        public Block MineBlock(string minerAddress)
        {
            int removed = Mempool.RemoveExpiredTransactions();

            if (removed > 0)
            {
                Console.WriteLine(
                    $"Перед майнінгом видалено транзакцій: {removed}"
                );
            }

            var pendingTransactions =
                Mempool.PeekTransactions(_maxTransactionsPerBlock - 1);

            var totalFee = pendingTransactions.Sum(tx => tx.Fee);

            var coinbaseTransaction =
                Transaction.CreateCoinbaseTransaction(
                    minerAddress,
                    GetCurrentReward() + totalFee
                );

            pendingTransactions.Insert(0, coinbaseTransaction);

            var newBlock = AddBlock(
                pendingTransactions,
                minerAddress,
                "Mined Block"
            );

            Mempool.RemoveTransactions(pendingTransactions);

            return newBlock;
        }




        public Block AddBlock(
            List<Transaction> transactions,
            string author = "Miner",
            string data = "Transaction block")
        {
            if (!ValidateBlockTransaction(transactions, Chain))
            {
                throw new InvalidOperationException(
                    "Invalid transactions in the block."
                );
            }

            var transactionCopy =
                new List<Transaction>(transactions);

            var lastBlock = Chain[Chain.Count - 1];

            var merkleRoot =
                _merkleService.ComputeMerkleRoot(transactionCopy);

            var newBlock = new Block
            {
                Index = lastBlock.Index + 1,
                Data = data,
                Author = author,
                Transactions = transactionCopy,
                PrevHash = lastBlock.Hash,
                TimeStamp = DateTime.UtcNow,
                DifficultyAtMining = _difficulty,
                MerkleRoot = merkleRoot
            };

            _miningService.MineBlock(newBlock, _difficulty);

            Chain.Add(newBlock);

            AdjustDifficulty();

            return newBlock;
        }


        public decimal GetBalance(string address)
        {
            return _balanceService.GetBalance(address, Chain);
        }

        public bool VerifyTransactionInChain(string txId)
        {
            if (string.IsNullOrWhiteSpace(txId))
                return false;

            foreach (var block in Chain)
            {
                if (block.Transactions == null)
                    continue;

                int transactionIndex = block.Transactions.FindIndex(
                    t => t.Id == txId
                );

                if (transactionIndex == -1)
                    continue;

                var proof = _merkleService.BuildProof(
                    block.Transactions,
                    transactionIndex
                );

                var transaction = block.Transactions[transactionIndex];

                return _merkleService.VerifyProof(
                    transaction,
                    proof,
                    block.MerkleRoot
                );
            }

            return false;
        }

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


        private bool ValidateBlock(Block block, List<Block> chain)
        {
            if (block == null ||
                block.Transactions == null ||
                block.Transactions.Count == 0)
            {
                return false;
            }

            if (!ValidateBlockTransaction(block.Transactions, chain))
            {
                return false;
            }

            var lastBlock = chain.Last();

            if (block.Index != lastBlock.Index + 1)
                return false;

            if (block.PrevHash != lastBlock.Hash)
                return false;

            if (block.Hash !=
                _hashingService.ComputerBlockHash(block))
            {
                return false;
            }

            if (block.Hash.Substring(0, block.DifficultyAtMining)
                != new string('0', block.DifficultyAtMining))
            {
                return false;
            }

            if (block.MerkleRoot !=
                _merkleService.ComputeMerkleRoot(block.Transactions))
            {
                return false;
            }

            return true;
        }


        public bool TryAddBlock(Block block)
        {
            if (!ValidateBlock(block, Chain))
            {
                return false;
            }

            Chain.Add(block);

            AdjustDifficulty();

            RevalidateMempool();

            return true;
        }


        private void RevalidateMempool()
        {
            var rejectedTransactions = new List<Transaction>();

            foreach (var transaction in Mempool.Pending)
            {
                var validationResult =
                    _transactionService.ValidateTransactionBalance(
                        transaction,
                        Chain,
                        Mempool.Pending.ToList()
                    );

                if (!validationResult.isValid)
                {
                    rejectedTransactions.Add(transaction);
                }
            }

            Mempool.RemoveTransactions(rejectedTransactions);
        }


        public bool IsChainValid()
        {
            return IsChainValid(Chain);
        }

        public bool IsChainValid(List<Block> chain)
        {
            if (chain == null || chain.Count == 0)
                return false;

            for (int i = 1; i < chain.Count; i++)
            {
                if (!ValidateBlock(
                    chain[i],
                    chain.Take(i).ToList()))
                {
                    return false;
                }
            }

            return true;
        }


        public BigInteger GetChainWork(List<Block> chain)
        {
            BigInteger totalWork = 0;

            foreach (var block in chain)
            {
                totalWork += BigInteger.Pow(16, block.DifficultyAtMining);
            }

            return totalWork;
        }


        public bool TryReplaceChain(List<Block> newChain)
        {

            if (newChain == null || newChain.Count <= Chain.Count)
                return false;
            if (newChain[0].Hash != Chain[0].Hash)
                return false;

            var myChainWork = GetChainWork(Chain);
            var newChainWork = GetChainWork(newChain);

            if (newChainWork <= myChainWork)
                return false;

            if (!IsChainValid(newChain))
                return false;

            var newChainTransactionIds = new HashSet<string>(
                newChain
                    .SelectMany(b => b.Transactions)
                    .Select(t => t.Id)
            );

            var transactions = Mempool.Pending
                .Concat(Chain.SelectMany(b => b.Transactions))
                .Where(t => !t.IsCoinbase &&
                            !newChainTransactionIds.Contains(t.Id))
                .DistinctBy(t => t.Id)
                .ToList();

            Chain = new List<Block>(newChain);

            Mempool.RemoveTransactions(Mempool.Pending.ToList());

            foreach (var transaction in transactions)
            {
                Mempool.AddTransaction(transaction);
            }

            RevalidateMempool();

            _difficulty = Chain[Chain.Count - 1].DifficultyAtMining;
            AdjustDifficulty();

            return true;
        }


        private bool ValidateBlockTransaction(
            List<Transaction> transactions,
            List<Block> chain)
        {
            if (transactions == null ||
                transactions.Count == 0 ||
                transactions.Count > _maxTransactionsPerBlock ||
                transactions.Any(t => t == null))
            {
                return false;
            }

            var coinbaseTransactions =
                transactions.Where(t => t.IsCoinbase).ToList();

            if (coinbaseTransactions.Count != 1)
                return false;

            var blockTxIds = new HashSet<string>(
                transactions.Select(t => t.Id)
            );

            var mempoolWithoutCurrentBlock = Mempool.Pending
                .Where(t => !blockTxIds.Contains(t.Id))
                .ToList();

            foreach (var transaction in transactions.Skip(1))
            {
                if (transaction.IsCoinbase)
                    return false;

                var validationResult =
                    _transactionService.ValidateTransactionBalance(
                        transaction,
                        chain,
                        mempoolWithoutCurrentBlock
                    );

                if (!validationResult.isValid)
                    return false;

                mempoolWithoutCurrentBlock.Add(transaction);
            }

            return true;
        }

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

                var recalculatedMerkle =
                    _merkleService.ComputeMerkleRoot(transactions);

                if (block.MerkleRoot != recalculatedMerkle)
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason =
                            $"MerkleRoot не збігається з транзакціями блоку (збережений: {Short(block.MerkleRoot)}, " +
                            $"перерахований: {Short(recalculatedMerkle)})."
                    });
                }

                var recalculated = _hashingService.ComputerBlockHash(block);

                if (block.Hash != recalculated)
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason =
                            $"Hash не збігається з вмістом блоку (збережений: {Short(block.Hash)}, " +
                            $"перерахований: {Short(recalculated)}). Дані блоку змінено."
                    });
                }

                if (!block.Hash.StartsWith(
                    new string('0', block.DifficultyAtMining)))
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason =
                            $"Hash не відповідає складності майнінгу ({block.DifficultyAtMining} нулів на початку)."
                    });
                }

                if (i == 0)
                {
                    if (block.PrevHash != "0")
                    {
                        report.Issues.Add(new AuditIssue
                        {
                            BlockIndex = block.Index,
                            Reason =
                                $"У genesis-блоку PrevHash має бути \"0\", а не \"{Short(block.PrevHash)}\"."
                        });
                    }
                }
                else if (block.PrevHash != Chain[i - 1].Hash)
                {
                    report.Issues.Add(new AuditIssue
                    {
                        BlockIndex = block.Index,
                        Reason =
                            $"PreviousHash ({Short(block.PrevHash)}) не збігається з Hash блоку #{Chain[i - 1].Index} " +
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

                        if (tx.To != tx.From)
                            Count(operations, tx.To);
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
                            Reason =
                                $"Дубльований Transaction Id {tx.Id} ({where})."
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


        public EconomyAuditReport AuditEconomy(
            IEnumerable<Wallet>? knownWallets = null)
        {
            var report = new EconomyAuditReport();
            var uniqueAddresses = new HashSet<string>();

            if (knownWallets != null)
            {
                foreach (var wallet in knownWallets)
                {
                    if (!string.IsNullOrWhiteSpace(wallet.Address))
                        uniqueAddresses.Add(wallet.Address);
                }
            }

            foreach (var block in Chain)
            {
                var transactions = block.Transactions ?? new List<Transaction>();
                decimal blockFees = 0;
                decimal blockCoinbaseAmount = 0;

                foreach (var tx in transactions)
                {
                    if (tx.IsCoinbase)
                    {
                        blockCoinbaseAmount += tx.Amount;
                    }
                    else
                    {
                        blockFees += tx.Fee;

                        if (!string.IsNullOrWhiteSpace(tx.From) &&
                            tx.From != "COINBASE")
                            uniqueAddresses.Add(tx.From);
                    }

                    if (!string.IsNullOrWhiteSpace(tx.To) &&
                        tx.To != "COINBASE")
                        uniqueAddresses.Add(tx.To);
                }

                report.TotalFeesPaid += blockFees;
                report.TotalMinedCoins += (blockCoinbaseAmount - blockFees);
            }

            foreach (var address in uniqueAddresses.OrderBy(a => a))
            {
                decimal balance = _balanceService.GetBalance(address, Chain);
                report.WalletBalances[address] = balance;
                report.TotalWalletBalances += balance;
            }

            PrintEconomyReport(report, knownWallets);
            return report;
        }

        public MiningStatsReport GetMiningStatistics()
        {
            var report = new MiningStatsReport();

            foreach (var block in Chain)
            {
                var transactions = block.Transactions ?? new List<Transaction>();
                var coinbaseTxs = transactions.Where(t => t.IsCoinbase).ToList();

                if (coinbaseTxs.Count == 0)
                    continue;

                report.MinedBlocks++;
                report.TotalCoinbaseAmount += coinbaseTxs.Sum(t => t.Amount);
                report.TotalFeesInCoinbase +=
                    transactions.Where(t => !t.IsCoinbase).Sum(t => t.Fee);
            }

            return report;
        }

        public MiningStatsReport PrintMiningStatistics()
        {
            var report = GetMiningStatistics();

            Console.WriteLine("\n========== СТАТИСТИКА МАЙНІНГУ ==========");
            Console.WriteLine($"Замайнено блоків:                 {report.MinedBlocks}");
            Console.WriteLine($"Сума coinbase-транзакцій:         {report.TotalCoinbaseAmount}");
            Console.WriteLine($"  з них комісії (не нові монети): {report.TotalFeesInCoinbase}");
            Console.WriteLine($"Створено монет у блокчейні:       {report.TotalCreatedCoins}");
            Console.WriteLine("=========================================\n");

            return report;
        }

        private void PrintEconomyReport(
            EconomyAuditReport report,
            IEnumerable<Wallet>? knownWallets = null)
        {
            var walletNames = knownWallets?
                .GroupBy(w => w.Address)
                .ToDictionary(g => g.Key, g => g.First().Name)
                ?? new Dictionary<string, string>();

            Console.WriteLine("\n========== ECONOMY AUDIT ==========");
            Console.WriteLine("Баланси гаманців:");

            if (report.WalletBalances.Count == 0)
            {
                Console.WriteLine("  Гаманців не знайдено.");
            }
            else
            {
                foreach (var (address, balance) in report.WalletBalances)
                {
                    var nameTag =
                        walletNames.TryGetValue(address, out var name)
                            ? $" ({name})"
                            : "";

                    Console.WriteLine($"  - {address}{nameTag}: {balance}");
                }
            }

            Console.WriteLine(new string('-', 35));
            Console.WriteLine($"Сума балансів усіх гаманців:           {report.TotalWalletBalances}");
            Console.WriteLine($"Загальна сума сплачених комісій:        {report.TotalFeesPaid}");
            Console.WriteLine($"Створено монет майнінгом (без комісій): {report.TotalMinedCoins}");
             
            bool isBalanced =
                report.TotalWalletBalances == report.TotalMinedCoins;

            Console.WriteLine(
                $"Цілісність емісії (Баланси == Емісія):  {(isBalanced ? "OK" : "ПОМИЛКА")}"
            );

            Console.WriteLine("===================================\n");
        }

        private (bool isValid, string error) ValidateTransactionForAudit(
            Transaction tx)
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

            var (isValid, error) =
                _transactionService.ValidateTransaction(tx);

            if (!isValid)
            {
                if (error == "Invalid signature.")
                    return (
                        false,
                        "підпис недійсний - дані транзакції (наприклад, Amount) змінено після підписання."
                    );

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
            {
                Console.WriteLine("Найактивніший користувач:    немає операцій");
            }
            else
            {
                Console.WriteLine(
                    $"Найактивніший користувач:    {string.Join(", ", report.TopUsers)} " +
                    $"({report.TopUserOperations} операцій)"
                );
            }

            Console.WriteLine(
                $"Результат перевірки:{(report.IsValid ? "BLOCKCHAIN VALID" : "BLOCKCHAIN INVALID")}"
            );
        }

        private static void Count(
            Dictionary<string, int> map,
            string key)
        {
            if (string.IsNullOrEmpty(key))
                return;

            map[key] = map.TryGetValue(key, out var c) ? c + 1 : 1;
        }

        private static string Short(string? hash) =>
            string.IsNullOrEmpty(hash)
                ? "<порожньо>"
                : (hash.Length > 12 ? hash[..12] + "..." : hash);
    }
}