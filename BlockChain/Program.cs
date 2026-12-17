
using System.Text;
using BlockChain;
using BlockChain.Models;
using BlockChain.Services;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var blockChainService = new MyBlockChain();
var displayService = new DisplayService();
var transactionService = new TransactionService();
var balanceService = new BalanceService();
var walletService = new WalletService();

var ticketOrderService = new TicketOrderService(
    blockChainService,
    transactionService
);

int port;

while (true)
{
    Console.Write("Введіть порт свого вузла: ");

    if (int.TryParse(Console.ReadLine(), out port) &&
        port is >= 1 and <= 65535)
    {
        break;
    }

    Console.WriteLine("Некоректний порт. Спробуйте ще раз.");
}

int otherPort;

while (true)
{
    Console.Write("Введіть порт іншого вузла: ");

    if (int.TryParse(Console.ReadLine(), out otherPort) &&
        otherPort is >= 1 and <= 65535 &&
        otherPort != port)
    {
        break;
    }

    Console.WriteLine("Некоректний порт. Спробуйте ще раз.");
}

var p2pService = new P2pService(blockChainService, port);

p2pService.AddPeer("127.0.0.1", otherPort);

try
{
    p2pService.StartListening();

    Console.WriteLine(
        $"P2P-вузол запущено на порту {port}.");

    Console.WriteLine(
        $"Додано вузол 127.0.0.1:{otherPort}");
}
catch (Exception ex)
{
    Console.WriteLine(
        $"Помилка запуску P2P: {ex.Message}");

    return;
}

var bobwallet = walletService.CreateWallet("Bob");
var alicewallet = walletService.CreateWallet("Alice");
var charliewallet = walletService.CreateWallet("Charlie");

