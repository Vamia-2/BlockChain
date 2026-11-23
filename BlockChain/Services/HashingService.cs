using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BlockChain.Models;

namespace BlockChain.Services
{
    public class HashService
    {
        public string ComputeBlockHash(Block block, long nonce)
        {
            var stringTransactionRaw = string.Concat(
                (block.Transactions ?? Enumerable.Empty<Transaction>()).Select(t => t.ToRawString())
            );

            int diff = block.DifficultyAtMining > 0 ? block.DifficultyAtMining : block.Difficulty;

            string raw = $"{block.Index}|{block.PrevHash}|{block.TimeStamp:O}|{block.Data}|{block.Author}|{stringTransactionRaw}|{diff}|{nonce}";
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        public string ComputerBlockHash(Block block)
        {
            return ComputeBlockHash(block, block.Nonce);
        }
    }
}