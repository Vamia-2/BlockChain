using BlockChain.Models;

namespace BlockChain.Services
{
    public class BalanceService
    {
        // Метод для отримання балансу певної адреси на основі списку блоків у блокчейні
        public decimal GetBalance(string address, List<Block> chain)
        {
            decimal balance = 0; // Ініціалізуємо баланс на 0
            foreach (var block in chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    if (transaction.From == address)
                    {
                        balance -= transaction.Amount; // Якщо адреса є відправником, зменшуємо баланс на суму транзакції
                    }
                    if (transaction.To == address)
                    {
                        balance += transaction.Amount; // Якщо адреса є отримувачем, збільшуємо баланс на суму транзакції
                    }
                }
            }
            return balance;
        }

        // Метод для перевірки, чи має певна адреса достатньо балансу для здійснення транзакції
        public bool HasSufficientBalance(string address, decimal amount, List<Block> chain, List<Transaction> mempool, string? excludeTransactionId = null)
        {
            var balance = GetBalance(address, chain);

            foreach (var transaction in mempool)
            {
                // Не віднімаємо ту саму транзакцію, яку зараз валідуємо!
                if (transaction.Id == excludeTransactionId)
                {
                    continue;
                }

                if (transaction.From == address)
                {
                    balance -= transaction.Amount;
                }
            }

            return balance >= amount;
        }
    }
}