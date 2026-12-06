using System;
using System.Security.Cryptography;
using System.Text;
using BlockChain.Models;

namespace BlockChain
{
    public class HashingService
    {
        public string ComputerBlockHash(Block block)
        {
            // Формуємо рядок даних блоку для хешування з використанням MerkleRoot (зі скріншота)
            var blockData = $"{block.Index}{block.PrevHash}{block.TimeStamp.ToString("o")}{block.MerkleRoot}{block.Nonce}{block.DifficultyAtMining}";
            return ComputeHash(blockData);
        }

        public string ComputeHash(string input)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = sha256.ComputeHash(bytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }
    }
}