
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using BlockChain;
using BlockChain.Models;

namespace BlockChain.Services
{
    public class P2pService
    {
        private readonly MyBlockChain _blockChain;
        private readonly TcpListener _listener;
        private readonly TransactionService _transactionService;

        private readonly List<(string Ip, int Port)> _peers = new();
        private readonly object _peersLock = new();

        public P2pService(MyBlockChain blockChain, int port)
        {
            _blockChain = blockChain;
            _listener = new TcpListener(IPAddress.Any, port);
            _transactionService = new TransactionService();
        }

        public void AddPeer(string ip, int port)
        {
            lock (_peersLock)
            {
                if (!_peers.Contains((ip, port)))
                    _peers.Add((ip, port));
            }
        }

        public void AddPeer(string ip, string port)
        {
            if (int.TryParse(port, out int parsedPort))
                AddPeer(ip, parsedPort);
            else
                throw new ArgumentException("Invalid port.");
        }

        private async Task SendMessageAsync<T>(
            string type,
            T data,
            string ipAddress,
            int port)
        {
            var message = new NetworkMessage
            {
                Type = type,
                Data = JsonSerializer.SerializeToElement(data)
            };

            string jsonData = JsonSerializer.Serialize(message);

            using var client = new TcpClient();
            using var timeout =
                new CancellationTokenSource(TimeSpan.FromSeconds(10));

            await client.ConnectAsync(ipAddress, port, timeout.Token);

            using var stream = client.GetStream();

            using var writer = new StreamWriter(
                stream,
                Encoding.UTF8,
                leaveOpen: true)
            {
                AutoFlush = true
            };

            using var reader = new StreamReader(
                stream,
                Encoding.UTF8,
                leaveOpen: true);

            await writer.WriteLineAsync(jsonData);

            string? responseJson =
                await reader.ReadLineAsync(timeout.Token);

            if (string.IsNullOrWhiteSpace(responseJson))
                return;

            var responseMessage =
                JsonSerializer.Deserialize<NetworkMessage>(responseJson);

            if (responseMessage != null)
                ProcessMessage(responseMessage);
        }

        public async Task SyncChainAsync()
        {
            List<(string Ip, int Port)> peers;

            lock (_peersLock)
                peers = _peers.ToList();

            if (peers.Count == 0)
            {
                Console.WriteLine("No peers registered.");
                return;
            }

            foreach (var peer in peers)
            {
                try
                {
                    Console.WriteLine(
                        $"Requesting chain from {peer.Ip}:{peer.Port}...");

                    await SendMessageAsync(
                        "GET_CHAIN",
                        string.Empty,
                        peer.Ip,
                        peer.Port);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"Failed to sync with {peer.Ip}:{peer.Port}: {ex.Message}");
                }
            }
        }

        public async Task CheckPeersAsync()
        {
            List<(string Ip, int Port)> peers;

            lock (_peersLock)
                peers = _peers.ToList();

            Console.WriteLine("\n========== PEER STATUS ==========");

            if (peers.Count == 0)
            {
                Console.WriteLine("No peers registered.");
                return;
            }

            foreach (var peer in peers)
                await CheckPeerAsync(peer.Ip, peer.Port);

            Console.WriteLine("=================================\n");
        }

