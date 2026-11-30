using System;
using System.Security.Cryptography;
using System.Text;

namespace BlockChain
{
    public class Block
    {
        public int Index { get; set; }
        public string Data { get; set; } = "";
        public DateTime TimeStamp { get; set; }
        public string PreviousHash { get; set; } = "";
        public string Hash { get; set; } = "";

        // Обчислення хешу з усіх полів блоку (крім самого Hash)
        public string ComputeHash()
        {
            var raw = $"{Index}|{TimeStamp:O}|{Data}|{PreviousHash}";
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(bytes).ToLower();
        }

        public void Print()
        {
            Console.WriteLine($"Index:        {Index}");
            Console.WriteLine($"Data:         {Data}");
            Console.WriteLine($"Timestamp:    {TimeStamp:O}");
            Console.WriteLine($"PreviousHash: {PreviousHash}");
            Console.WriteLine($"Hash:         {Hash}");
            Console.WriteLine(new string('-', 60));
        }
    }
}