var wallets = new List<Wallet>
{
    alicewallet,
    bobwallet,
    charliewallet
};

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
    Console.WriteLine("10. Check Peers");
    Console.WriteLine("11. Mining Statistics");
    Console.WriteLine("12. Sync Chain");
    Console.WriteLine("13. Ticket Orders Demo");
    Console.WriteLine("14. Check Orders");
    Console.WriteLine("0. Exit");

    Console.Write("\nChoose option: ");

    var enter = Console.ReadLine();

    switch (enter)
    {
        case "1":
            {
                blockChainService.Mempool.RemoveExpiredTransactions();

                Console.WriteLine(
                    "Select sender: 1 - Alice, 2 - Bob, 3 - Charlie (default: Alice)");

                var senderChoice = Console.ReadLine();

                var sender = senderChoice switch
                {
                    "2" => bobwallet,
                    "3" => charliewallet,
                    _ => alicewallet
                };

                Console.WriteLine(
                    "Select recipient: 1 - Alice, 2 - Bob, 3 - Charlie (default: Bob)");

                var recipientChoice = Console.ReadLine();

                var recipient = recipientChoice switch
                {
                    "1" => alicewallet,
                    "3" => charliewallet,
                    _ => bobwallet
                };

                Console.Write(
                    $"Enter amount from {sender.Name} to {recipient.Name}: ");

                if (!decimal.TryParse(
                    Console.ReadLine(), out decimal amount))
                {
                    Console.WriteLine("Invalid amount format.");
                    break;
                }

                Console.Write("Enter transaction fee: ");

                if (!decimal.TryParse(
                    Console.ReadLine(), out decimal fee))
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

                    var balanceCheck =
                        transactionService.ValidateTransactionBalance(
                            tx,
                            blockChainService.Chain,
                            blockChainService.Mempool.Pending.ToList()
                        );

                    if (!balanceCheck.isValid)
                    {
                        Console.WriteLine(
                            $"Error: {balanceCheck.errorMessage}");

                        break;
                    }

                    var addResult =
                        blockChainService.Mempool.AddTransaction(tx);

                    if (addResult.isValid)
                    {
                        Console.WriteLine(
                            "Transaction added to Mempool!");

                        Console.WriteLine($"TxId: {tx.Id}");

                        Console.WriteLine(
                            "Надсилаємо транзакцію іншим вузлам...");

                        await p2pService.SendBroadcastAsync(
                            "TRANSACTION",
                            tx
                        );
                    }
                    else
                    {
                        Console.WriteLine(
                            $"Error: {addResult.errorMessage}");
                    }
                }
                catch (ArgumentException ex)
                {
                    Console.WriteLine(
                        $"Validation error: {ex.Message}");
                }

                break;
            }

        case "2":
            {
                Console.WriteLine(
                    $"Поточна винагорода майнера: " +
                    $"{blockChainService.GetCurrentReward()} монет");

                try
                {
                    var newBlock =
                        blockChainService.MineBlock(
                            charliewallet.Address);

                    if (newBlock != null)
                    {
                        Console.WriteLine("Mining finished!");

                        Console.WriteLine(
                            $"Block #{newBlock.Index} created.");

                        await p2pService.SendBroadcastAsync(
                            "Block",
                            newBlock
                        );
                    }
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine(
                        $"Mining error: {ex.Message}");
                }

                break;
            }

        case "3":
            {
                displayService.DisplayChain(blockChainService);
                break;
            }

        case "4":
            {
                blockChainService.Mempool.RemoveExpiredTransactions();

                displayService.DisplayMempool(
                    blockChainService.Mempool);

                break;
            }

        case "5":
            {
                Console.WriteLine(
                    $"Alice ({alicewallet.Address}): " +
                    $"{balanceService.GetBalance(
                        alicewallet.Address,
                        blockChainService.Chain)}");

                Console.WriteLine(
                    $"Bob ({bobwallet.Address}): " +
                    $"{balanceService.GetBalance(
                        bobwallet.Address,
                        blockChainService.Chain)}");

                Console.WriteLine(
                    $"Charlie ({charliewallet.Address}): " +
                    $"{balanceService.GetBalance(
                        charliewallet.Address,
                        blockChainService.Chain)}");

                break;
            }

        case "6":
            {
                bool isValid =
                    blockChainService.IsChainValid();

                Console.WriteLine(
                    $"Is blockchain valid? {isValid}");

                break;
            }

        case "7":
            {
                blockChainService.PrintDifficultyHistory();
                break;
            }

        case "8":
            {
                blockChainService.AuditBlockchain();
                break;
            }

        case "9":
            {
                blockChainService.AuditEconomy(wallets);
                break;
            }

        case "10":
            {
                await p2pService.CheckPeersAsync();
                break;
            }

        case "11":
            {
                blockChainService.PrintMiningStatistics();
                break;
            }

        case "12":
            {
                await p2pService.SyncChainAsync();
                break;
            }

        case "13":
            {
                if (ticketOrderService.Orders.Count > 0)
                {
                    Console.WriteLine(
                        "Демонстрацію вже виконано. " +
                        "Для перевірки замовлень виберіть пункт 14.");

                    break;
                }

                const decimal ticketPrice = 4m;
                const decimal transactionFee = 0.5m;

                try
                {
                    Console.WriteLine(
                        "\n========== TICKET ORDERS DEMO ==========");

                    var fundingBlock =
                        blockChainService.MineBlock(
                            charliewallet.Address
                        );

                    Console.WriteLine(
                        $"Створено блок #{fundingBlock.Index}.");

                    await p2pService.SendBroadcastAsync(
                        "Block",
                        fundingBlock
                    );

                    var firstOrder = ticketOrderService.CreateOrder(
                        ticketPrice,
                        transactionFee,
                        charliewallet,
                        bobwallet
                    );

                    var firstPaymentBlock =
                        blockChainService.MineBlock(
                            charliewallet.Address
                        );

                    Console.WriteLine(
                        $"Платіж першого замовлення потрапив у блок " +
                        $"#{firstPaymentBlock.Index}.");

                    await p2pService.SendBroadcastAsync(
                        "Block",
                        firstPaymentBlock
                    );

                    var secondOrder = ticketOrderService.CreateOrder(
                        ticketPrice,
                        transactionFee,
                        charliewallet,
                        bobwallet
                    );

                    ticketOrderService.CheckOrders();

                    var secondPaymentBlock =
                        blockChainService.MineBlock(
                            charliewallet.Address
                        );

                    Console.WriteLine(
                        $"Другий платіж потрапив у блок " +
                        $"#{secondPaymentBlock.Index}.");

                    await p2pService.SendBroadcastAsync(
                        "Block",
                        secondPaymentBlock
                    );

                    ticketOrderService.CheckOrders();

                    blockChainService.AuditEconomy(wallets);

                    Console.WriteLine(
                        "\n========== DEMO FINISHED ==========");

                    Console.WriteLine(
                        $"Перше замовлення: {firstOrder.TicketNumber}");

                    Console.WriteLine(
                        $"Друге замовлення: {secondOrder.TicketNumber}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"\nПомилка демонстрації: {ex.Message}");
                }

                break;
            }

        case "14":
            {
                ticketOrderService.CheckOrders();
                break;
            }

        case "0":
            {
                Console.WriteLine("Goodbye!");
                return;
            }

        default:
            {
                Console.WriteLine("Invalid option.");
                break;
            }
    }
}
