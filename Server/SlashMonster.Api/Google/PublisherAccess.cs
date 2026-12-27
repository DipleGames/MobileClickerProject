using System.Net.Http.Headers;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;

namespace SlashMonster.Shop;

/// <summary>Cloud Run 실행 계정으로 구매 조회 전용 계정의 단기 토큰만 요청한다.</summary>
internal sealed class PublisherAccess(HttpClient http, ITokenAccess runtime, PlaySettings settings)
{
    private const string _accountsUrl = "https://iamcredentials.googleapis.com/v1/projects/-/serviceAccounts/"; // IAM 단기 토큰 발급 경로다.
    private const string _scope = "https://www.googleapis.com/auth/androidpublisher"; // Google Play 구매 조회에 필요한 범위다.

    /// <summary>서비스 계정 키 파일을 배포하지 않고 구매 검증 요청에만 사용할 토큰을 발급한다.</summary>
    public async Task<string> GetTokenAsync(CancellationToken cancellation)
    {
        string account = Uri.EscapeDataString(settings.PublisherServiceAccount);
        string access = await runtime.GetAccessTokenForRequestAsync(cancellationToken: cancellation);
        using var request = new HttpRequestMessage(HttpMethod.Post, _accountsUrl + account + ":generateAccessToken");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        request.Content = JsonContent.Create(new { scope = new[] { _scope }, lifetime = "300s" });
        using var response = await http.SendAsync(request, cancellation);
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);
        return token.GetProperty("accessToken").GetString() ?? throw new InvalidDataException();
    }
}
