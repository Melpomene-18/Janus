using System.Security.Cryptography;
using System.Text;

public static class Tokens {
    public static string Generate(int bytes = 32)
    {
        // A random array of n number of bytes is generated.
        byte[] bytesArr = RandomNumberGenerator.GetBytes(bytes);

        // Byte array is converted into a human readable format, and returned.
        string hex = Convert.ToHexString(bytesArr);
        return hex;
    }

    public static string Hash(string token)
    {
        // Input stream is converted into a byte array.
        byte[] bytesArr = Encoding.UTF8.GetBytes(token);

        // Byte array is hashed using the SHA256 algorithm.
        byte[] hashBytesArr = SHA256.HashData(bytesArr);

        // Hashed data is converted into a human readable format, and returned.
        string hex = Convert.ToHexString(hashBytesArr);
        return hex;
    }
}