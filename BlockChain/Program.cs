using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BlockChain.Models;
using BlockChain.Services;

var miningService = new MiningService();
var chain = new List<Block>
{
    new Block
    {
        Index = 0,
        Data = "Genesis Block",
        PrevHash = "0",
        Hash = "0",
        TimeStamp = DateTime.UtcNow,
        Difficulty = 0
    }
};

while (true)
{
    Console.WriteLine("\n=== ASYNC & PARALLEL MINING ===");
    Console.WriteLine("1. Async mining (program stays responsive, 'C' to cancel)");
    Console.WriteLine("2. Parallel mining (multi-threaded)");
    Console.WriteLine("3. Compare single-threaded vs parallel (same difficulty)");
    Console.WriteLine("4. Exit");
    Console.Write("Choice: ");
    string? choice = Console.ReadLine();

    switch (choice)
    {
        case "1":
            {
                int diff = ReadDifficulty();
                var block = CreateNextBlock(chain, "Async block");
                using var cts = new CancellationTokenSource();

                var task = miningService.MineAsync(block, diff, cts.Token);
                Console.WriteLine("Mining asynchronously... Press 'S' for status or 'C' to cancel.");

                while (!task.IsCompleted)
                {
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true).Key;
                        if (key == ConsoleKey.C)
                        {
                            cts.Cancel();
                            Console.WriteLine("Cancelling...");
                        }
                        else if (key == ConsoleKey.S)
                        {
                            Console.WriteLine("Program is responsive; mining is still running...");
                        }
                    }
                    await Task.Delay(100);
                }

                try
                {
                    await task;
                    chain.Add(block);
                    Console.WriteLine($"Done! Block #{block.Index} | Nonce: {block.Nonce} | Time: {block.MiningTimeMs:F2} ms | Hash: {block.Hash}");
                }
                catch (OperationCanceledException)
                {
                    Console.WriteLine("Mining cancelled.");
                }
                break;
            }

        case "2":
            {
                int diff = ReadDifficulty();
                int workers = Environment.ProcessorCount;
                var block = CreateNextBlock(chain, "Parallel block");

                Console.WriteLine($"Mining in parallel with {workers} threads...");
                await miningService.MineParallelAsync(block, diff, workers);
                chain.Add(block);

                Console.WriteLine($"Done! Block #{block.Index} | Nonce: {block.Nonce} | Time: {block.MiningTimeMs:F2} ms | Hash: {block.Hash}");
                break;
            }

        case "3":
            {
                int diff = ReadDifficulty();
                int runs = ReadRuns();
                int workers = Environment.ProcessorCount;

                double singleSum = 0;
                double parallelSum = 0;

                Console.WriteLine($"\nComparing at Difficulty = {diff}, Runs = {runs}, Parallel threads = {workers}:");

                for (int i = 1; i <= runs; i++)
                {
                    var singleBlock = new Block
                    {
                        Index = i,
                        Data = $"Single #{i}",
                        PrevHash = "0",
                        TimeStamp = DateTime.UtcNow
                    };
                    miningService.MineSingleThread(singleBlock, diff);
                    singleSum += singleBlock.MiningTimeMs;

                    var parallelBlock = new Block
                    {
                        Index = i,
                        Data = $"Parallel #{i}",
                        PrevHash = "0",
                        TimeStamp = DateTime.UtcNow
                    };
                    await miningService.MineParallelAsync(parallelBlock, diff, workers);
                    parallelSum += parallelBlock.MiningTimeMs;

                    Console.WriteLine(
                        $"Run {i}: Single = {singleBlock.MiningTimeMs:F2} ms (Nonce {singleBlock.Nonce}) | " +
                        $"Parallel = {parallelBlock.MiningTimeMs:F2} ms (Nonce {parallelBlock.Nonce})");
                }

                double singleAvg = singleSum / runs;
                double parallelAvg = parallelSum / runs;

                Console.WriteLine($"\nAverage single-threaded: {singleAvg:F2} ms");
                Console.WriteLine($"Average parallel:        {parallelAvg:F2} ms");

                if (parallelAvg < singleAvg)
                    Console.WriteLine($"Speedup achieved: {singleAvg / parallelAvg:F2}x faster.");
                else
                    Console.WriteLine("No speedup achieved on this run/difficulty.");
                break;
            }

        case "4":
            return;
    }
}

static Block CreateNextBlock(List<Block> chain, string data)
{
    var prev = chain[^1];
    return new Block
    {
        Index = prev.Index + 1,
        Data = data,
        PrevHash = prev.Hash,
        TimeStamp = DateTime.UtcNow
    };
}

static int ReadDifficulty()
{
    Console.Write("Difficulty (number of leading zeros, e.g. 4 or 5): ");
    return int.TryParse(Console.ReadLine(), out int d) && d >= 1 ? d : 4;
}

static int ReadRuns()
{
    Console.Write("Number of comparison runs (e.g. 5): ");
    return int.TryParse(Console.ReadLine(), out int r) && r >= 1 ? r : 5;
}