        private async Task CheckPeerAsync(string ip, int port)
        {
            using var client = new TcpClient();
            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var timeout =
                    new CancellationTokenSource(TimeSpan.FromSeconds(3));

                await client.ConnectAsync(ip, port, timeout.Token);

                using var stream = client.GetStream();
                using var reader = new StreamReader(
                    stream,
                    Encoding.UTF8,
                    leaveOpen: true);
                using var writer = new StreamWriter(
                    stream,
                    Encoding.UTF8,
                    leaveOpen: true)
                {
                    AutoFlush = true
                };

                string pingId = Guid.NewGuid().ToString();

                var pingMessage = new NetworkMessage
                {
                    Type = "PING",
                    Data = JsonSerializer.SerializeToElement(pingId)
                };

                await writer.WriteLineAsync(
                    JsonSerializer.Serialize(pingMessage));

                string? response = await reader.ReadLineAsync(timeout.Token);
                stopwatch.Stop();

                if (string.IsNullOrWhiteSpace(response))
                {
                    Console.WriteLine(
                        $"{ip}:{port} - OFFLINE (empty response)");
                    return;
                }

                var pongMessage =
                    JsonSerializer.Deserialize<NetworkMessage>(response);

                if (pongMessage == null ||
                    pongMessage.Type != "PONG" ||
                    pongMessage.Data.GetString() != pingId)
                {
                    Console.WriteLine(
                        $"{ip}:{port} - OFFLINE (invalid response)");
                    return;
                }

                Console.WriteLine(
                    $"{ip}:{port} - ONLINE | " +
                    $"Response time: {stopwatch.ElapsedMilliseconds} ms");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine(
                    $"{ip}:{port} - OFFLINE (timeout: 3 seconds)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ip}:{port} - OFFLINE ({ex.Message})");
            }
        }

        private NetworkMessage? ProcessMessage(NetworkMessage networkMessage)
        {
            switch (networkMessage.Type)
            {
                case "PING":
                    Console.WriteLine("Received PING.");

                    Console.WriteLine("Sending PONG.");
                    return new NetworkMessage
                    {
                        Type = "PONG",
                        Data = networkMessage.Data
                    };

                case "PONG":
                    Console.WriteLine("Received PONG.");
                    return null;

                case "TRANSACTION":
                    return HandleTransaction(networkMessage.Data);

                case "TRANSACTION_ACK":
                    HandleTransactionAck(networkMessage.Data);
                    return null;

                case "Block":
                    return HandleBlock(networkMessage.Data);

                case "BLOCK_ACK":
                    Console.WriteLine("Received BLOCK_ACK.");
                    return null;

                case "GET_CHAIN":
                    Console.WriteLine("Received GET_CHAIN.");

                    JsonElement chainData;

                    lock (_blockChain)
                    {
                        chainData =
                            JsonSerializer.SerializeToElement(_blockChain.Chain);
                    }

                    return new NetworkMessage
                    {
                        Type = "CHAIN",
                        Data = chainData
                    };

                case "CHAIN":
                    HandleChain(networkMessage.Data);
                    return null;

                default:
                    Console.WriteLine(
                        $"Unknown message type: {networkMessage.Type}");
                    return null;
            }
        }

        private NetworkMessage HandleTransaction(JsonElement data)
        {
            string txId = string.Empty;
            bool accepted = false;
            string error = string.Empty;

            try
            {
                var transaction = data.Deserialize<Transaction>();

                if (transaction == null)
                {
                    error = "Не вдалося прочитати транзакцію.";
                }
                else
                {
                    txId = transaction.Id;

                    if (transaction.IsCoinbase)
                    {
                        error = "Coinbase-транзакції не передаються через цей механізм.";
                    }
                    else
                    {
                        lock (_blockChain)
                        {
                            bool alreadyInChain = _blockChain.Chain
                                .SelectMany(block => block.Transactions)
                                .Any(tx => tx.Id == transaction.Id);

                            if (alreadyInChain)
                            {
                                error = "Транзакція вже є у блокчейні.";
                            }
                            else
                            {
                                var balanceCheck =
                                    _transactionService.ValidateTransactionBalance(
                                        transaction,
                                        _blockChain.Chain,
                                        _blockChain.Mempool.Pending.ToList());

                                if (!balanceCheck.isValid)
                                {
                                    error = balanceCheck.errorMessage;
                                }
                                else
                                {
                                    var addResult =
                                        _blockChain.Mempool.AddTransaction(transaction);

                                    accepted = addResult.isValid;
                                    error = addResult.errorMessage ?? string.Empty;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            if (accepted)
            {
                Console.WriteLine(
                    $"Received transaction TxId: {txId}");
                Console.WriteLine(
                    $"Transaction {txId} added to local Mempool.");
            }
            else
            {
                Console.WriteLine(
                    $"Transaction {txId} rejected: {error}");
            }

            return new NetworkMessage
            {
                Type = "TRANSACTION_ACK",
                Data = JsonSerializer.SerializeToElement(new
                {
                    TxId = txId,
                    Accepted = accepted,
                    Error = error
                })
            };
        }

        private void HandleTransactionAck(JsonElement data)
        {
            try
            {
                string txId = data.TryGetProperty("TxId", out var idElement)
                    ? idElement.GetString() ?? string.Empty
                    : string.Empty;

                bool accepted =
                    data.TryGetProperty("Accepted", out var acceptedElement) &&
                    acceptedElement.GetBoolean();

                string error = data.TryGetProperty("Error", out var errorElement)
                    ? errorElement.GetString() ?? string.Empty
                    : string.Empty;

                if (accepted)
                {
                    Console.WriteLine(
                        $"Peer підтвердив отримання транзакції {txId}.");
                }
                else
                {
                    Console.WriteLine(
                        $"Peer відхилив транзакцію {txId}: {error}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Не вдалося прочитати підтвердження транзакції: {ex.Message}");
            }
        }

        private NetworkMessage HandleBlock(JsonElement data)
        {
            bool accepted = false;
            int blockIndex = -1;

            try
            {
                var block = data.Deserialize<Block>();

                if (block != null)
                {
                    blockIndex = block.Index;

                    lock (_blockChain)
                        accepted = _blockChain.TryAddBlock(block);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка обробки блока: {ex.Message}");
            }

            Console.WriteLine(
                accepted
                    ? $"Received and accepted block #{blockIndex}."
                    : $"Block #{blockIndex} was rejected.");

            return new NetworkMessage
            {
                Type = "BLOCK_ACK",
                Data = JsonSerializer.SerializeToElement(new
                {
                    BlockIndex = blockIndex,
                    Accepted = accepted
                })
            };
        }

        private void HandleChain(JsonElement data)
        {
            var newChain = data.Deserialize<List<Block>>();

            if (newChain == null)
                return;

            bool replaced;

            lock (_blockChain)
                replaced = _blockChain.TryReplaceChain(newChain);

            Console.WriteLine(
                replaced
                    ? $"Chain replaced with a longer chain ({newChain.Count} blocks)."
                    : "Received chain was not accepted " +
                      "(not longer, not enough work, or invalid).");
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            {
                try
                {
                    using var stream = client.GetStream();
                    using var reader = new StreamReader(
                        stream,
                        Encoding.UTF8,
                        leaveOpen: true);
                    using var writer = new StreamWriter(
                        stream,
                        Encoding.UTF8,
                        leaveOpen: true)
                    {
                        AutoFlush = true
                    };

                    string? jsonData = await reader.ReadLineAsync();

                    if (string.IsNullOrWhiteSpace(jsonData))
                        return;

                    var message =
                        JsonSerializer.Deserialize<NetworkMessage>(jsonData);

                    if (message != null)
                    {
                        var response = ProcessMessage(message);

                        if (response != null)
                        {
                            await writer.WriteLineAsync(
                                JsonSerializer.Serialize(response));
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"P2P error: {ex.Message}");
                }
            }
        }

        private async Task ListenAsync()
        {
            while (true)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    _ = Task.Run(() => HandleClientAsync(client));
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Listener error: {ex.Message}");
                }
            }
        }

        public void StartListening()
        {
            _listener.Start();
            Console.WriteLine("P2P listener started.");
            _ = Task.Run(ListenAsync);
        }

        public Task SendBlockAsync(
            Block block,
            string ipAddress,
            int port)
        {
            return SendMessageAsync("Block", block, ipAddress, port);
        }

        public async Task SendBroadcastAsync<T>(string type, T data)
        {
            List<(string Ip, int Port)> peers;

            lock (_peersLock)
                peers = _peers.ToList();

            foreach (var peer in peers)
            {
                try
                {
                    await SendMessageAsync(type, data, peer.Ip, peer.Port);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"Failed to send to {peer.Ip}:{peer.Port}: {ex.Message}");
                }
            }
        }
    }
}
