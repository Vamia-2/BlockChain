using System;
using System.Collections.Generic;
using System.Linq;
using BlockChain.Models;

namespace BlockChain.Services
{
    public class TicketOrderService
    {
        private readonly MyBlockChain _blockChain;
        private readonly TransactionService _transactionService;

        private readonly List<TicketOrder> _orders = new();

        private int _nextTicketNumber = 1;

        public IReadOnlyList<TicketOrder> Orders => _orders;

        public TicketOrderService(
            MyBlockChain blockChain,
            TransactionService transactionService)
        {
            _blockChain = blockChain;
            _transactionService = transactionService;
        }

        public TicketOrder CreateOrder(
            decimal price,
            decimal fee,
            Wallet buyer,
            Wallet cashier)
        {
            var transaction = _transactionService.CreateTransaction(
                buyer.Address,
                cashier.Address,
                price,
                fee,
                buyer
            );

            var balanceCheck =
                _transactionService.ValidateTransactionBalance(
                    transaction,
                    _blockChain.Chain,
                    _blockChain.Mempool.Pending.ToList()
                );

            if (!balanceCheck.isValid)
            {
                throw new InvalidOperationException(
                    balanceCheck.errorMessage
                );
            }

            var addResult =
                _blockChain.Mempool.AddTransaction(transaction);

            if (!addResult.isValid)
            {
                throw new InvalidOperationException(
                    addResult.errorMessage
                );
            }

            var order = new TicketOrder(
                transaction.Id,
                price,
                fee,
                buyer.Address,
                cashier.Address
            );

            _orders.Add(order);

            Console.WriteLine("\nЗамовлення створено!");
            Console.WriteLine($"ID платежу: {order.TransactionId}");
            Console.WriteLine($"Ціна квитка: {order.Price}");
            Console.WriteLine($"Комісія: {order.Fee}");
            Console.WriteLine($"Статус: {order.Status}");

            return order;
        }

        public void CheckOrders()
        {
            Console.WriteLine("\n========== ПЕРЕВІРКА ЗАМОВЛЕНЬ ==========");

            if (_orders.Count == 0)
            {
                Console.WriteLine("Замовлень поки немає.");
                return;
            }

            var confirmedTransactions = _blockChain.Chain
                .SelectMany(block => block.Transactions)
                .Where(tx => !tx.IsCoinbase)
                .ToList();

            var pendingTransactions = _blockChain.Mempool.Pending
                .ToList();

            foreach (var order in _orders)
            {
                bool isConfirmed = confirmedTransactions.Any(
                    tx => tx.Id == order.TransactionId
                );

                bool isPending = pendingTransactions.Any(
                    tx => tx.Id == order.TransactionId
                );

                if (isConfirmed)
                {
                    order.Status = "Оплачено";

                    if (string.IsNullOrEmpty(order.TicketNumber))
                    {
                        order.TicketNumber =
                            $"TICKET-{_nextTicketNumber:D3}";

                        _nextTicketNumber++;
                    }
                }
                else if (isPending)
                {
                    order.Status = "Очікує підтвердження";
                }
                else
                {
                    order.Status = "Платіж не знайдено";
                }

                Console.WriteLine("\n------------------------------------");
                Console.WriteLine($"ID платежу: {order.TransactionId}");
                Console.WriteLine($"Ціна: {order.Price}");
                Console.WriteLine($"Статус: {order.Status}");

                if (order.TicketNumber != null)
                {
                    Console.WriteLine(
                        $"Номер квитка: {order.TicketNumber}"
                    );
                }
                else
                {
                    Console.WriteLine("Номер квитка: ще не виданий");
                }
            }

            Console.WriteLine("\n=========================================");
        }
    }
}