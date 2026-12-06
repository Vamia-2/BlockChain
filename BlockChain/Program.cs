using BlockChain;
using BlockChain.Models;
using BlockChain.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

var blockChainService = new MyBlockChain();
var displayService = new DisplayService();
var transactionService = new TransactionService();
var balanceService = new BalanceService();
var walletService = new WalletService();

var bobwallet = walletService.CreateWallet("Bob");
var alicewallet = walletService.CreateWallet("Alice");
var charliewallet = walletService.CreateWallet("Charlie");

// Початкова coinbase-транзакція, щоб у Alice з'явилися монети для переказів
var initTx = Transaction.CreateCoinbaseTransaction(alicewallet.Address, 100);
blockChainService.Mempool.AddTransaction(initTx);
blockChainService.MineBlock(charliewallet.Address);

while (true)
{
    Console.WriteLine("\n========== BLOCKCHAIN MENU ==========");
    Console.WriteLine("1. Create Transaction (Add to Mempool)");
    Console.WriteLine("2. Mine Block (Charlie is miner)");
    Console.WriteLine("3. Display Chain");
    Console.WriteLine("4. Display Mempool");
    Console.WriteLine("5. Display Balances");
    Console.WriteLine("6. Validate Chain");
    Console.WriteLine("7. Print Difficulty History");
    Console.WriteLine("8. Audit Blockchain");
    Console.WriteLine("9. Tamper test (змінити Amount і запустити аудит)");
    Console.WriteLine("0. Exit");
    Console.Write("\nChoose option: ");
    var enter = Console.ReadLine();

    switch (enter)
    {
        case "1":
            Console.Write("Enter amount from Alice to Bob: ");
            if (decimal.TryParse(Console.ReadLine(), out decimal amount))
            {
                Console.Write("Enter transaction fee: ");
                decimal.TryParse(Console.ReadLine(), out decimal fee);

                try
                {
                    var tx = transactionService.CreateTransaction(alicewallet.Address, bobwallet.Address, amount, fee, alicewallet);

                    var balanceCheck = transactionService.ValidateBalance(tx, blockChainService.Chain, blockChainService.Mempool.Pending.ToList());
                    if (!balanceCheck.isValid)
                    {
                        Console.WriteLine($"Error: {balanceCheck.errorMessage}");
                        break;
                    }

                    var addResult = blockChainService.Mempool.AddTransaction(tx);
                    if (addResult.isValid)
                    {
                        Console.WriteLine("Transaction added to Mempool!");
                    }
                    else
                    {
                        Console.WriteLine($"Error: {addResult.errorMessage}");
                    }
                }
                catch (ArgumentException ex)
                {
                    Console.WriteLine($"Validation error: {ex.Message}");
                }
            }
            break;

        case "2":
            blockChainService.MineBlock(charliewallet.Address);
            Console.WriteLine("Mining finished!");
            break;

        case "3":
            displayService.DisplayChain(blockChainService);
            break;

        case "4":
            displayService.DisplayMempool(blockChainService.Mempool.Pending.ToList());
            break;

        case "5":
            Console.WriteLine($"Alice ({alicewallet.Address}): {balanceService.GetBalance(alicewallet.Address, blockChainService.Chain)}");
            Console.WriteLine($"Bob ({bobwallet.Address}): {balanceService.GetBalance(bobwallet.Address, blockChainService.Chain)}");
            Console.WriteLine($"Charlie ({charliewallet.Address}): {balanceService.GetBalance(charliewallet.Address, blockChainService.Chain)}");
            break;

        case "6":
            bool isValid = blockChainService.IsChainValid();
            Console.WriteLine($"Is blockchain valid? {isValid}");
            break;

        case "7":
            blockChainService.PrintDifficultyHistory();
            break;

        case "8":
            blockChainService.AuditBlockchain();
            break;

        case "9":
            var blockWithTx = blockChainService.Chain.FirstOrDefault(b => b.Transactions.Any(t => !t.IsCoinbase));
            if (blockWithTx != null)
            {
                var targetTx = blockWithTx.Transactions.First(t => !t.IsCoinbase);
                targetTx.Amount += 999;
                Console.WriteLine($"Tampered transaction {targetTx.Id} in block #{blockWithTx.Index}!");
                blockChainService.AuditBlockchain();
            }
            else
            {
                Console.WriteLine("Create and mine at least one transaction first (options 1 and 2).");
            }
            break;

        case "0":
            Console.WriteLine("Goodbye!");
            return;

        default:
            Console.WriteLine("Invalid option.");
            break;
    }
}