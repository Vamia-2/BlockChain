
using System.Text.Json;

namespace BlockChain.Models
{
    public class NetworkMessage
    {
        public string Type { get; set; } = string.Empty;

        public JsonElement Data { get; set; }
    }
}
