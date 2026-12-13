using System.Text.Json;
using BlockChain.Models;

namespace BlockChain.Services
{
    public class NodeStateSnapshot
    {
        public List<Block> Chain { get; set; } = new();
        public List<Transaction> Mempool { get; set; } = new();
        public List<Wallet> Wallets { get; set; } = new();
        public string? ActiveWalletAddress { get; set; }
        public List<PeerInfo> Peers { get; set; } = new();
    }

    public class StorageService
    {
        private readonly string _directory;
        private readonly string _stateFilePath;
        private readonly object _fileLock = new();

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true
        };

        public StorageService(int port)
        {
            _directory = Path.Combine(AppContext.BaseDirectory, $"node_data_{port}");
            Directory.CreateDirectory(_directory);
            _stateFilePath = Path.Combine(_directory, "node_state.json");
        }

        public string DataDirectory => _directory;

        public void SaveState(NodeStateSnapshot state)
        {
            lock (_fileLock)
            {
                try
                {
                    string tempPath = _stateFilePath + ".tmp";
                    string json = JsonSerializer.Serialize(state, _jsonOptions);
                    File.WriteAllText(tempPath, json);
                    File.Move(tempPath, _stateFilePath, overwrite: true);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Storage] Помилка збереження стану: {ex.Message}");
                }
            }
        }

        public NodeStateSnapshot? LoadState()
        {
            lock (_fileLock)
            {
                if (!File.Exists(_stateFilePath))
                {
                    Console.WriteLine("[Storage] Файл попереднього стану не знайдено. Ініціалізація нової ноди.");
                    return null;
                }

                try
                {
                    string json = File.ReadAllText(_stateFilePath);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        Console.WriteLine("[Storage] Файл стану порожній. Використано чистий стан.");
                        return null;
                    }

                    var snapshot = JsonSerializer.Deserialize<NodeStateSnapshot>(json, _jsonOptions);
                    if (snapshot == null)
                    {
                        Console.WriteLine("[Storage] Не вдалося розпарсити файл стану. Використано чистий стан.");
                        return null;
                    }

                    return snapshot;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Storage] Файл стану пошкоджено ({ex.Message}). Поточний стан не змінено.");
                    return null;
                }
            }
        }
    }
}