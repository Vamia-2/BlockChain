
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

var wallets = new List<Wallet> { alicewallet, bobwallet, charliewallet };

// Початковий баланс Alice = 50 монет
var initTx = Transaction.CreateCoinbaseTransaction(alicewallet.Address, 50);
blockChainService.AddBlock(new List<Transaction> { initTx }, "System", "Initial balance");

while (true)
{
    Console.WriteLine("\n========== BLOCKCHAIN MENU ==========");
    Console.WriteLine("1. Create Transaction (Custom Amount & Fee)");
    Console.WriteLine("2. Mine Block (Charlie is miner)");
    Console.WriteLine("3. Display Chain");
    Console.WriteLine("4. Display Mempool");
    Console.WriteLine("5. Display Balances");
    Console.WriteLine("6. Validate Chain");
    Console.WriteLine("7. Print Difficulty History");
    Console.WriteLine("8. Audit Blockchain");
    Console.WriteLine("9. Economy Audit");
    Console.WriteLine("10. Test Signature Forgery");
    Console.WriteLine("11. Test Mempool Expiration");
    Console.WriteLine("0. Exit");
    Console.Write("\nChoose option: ");

    var enter = Console.ReadLine();

    switch (enter)
    {
        case "1":
            blockChainService.Mempool.RemoveExpiredTransactions();
            Console.WriteLine("Select sender: 1 - Alice, 2 - Bob, 3 - Charlie (default: Alice)");
            var senderChoice = Console.ReadLine();

            var sender = senderChoice switch
            {
                "2" => bobwallet,
                "3" => charliewallet,
                _ => alicewallet
            };

            Console.WriteLine("Select recipient: 1 - Alice, 2 - Bob, 3 - Charlie (default: Bob)");
            var recipientChoice = Console.ReadLine();

            var recipient = recipientChoice switch
            {
                "1" => alicewallet,
                "3" => charliewallet,
                _ => bobwallet
            };

            Console.Write($"Enter amount from {sender.Name} to {recipient.Name}: ");

            if (!decimal.TryParse(Console.ReadLine(), out decimal amount))
            {
                Console.WriteLine("Invalid amount format.");
                break;
            }

            Console.Write("Enter transaction fee: ");

            if (!decimal.TryParse(Console.ReadLine(), out decimal fee))
            {
                Console.WriteLine("Invalid fee format.");
                break;
            }

            try
            {
                var tx = transactionService.CreateTransaction(
                    sender.Address,
                    recipient.Address,
                    amount,
                    fee,
                    sender
                );

                var balanceCheck = transactionService.ValidateTransactionBalance(
                    tx,
                    blockChainService.Chain,
                    blockChainService.Mempool.Pending.ToList()
                );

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

            break;

        case "2":
            Console.WriteLine(
                $"Поточна винагорода майнера: {blockChainService.GetCurrentReward()} монет"
            );

            blockChainService.MineBlock(charliewallet.Address);

            Console.WriteLine("Mining finished!");
            break;

        case "3":
            displayService.DisplayChain(blockChainService);
            break;

        case "4":
            blockChainService.Mempool.RemoveExpiredTransactions();
            displayService.DisplayMempool(blockChainService.Mempool);
            break;

        case "5":
            Console.WriteLine(
                $"Alice ({alicewallet.Address}): {balanceService.GetBalance(alicewallet.Address, blockChainService.Chain)}"
            );

            Console.WriteLine(
                $"Bob ({bobwallet.Address}): {balanceService.GetBalance(bobwallet.Address, blockChainService.Chain)}"
            );

            Console.WriteLine(
                $"Charlie ({charliewallet.Address}): {balanceService.GetBalance(charliewallet.Address, blockChainService.Chain)}"
            );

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
            blockChainService.AuditEconomy(wallets);
            break;

        case "10":
            var tamperedTx = transactionService.CreateTransaction(
                alicewallet.Address,
                bobwallet.Address,
                10,
                1,
                alicewallet
            );

            tamperedTx.Amount = 40; // Зловмисник змінює суму після підпису

            var resLevel1 = blockChainService.Mempool.AddTransaction(tamperedTx);

            Console.WriteLine(
                $"Результат додавання у Mempool: isValid = {resLevel1.isValid}, Причина = \"{resLevel1.errorMessage}\""
            );

            var forgedTxA = new Transaction(
                alicewallet.Address,
                bobwallet.Address,
                15,
                alicewallet.PublicKey,
                1
            );

            forgedTxA.Signature = bobwallet.Sign(forgedTxA.GetDataToSign());

            var resLevel2A = blockChainService.Mempool.AddTransaction(forgedTxA);

            Console.WriteLine(
                $"Результат додавання у Mempool: isValid = {resLevel2A.isValid}, Причина = \"{resLevel2A.errorMessage}\""
            );

            var forgedTxB = new Transaction(
                alicewallet.Address,
                bobwallet.Address,
                15,
                bobwallet.PublicKey,
                1
            );

            forgedTxB.Signature = bobwallet.Sign(forgedTxB.GetDataToSign());

            var resLevel2B = blockChainService.Mempool.AddTransaction(forgedTxB);

            Console.WriteLine(
                $"Результат додавання у Mempool: isValid = {resLevel2B.isValid}, Причина = \"{resLevel2B.errorMessage}\""
            );

            try
            {
                var coinbase = Transaction.CreateCoinbaseTransaction(
                    charliewallet.Address,
                    11
                );

                blockChainService.AddBlock(
                    new List<Transaction> { coinbase, forgedTxA },
                    charliewallet.Address
                );
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine(
                    $"Блокчейн відхилив блок: \"{ex.Message}\""
                );
            }

            break;

        case "11":
            Console.WriteLine(
                "\n========== MEMPOOL EXPIRATION DEMO =========="
            );

            blockChainService.Mempool.RemoveExpiredTransactions();


            var demoTx = transactionService.CreateTransaction(
                alicewallet.Address,
                bobwallet.Address,
                50,
                0,
                alicewallet
            );

            var demoAdd = blockChainService.Mempool.AddTransaction(demoTx);

            Console.WriteLine(
                $"Перша транзакція: " +
                $"{(demoAdd.isValid ? "додана до Mempool" : demoAdd.errorMessage)}"
            );


            var blockedTx = transactionService.CreateTransaction(
                alicewallet.Address,
                charliewallet.Address,
                1,
                0,
                alicewallet
            );

            var blockedResult =
                transactionService.ValidateTransactionBalance(
                    blockedTx,
                    blockChainService.Chain,
                    blockChainService.Mempool.Pending.ToList()
                );

            Console.WriteLine(
                $"Другий переказ: " +
                $"{(blockedResult.isValid ? "дозволено" : "відхилено — " + blockedResult.errorMessage)}"
            );


            demoTx.Timestamp = DateTime.UtcNow.AddSeconds(-61);
            demoTx.Signature = alicewallet.Sign(demoTx.GetDataToSign());


            int removed =
                blockChainService.Mempool.RemoveExpiredTransactions();

            Console.WriteLine(
                $"Видалено прострочених транзакцій: {removed}"
            );


            var retryTx = transactionService.CreateTransaction(
                alicewallet.Address,
                charliewallet.Address,
                50,
                0,
                alicewallet
            );

            var retryResult =
                transactionService.ValidateTransactionBalance(
                    retryTx,
                    blockChainService.Chain,
                    blockChainService.Mempool.Pending.ToList()
                );

            Console.WriteLine(
                $"Повторний переказ на 50 монет: " +
                $"{(retryResult.isValid ? "тепер доступний" : retryResult.errorMessage)}"
            );

            if (retryResult.isValid)
            {
                blockChainService.Mempool.AddTransaction(retryTx);
            }

            displayService.DisplayMempool(blockChainService.Mempool);

            break;

        case "0":
            Console.WriteLine("Goodbye!");
            return;

        default:
            Console.WriteLine("Invalid option.");
            break;
    }
}
