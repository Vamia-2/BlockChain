using BlockChain.Models;

namespace BlockChain.Services
{
    public class TransactionService
    {
        private readonly WalletService _walletService = new WalletService();
        private readonly BalanceService _balanceService = new BalanceService();

        // Створення транзакції з комісією та миттєвою валідацією (Блок 5)
        public Transaction CreateTransaction(string from, string to, decimal amount, decimal fee, Wallet wallet)
        {
            var tx = new Transaction(from, to, amount, wallet.PublicKey, fee);
            tx.Signature = wallet.Sign(tx.GetDataToSign());

            var validationResult = ValidateTransaction(tx);
            if (!validationResult.isValid)
            {
                throw new ArgumentException(validationResult.errorMessage);
            }

            return tx;
        }

        public (bool isValid, string errorMessage) ValidateTransaction(Transaction transaction)
        {
            if (transaction.IsCoinbase)
            {
                return (true, string.Empty);
            }

            if (string.IsNullOrWhiteSpace(transaction.From))
            {
                return (false, "Sender address is required.");
            }

            if (string.IsNullOrWhiteSpace(transaction.To))
            {
                return (false, "Recipient address is required.");
            }

            if (transaction.Amount <= 0)
            {
                return (false, "Transaction amount must be greater than zero.");
            }

            // (Скріншот 2)
            if (transaction.Fee < 0)
            {
                return (false, "Transaction fee cannot be negative.");
            }

            // (Скріншот 2)
            if (transaction.Amount + transaction.Fee > decimal.MaxValue)
            {
                return (false, "Transaction amount and fee exceed maximum allowed value.");
            }

            if (transaction.PublicKey == null || transaction.PublicKey.Length == 0)
            {
                return (false, "Public key is required.");
            }

            if (transaction.Signature == null || transaction.Signature.Length == 0)
            {
                return (false, "Signature is required.");
            }

            // (Скріншот 3)
            if (!_walletService.VerifySignature(transaction.GetDataToSign(), transaction.Signature, transaction.PublicKey))
            {
                return (false, "Invalid signature.");
            }

            // (Скріншот 3: додано перевірку From)
            if (!WalletService.IsValidAddress(transaction.From))
            {
                return (false, "Invalid sender address.");
            }

            // (Скріншот 3)
            if (!WalletService.IsValidAddress(transaction.To))
            {
                return (false, "Invalid recipient address.");
            }

            // (Скріншот 3)
            if (_walletService.GetAddress(transaction.PublicKey) != transaction.From)
            {
                return (false, "Public key does not match sender address.");
            }

            return (true, string.Empty);
        }

        // (Скріншот 1, пункт 1)
        public (bool isValid, string errorMessage) ValidateTransactionBalance(Transaction transaction, List<Block> chain, List<Transaction> mempool)
        {
            var validationResult = ValidateTransaction(transaction);

            if (!validationResult.isValid)
            {
                return validationResult;
            }

            if (!_balanceService.HasSufficientBalance(transaction.From, transaction.Amount + transaction.Fee, chain, mempool))
            {
                return (false, "Insufficient balance for the transaction.");
            }

            return (true, string.Empty);
        }

        // (Скріншот 2: залишено також ValidateBalance, оскільки ти викликаєш його в Program.cs)
        public (bool isValid, string errorMessage) ValidateBalance(Transaction transaction, List<Block> chain, List<Transaction> mempool)
        {
            if (transaction.IsCoinbase)
            {
                return (true, string.Empty);
            }

            if (!_balanceService.HasSufficientBalance(transaction.From, transaction.Amount + transaction.Fee, chain, mempool))
            {
                return (false, "Insufficient balance for the transaction.");
            }

            var validationResult = ValidateTransaction(transaction);
            if (!validationResult.isValid)
            {
                return validationResult;
            }

            return (true, string.Empty);
        }
    }
}