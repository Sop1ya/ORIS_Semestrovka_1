using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Semestrovka_1.Framework;

public static class Passwords
{
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
        return $"100000.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        try
        {
            var parts = stored.Split('.');
            if (parts.Length != 3 || parts[0] != "100000") return false;
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[1]), 100000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(parts[2]));
        }
        catch (FormatException) { return false; }
    }
}

public record Session(int? UserId, string Csrf, DateTime ExpiresAt);

public static class Sessions
{
    private static readonly ConcurrentDictionary<string, Session> Items = new();
    public static string Create(int? userId)
    {
        foreach (var pair in Items.Where(p => p.Value.ExpiresAt < DateTime.UtcNow)) Items.TryRemove(pair.Key, out _);
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Items[token] = new Session(userId, Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), DateTime.UtcNow.AddHours(4));
        return token;
    }
    public static Session? Find(string? token) => token != null && Items.TryGetValue(token, out var session)
        && session.ExpiresAt > DateTime.UtcNow ? session : null;
    public static void Remove(string? token) { if (token != null) Items.TryRemove(token, out _); }
}

public static class Validation
{
    public const string LoginPattern = @"^[a-zA-Z0-9_]{3,30}$";
    public const string EmailPattern = @"^[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}$";
    public static bool Login(string value) => Regex.IsMatch(value, LoginPattern);
    public static bool Email(string value) => value.Length <= 120 && Regex.IsMatch(value, EmailPattern);
    public static bool Password(string value) => value.Length >= 8 && value.Length <= 100;
    public static bool Text(string value, int min, int max) => value.Trim().Length >= min && value.Length <= max;
}
