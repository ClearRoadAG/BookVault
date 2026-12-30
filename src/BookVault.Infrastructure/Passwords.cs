using BookVault.Application;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using System.Security.Cryptography;
using System.Text;

namespace BookVault.Infrastructure;

public sealed class Passwords(int minimum = 15) : IPasswords
{
    private const string Current = "m=65536,t=3,p=1";
    private const string Previous = "m=65536,t=2,p=1";
    private static byte[] Derive(string password, byte[] salt, int passes)
    {
        var argon = new Argon2BytesGenerator();
        argon.Init(new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
            .WithVersion(Argon2Parameters.Version13).WithMemoryAsKB(65536)
            .WithIterations(passes).WithParallelism(1).WithSalt(salt).Build());
        var input = new UTF8Encoding(false, true).GetBytes(password);
        var result = new byte[32];
        try { argon.GenerateBytes(input, result); return result; }
        finally { CryptographicOperations.ZeroMemory(input); }
    }

    public string Hash(string password)
    {
        int min = Math.Clamp(minimum, 15, 128);
        if (string.IsNullOrWhiteSpace(password) || password.Length > 256 ||
            password.EnumerateRunes().Count() < min || password.Distinct().Count() < 4)
            throw new ArgumentException($"Use at least {min} characters with four distinct characters and at most 256 UTF-16 units.");
        var salt = RandomNumberGenerator.GetBytes(16);
        return $"$argon2id$v=19${Current}${Convert.ToBase64String(salt)}${Convert.ToBase64String(Derive(password, salt, 3))}";
    }

    public bool Verify(string password, string encoded, out bool upgrade)
    {
        upgrade = false;
        if (password is null or { Length: > 256 } || encoded is null or { Length: > 160 }) return false;
        var fields = encoded.Split('$');
        if (fields is not ["", "argon2id", "v=19", Current or Previous, _, _]) return false;
        try
        {
            var salt = Convert.FromBase64String(fields[4]);
            var expected = Convert.FromBase64String(fields[5]);
            if (salt.Length != 16 || expected.Length != 32) return false;
            bool old = fields[3] == Previous;
            bool ok = CryptographicOperations.FixedTimeEquals(expected, Derive(password, salt, old ? 2 : 3));
            upgrade = ok && old;
            return ok;
        }
        catch (FormatException) { return false; }
        catch (EncoderFallbackException) { return false; }
    }
}
