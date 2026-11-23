using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using BlockChain.Models;

namespace BlockChain.Services
{
    public class MiningService
    {
        private readonly HashService _hashService = new();

        // Звичайний (однопотоковий) майнінг для MyBlockChain
        public void MineBlock(Block block, int difficulty)
        {
            MineSingleThread(block, difficulty);
        }

        // Звичайний (однопотоковий) майнінг із заміром часу
        public void MineSingleThread(Block block, int difficulty)
        {
            string target = new string('0', difficulty);
            block.DifficultyAtMining = difficulty;
            block.Difficulty = difficulty;
            long nonce = 0;

            var sw = Stopwatch.StartNew();
            while (true)
            {
                string hash = _hashService.ComputeBlockHash(block, nonce);
                if (hash.StartsWith(target))
                {
                    sw.Stop();
                    block.Nonce = nonce;
                    block.Hash = hash;
                    block.MiningTimeMs = sw.Elapsed.TotalMilliseconds;
                    block.MiningDuraction = (decimal)sw.Elapsed.TotalSeconds;
                    return;
                }
                nonce++;
            }
        }

        // Асинхронний майнінг (не блокує викликаючий потік, підтримує скасування)
        public async Task MineAsync(Block block, int difficulty, CancellationToken cancellationToken = default)
        {
            string target = new string('0', difficulty);
            block.DifficultyAtMining = difficulty;
            block.Difficulty = difficulty;

            await Task.Run(() =>
            {
                long nonce = 0;
                var sw = Stopwatch.StartNew();

                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    string hash = _hashService.ComputeBlockHash(block, nonce);
                    if (hash.StartsWith(target))
                    {
                        sw.Stop();
                        block.Nonce = nonce;
                        block.Hash = hash;
                        block.MiningTimeMs = sw.Elapsed.TotalMilliseconds;
                        block.MiningDuraction = (decimal)sw.Elapsed.TotalSeconds;
                        return;
                    }

                    nonce++;
                }
            }, cancellationToken);
        }

        // Багатопотоковий майнінг: кожен потік перевіряє свої Nonce,
        // а коли хеш знайдено — решта зупиняються через CancellationTokenSource
        public async Task MineParallelAsync(
            Block block,
            int difficulty,
            int? threadCount = null,
            CancellationToken cancellationToken = default)
        {
            int workers = Math.Max(1, threadCount ?? Environment.ProcessorCount);
            string target = new string('0', difficulty);
            block.DifficultyAtMining = difficulty;
            block.Difficulty = difficulty;

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            object lockObj = new();
            bool found = false;
            long winningNonce = 0;
            string winningHash = "";

            var sw = Stopwatch.StartNew();
            Task[] tasks = new Task[workers];

            for (int workerId = 0; workerId < workers; workerId++)
            {
                int localId = workerId;

                tasks[workerId] = Task.Run(() =>
                {
                    long localNonce = localId;

                    while (!cts.Token.IsCancellationRequested)
                    {
                        string hash = _hashService.ComputeBlockHash(block, localNonce);

                        if (hash.StartsWith(target))
                        {
                            lock (lockObj)
                            {
                                if (!found)
                                {
                                    found = true;
                                    winningNonce = localNonce;
                                    winningHash = hash;
                                    cts.Cancel();
                                }
                            }
                            return;
                        }

                        localNonce += workers;
                    }
                }, cts.Token);
            }

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                
            }

            sw.Stop();

            if (found)
            {
                block.Nonce = winningNonce;
                block.Hash = winningHash;
                block.MiningTimeMs = sw.Elapsed.TotalMilliseconds;
                block.MiningDuraction = (decimal)sw.Elapsed.TotalSeconds;
            }
        }
    }
}