//using BlockChain.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BlockChain
{
    public class MyBlockChain
    {
        public List<Block> Chain { get; } = new();

        // Рівень 1: додавання блоку
        public void AddBlock(string data)
        {
            var block = new Block
            {
                Index = Chain.Count,
                Data = data,
                TimeStamp = DateTime.UtcNow,
                PreviousHash = Chain.Count == 0 ? "0" : Chain[^1].Hash
            };
            block.Hash = block.ComputeHash();
            Chain.Add(block);
        }

        // Рівень 1: вивід усього ланцюга
        public void PrintChain()
        {
            Console.WriteLine("\n========== BLOCKCHAIN ==========");
            foreach (var block in Chain)
                block.Print();
        }

        // Рівень 2: пошук за Index
        public Block? FindByIndex(int index) =>
            Chain.FirstOrDefault(b => b.Index == index);

        // Рівень 2: пошук за текстом у Data
        public List<Block> SearchByData(string text) =>
            Chain.Where(b => b.Data.Contains(text, StringComparison.OrdinalIgnoreCase))
                 .ToList();

        // Рівень 3: перевірка; повертає номер першого неправильного блоку
        public bool IsValid(out int firstInvalidIndex)
        {
            firstInvalidIndex = -1;

            for (int i = 0; i < Chain.Count; i++)
            {
                var current = Chain[i];

                // Перевірка Hash
                if (current.Hash != current.ComputeHash())
                {
                    firstInvalidIndex = current.Index;
                    return false;
                }

                // Перевірка зв'язку через PreviousHash
                var expectedPrev = i == 0 ? "0" : Chain[i - 1].Hash;
                if (current.PreviousHash != expectedPrev)
                {
                    firstInvalidIndex = current.Index;
                    return false;
                }
            }

            return true;
        }
    }
}