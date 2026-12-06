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

            if (transaction.Fee < 0)
            {
                return (false, "Transaction fee cannot be negative.");
            }

            if (transaction.PublicKey == null || transaction.PublicKey.Length == 0)
            {
                return (false, "Public key is required.");
            }

            if (transaction.Signature == null || transaction.Signature.Length == 0)
            {
                return (false, "Signature is required.");
            }

            if (!_walletService.VerifySignature(transaction.GetDataToSign(), transaction.Signature, transaction.PublicKey))
            {
                return (false, "Invalid signature.");
            }

            return (true, string.Empty);
        }

        public (bool isValid, string errorMessage) ValidateBalance(Transaction transaction, List<Block> chain, List<Transaction> mempool)
        {
            if (transaction.IsCoinbase)
            {
                return (true, string.Empty);
            }

            decimal totalRequired = transaction.Amount + transaction.Fee;
            if (!_balanceService.HasSufficientBalance(transaction.From, totalRequired, chain, mempool, transaction.Id))
            {
                return (false, "Insufficient balance for the transaction (amount + fee).");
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