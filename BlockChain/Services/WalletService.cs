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

        // (Скріншот 3: довжина 40 символів)
        public string GetAddress(byte[] publicKey)
        {
            byte[] hash = SHA256.HashData(publicKey);
            return Convert.ToHexString(hash).ToLowerInvariant()[..40];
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

        // (Скріншот 3: перевірка довжини 40 символів та hex)
        public static bool IsValidAddress(string address)
        {
            if (string.IsNullOrEmpty(address) || address.Length != 40)
            {
                return false;
            }
            foreach (char c in address)
            {
                if (!Uri.IsHexDigit(c))
                {
                    return false;
                }
            }
            return true;
        }
    }
}