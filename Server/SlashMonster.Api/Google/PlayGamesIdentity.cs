using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Google.Cloud.Firestore;

namespace SlashMonster.Shop;

/// <summary>Play Games에서 직접 확인한 플레이어에게만 상점 세션을 발급한다.</summary>
internal sealed class PlayGamesIdentity(HttpClient http, ShopCollections collections, PlaySettings settings) : IShopIdentity
{
    /// <summary>공백이나 제어 문자가 없는 일회용 코드만 교환한다. Google 액세스 토큰은 저장하지 않는다.</summary>
    public async Task<ShopSession> SignInAsync(string code, CancellationToken cancellation)
    {
        if (string.IsNullOrEmpty(code) || code.Length > 4096 || code.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            throw new ShopException(401, "invalid_code");
        }

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = settings.ClientId,
            ["client_secret"] = settings.ClientSecret,
            ["code"] = code,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = string.Empty
        });
        using var tokenResponse = await http.PostAsync("https://oauth2.googleapis.com/token", form, cancellation);
        if (!tokenResponse.IsSuccessStatusCode)
        {
            throw new ShopException(401, "invalid_code");
        }

        var googleToken = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>(cancellation);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://games.googleapis.com/games/v1/players/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", googleToken.GetProperty("access_token").GetString());
        using var response = await http.SendAsync(request, cancellation);
        if (!response.IsSuccessStatusCode)
        {
            throw new ShopException(401, "invalid_player");
        }

        var player = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);
        string? playerId = player.GetProperty("playerId").GetString();
        if (string.IsNullOrWhiteSpace(playerId))
        {
            throw new ShopException(401, "invalid_player");
        }

        string accountKey = WalletService.GetKey("pgs:" + playerId);
        string token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        DateTimeOffset expiry = DateTimeOffset.UtcNow.AddHours(1);
        var session = collections.Sessions.Document(WalletService.GetKey(token));
        await session.CreateAsync(new { accountKey, expiresAt = Timestamp.FromDateTimeOffset(expiry) }, cancellation);
        return new ShopSession(token, playerId, accountKey, expiry);
    }

    /// <summary>세션 만료를 매번 검사한다. Firestore TTL 삭제가 늦어져도 만료된 세션은 거절한다.</summary>
    public async Task<string?> FindAccountAsync(string token, CancellationToken cancellation)
    {
        var session = collections.Sessions.Document(WalletService.GetKey(token));
        var snapshot = await session.GetSnapshotAsync(cancellation);
        if (!snapshot.Exists || snapshot.GetValue<Timestamp>("expiresAt").ToDateTimeOffset() <= DateTimeOffset.UtcNow)
        {
            return null;
        }
        return snapshot.GetValue<string>("accountKey");
    }
}
