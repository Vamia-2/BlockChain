using System;
using System.Security.Cryptography;
using BlockChain.Models;

namespace BlockChain.Services
{
    public class WalletService
    {
        public Wallet CreateWallet(string name)
        {
            using var ecdsa = ECDsa.Create();
            var privateKey = ecdsa.ExportECPrivateKey();
            var publicKey = ecdsa.ExportSubjectPublicKeyInfo();
            var address = GetAddress(publicKey);

            // Правильний порядок: publicKey, потім privateKey
            return new Wallet(name, address, publicKey, privateKey);
        }

        private string GetAddress(byte[] publicKey)
        {
            byte[] hash = SHA256.HashData(publicKey);
            return Convert.ToHexString(hash).ToLowerInvariant()[..10];
        }

        public bool AddressMatchesPublicKey(string address, byte[] publicKey)
        {
            return publicKey != null && GetAddress(publicKey) == address;
        }

        public bool VerifySignature(byte[] data, byte[] signature, byte[] publicKey)
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(publicKey, out _);
            return ecdsa.VerifyData(data, signature, HashAlgorithmName.SHA256);
        }
    }
}