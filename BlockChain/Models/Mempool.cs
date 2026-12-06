using BlockChain.Services;

namespace BlockChain.Models
{
    public class Mempool
    {
        // Колекція для зберігання транзакцій, які ще не були додані до блоку
        private readonly List<Transaction> _transactions;
        // Сервіс для роботи з транзакціями, який використовується для перевірки валідності транзакцій перед додаванням їх до мемпулу
        private readonly TransactionService _transactionService;

        public Mempool(TransactionService transactionService)
        {
            _transactions = new List<Transaction>();
            _transactionService = transactionService;
        }

        // Кількість транзакцій у мемпулі
        public int Count => _transactions.Count;

        // Повертає список транзакцій у мемпулі у вигляді IReadOnlyList, щоб запобігти зміні колекції ззовні
        public IReadOnlyList<Transaction> Pending => _transactions.AsReadOnly();

        // Метод для додавання транзакції до мемпулу
        public (bool isValid, string errorMessage) AddTransaction(Transaction transaction)
        {
            // Перевірка валідності транзакції перед додаванням її до мемпулу
            var validationResult = _transactionService.ValidateTransaction(transaction);
            if (!validationResult.isValid)
            {
                return (false, validationResult.errorMessage);
            }

            if (_transactions.Any(t => t.Id == transaction.Id))
            {
                return (false, "Transaction already exists in the mempool.");
            }

            // Додавання транзакції до мемпулу
            _transactions.Add(transaction);
            return (true, null);
        }

        // Метод для отримання певної кількості транзакцій з мемпулу з сортуванням за комісією (Блок 2)
        public List<Transaction> PeekTransactions(int max)
        {
            return _transactions.OrderByDescending(order => order.Fee).Take(max).ToList();
        }

        // Метод для видалення транзакцій з мемпулу після того, як вони були додані до блоку
        public void RemoveTransactions(List<Transaction> transactions)
        {
            var idsToRemove = new HashSet<string>(transactions.Select(t => t.Id));
            _transactions.RemoveAll(t => idsToRemove.Contains(t.Id));
        }
    }
}