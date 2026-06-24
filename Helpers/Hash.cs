using System.Security.Cryptography;

namespace RaffleWebApi.Helpers
{
    public class Hash
    {
        public string getHashString(byte[] hashString)
        {
            string hash;
            using (var Sha = SHA512.Create())
            {
                var tohash = Sha.ComputeHash(hashString);
                hash = ConvertByte.ToHex(tohash, false);
            }
            return hash;
        }
    }
}
