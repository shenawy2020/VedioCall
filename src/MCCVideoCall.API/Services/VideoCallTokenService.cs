using System.Security.Cryptography;
using System.Text.Json;

namespace MCCVideoCall.API.Services;

public interface IVideoCallTokenService
{
    (string token, DateTime expiresAt) GenerateJoinToken(string callSessionId, string participantId, string participantType);
    VideoCallTokenPayload? ValidateToken(string token);
}

public class VideoCallTokenPayload
{
    public string CallSessionId { get; set; } = string.Empty;
    public string ParticipantId { get; set; } = string.Empty;
    public string ParticipantType { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string Nonce { get; set; } = string.Empty;
}

public class VideoCallTokenService : IVideoCallTokenService
{
    private readonly string _encryptionKey;
    private readonly int _tokenExpiryMinutes;

    public VideoCallTokenService(IConfiguration configuration)
    {
        _encryptionKey = configuration["VideoCall:TokenEncryptionKey"]
            ?? "DefaultDevKey-ChangeInProduction-32Byte!";
        _tokenExpiryMinutes = configuration.GetValue<int>("VideoCall:TokenExpiryMinutes", 30);
    }

    public (string token, DateTime expiresAt) GenerateJoinToken(string callSessionId, string participantId, string participantType)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_tokenExpiryMinutes);
        var nonce = Guid.NewGuid().ToString("N");

        var payload = new VideoCallTokenPayload
        {
            CallSessionId = callSessionId,
            ParticipantId = participantId,
            ParticipantType = participantType,
            ExpiresAt = expiresAt,
            Nonce = nonce
        };

        var json = JsonSerializer.Serialize(payload);
        var token = Encrypt(json);

        return (token, expiresAt);
    }

    public VideoCallTokenPayload? ValidateToken(string token)
    {
        try
        {
            var json = Decrypt(token);
            var payload = JsonSerializer.Deserialize<VideoCallTokenPayload>(json);

            if (payload == null) return null;
            if (payload.ExpiresAt < DateTime.UtcNow) return null;

            return payload;
        }
        catch
        {
            return null;
        }
    }

    private string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = DeriveKey(_encryptionKey, 32);
        aes.IV = DeriveKey(_encryptionKey + "ivs", 16);
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = System.Text.Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
        return Convert.ToBase64String(cipherBytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private string Decrypt(string cipherText)
    {
        cipherText = cipherText
            .Replace('-', '+')
            .Replace('_', '/')
            .Replace(' ', '+');

        switch (cipherText.Length % 4)
        {
            case 2: cipherText += "=="; break;
            case 3: cipherText += "="; break;
        }

        using var aes = Aes.Create();
        aes.Key = DeriveKey(_encryptionKey, 32);
        aes.IV = DeriveKey(_encryptionKey + "ivs", 16);
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor();
        var cipherBytes = Convert.FromBase64String(cipherText);
        var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return System.Text.Encoding.UTF8.GetString(plainBytes);
    }

    private static byte[] DeriveKey(string source, int length)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(source));
        var key = new byte[length];
        Array.Copy(hash, key, Math.Min(hash.Length, length));
        return key;
    }
}
