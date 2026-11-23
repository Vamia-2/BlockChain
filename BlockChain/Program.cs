using BlockChain;
using BlockChain.Models;
using BlockChain.Services;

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
    }
}