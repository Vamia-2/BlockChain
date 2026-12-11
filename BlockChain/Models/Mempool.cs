
using BlockChain.Services;

namespace BlockChain.Models
{
    public class Mempool
    {
        private readonly List<Transaction> _transactions;
        private readonly TransactionService _transactionService;

        public static readonly TimeSpan TransactionLifetime =
            TimeSpan.FromSeconds(60);

        public Mempool(TransactionService transactionService)
        {
            _transactions = new List<Transaction>();
            _transactionService = transactionService;
        }

        public int Count => _transactions.Count;

        public int TotalExpiredTransactions { get; private set; }

        public IReadOnlyList<Transaction> Pending =>
            _transactions.AsReadOnly();

        // Видалення транзакцій, які очікують понад 60 секунд.
        public int RemoveExpiredTransactions()
        {
            var now = DateTime.UtcNow;

            var expired = _transactions
                .Where(t => now - t.Timestamp >= TransactionLifetime)
                .ToList();

            if (expired.Count == 0)
                return 0;

            var expiredIds = new HashSet<string>(
                expired.Select(t => t.Id)
            );

            _transactions.RemoveAll(
                t => expiredIds.Contains(t.Id)
            );

            TotalExpiredTransactions += expired.Count;

            Console.WriteLine(
                $"Mempool: видалено прострочених транзакцій: {expired.Count}."
            );

            return expired.Count;
        }

        // Додавання транзакції.
        public (bool isValid, string errorMessage) AddTransaction(
            Transaction transaction)
        {
            // Спочатку очищаємо Mempool.
            RemoveExpiredTransactions();

            var validationResult =
                _transactionService.ValidateTransaction(transaction);

            if (!validationResult.isValid)
                return (false, validationResult.errorMessage);

            if (_transactions.Any(t => t.Id == transaction.Id))
            {
                return (
                    false,
                    "Transaction already exists in the mempool."
                );
            }

            _transactions.Add(transaction);

            return (true, null);
        }

        public List<Transaction> PeekTransactions(int max)
        {
            return _transactions
                .OrderByDescending(order => order.Fee)
                .Take(max)
                .ToList();
        }

        public void RemoveTransactions(List<Transaction> transactions)
        {
            var idsToRemove = new HashSet<string>(
                transactions.Select(t => t.Id)
            );

            _transactions.RemoveAll(
                t => idsToRemove.Contains(t.Id)
            );
        }
    }
}
