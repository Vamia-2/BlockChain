namespace BlockChain.Models
{
    public record PeerInfo(string Ip, int Port)
    {
        public override string ToString() => $"{Ip}:{Port}";
    }
}