using BlockChain;
using BlockChain.Models;
using BlockChain.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

var blockChainService = new MyBlockChain();
var displayService = new DisplayService();
var transactionService4 = new TransactionService();
var tempListTransaction = new List<Transaction>();
var walletService = new WalletService();

var bobwallet = walletService.CreateWallet("Bob");
var alicewallet = walletService.CreateWallet("Alice");
var charliewallet = walletService.CreateWallet("Charlie");

while (true)
{
    Console.WriteLine("\n========== BLOCKCHAIN MENU ==========");
    Console.WriteLine("1. Add Block");
    Console.WriteLine("2. Display Chain");
    Console.WriteLine("3. Validate Chain");
    Console.WriteLine("4. Add 20 Blocks");
    Console.WriteLine("5. Exit");
    Console.WriteLine("6. Print Difficulty History");
    Console.WriteLine("7. Add Transaction Block");
    Console.WriteLine("8. Audit Blockchain");
    Console.WriteLine("9. Tamper test (змінити Amount і запустити аудит)");
    Console.Write("\nChoose option: ");
    var enter = Console.ReadLine();

    switch (enter)
    {
        case "1":
            Console.Write("Enter author: ");
            string author = Console.ReadLine() ?? "Unknown";

            blockChainService.AddBlock(
                new List<Transaction>(tempListTransaction),
                author,
                "Transaction block"
            );
            tempListTransaction.Clear();
            Console.WriteLine("Block added successfully!");
            break;

        case "2":
            displayService.DisplayChain(blockChainService);
            break;

        case "3":
            bool isValid = blockChainService.IsChainValid();
            Console.WriteLine($"Is blockchain valid? {isValid}");
            break;

        case "4":
            Console.Write("Enter author: ");
            string batchAuthor = Console.ReadLine() ?? "Unknown";

            for (int i = 0; i < 20; i++)
            {
                blockChainService.AddBlock(
                    new List<Transaction>(),
                    batchAuthor,
                    $"Block {i + 1} Data"
                );
            }

            Console.WriteLine("20 blocks added successfully!");
            break;

        case "5":
            Console.WriteLine("Goodbye!");
            return;

        case "6":
            blockChainService.PrintDifficultyHistory();
            Console.WriteLine("\nPress Enter to continue...");
            Console.ReadLine();
            break;

        case "7":
            var tx = transactionService4.CreateTransaction(
                alicewallet.Address,
                bobwallet.Address,
                10,
                alicewallet
            );
            tempListTransaction.Add(tx);
            Console.WriteLine($"Transaction added ({tempListTransaction.Count} pending).");
            break;

        case "8":
            blockChainService.AuditBlockchain();
            break;

        case "9":
            // Знаходимо перший блок, що містить транзакцію, і змінюємо Amount
            var targetBlock = blockChainService.Chain.FirstOrDefault(b => b.Transactions.Count > 0);
            if (targetBlock == null)
            {
                Console.WriteLine("Немає блоків з транзакціями. Спершу: 7 (додати транзакцію), потім 1 (додати блок).");
                break;
            }
            var targetTx = targetBlock.Transactions[0];
            Console.WriteLine($"Змінюємо Amount транзакції {targetTx.Id} у блоці #{targetBlock.Index}: {targetTx.Amount} -> 9999");
            targetTx.Amount = 9999;
            blockChainService.AuditBlockchain();
            break;
    }
}