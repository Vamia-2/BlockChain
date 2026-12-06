using System.Text;

namespace BlockChain.Models
{
    public class Transaction
    {
        // Id транзакції
        public string Id { get; set; }
        // Відправник транзакції
        public string From { get; set; }
        // Отримувач транзакції
        public string To { get; set; }
        // Сума транзакції
        public decimal Amount { get; set; }
        // Дата та час створення транзакції
        public DateTime Timestamp { get; set; }
        // Публічний ключ відправника транзакції
        public byte[] PublicKey { get; set; }
        // Підпис транзакції, створений відправником за допомогою приватного ключа
        public byte[] Signature { get; set; }
        // Властивість, що вказує, чи є транзакція coinbase (створена як винагорода за майнінг блоку)
        public bool IsCoinbase { get; set; }

        public Transaction(string from, string to, decimal amount, byte[] publicKey)
        {
            Id = Guid.NewGuid().ToString();
            From = from;
            To = to;
            Amount = amount;
            PublicKey = publicKey;
            Timestamp = DateTime.Now;
            IsCoinbase = false;
        }

        // Статичний метод для створення coinbase транзакції, яка використовується для винагороди майнера за додавання нового блоку до блокчейну
        public static Transaction CreateCoinbaseTransaction(string minerAddress, decimal amount)
        {
            var tx = new Transaction("COINBASE", minerAddress, amount, null);
            tx.IsCoinbase = true;
            return tx;
        }

        public byte[] GetDataToSign()
        {
            var rawData = $"{Id}{From}{To}{Amount}{Timestamp:O}";
            return Encoding.UTF8.GetBytes(rawData);
        }

        public string ToRawString()
        {
            return $"{Id}{From}{To}{Amount}{Timestamp:O}{IsCoinbase}";
        }

        public override string ToString()
        {
            return $"[{Id[..8]}...] From: {From} -> To: {To} | Amount: {Amount} {(IsCoinbase ? "(COINBASE)" : "")}";
        }
    }
}