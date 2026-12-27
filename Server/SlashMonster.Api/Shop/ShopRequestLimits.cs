using System.Globalization;
using System.Threading.RateLimiting;

namespace SlashMonster.Shop;

/// <summary>한 서버 인스턴스의 외부 호출량과 인증된 계정별 거래 빈도를 각각 제한한다.</summary>
internal sealed class ShopRequestLimits : IDisposable
{
    private readonly SlidingWindowRateLimiter _login = CreateWindow(60); // Google 인증 코드 교환을 보호한다.
    private readonly SlidingWindowRateLimiter _shop = CreateWindow(600); // 세션 조회 전 Firestore 요청을 제한한다.
    private readonly PartitionedRateLimiter<string> _accounts = PartitionedRateLimiter.Create<string, string>(
        key => RateLimitPartition.GetSlidingWindowLimiter(key, _ => CreateOptions(key.StartsWith("pay:") ? 10 : 60))); // 인증한 계정만 한도 키를 만든다.

    /// <summary>사용자가 보낸 IP나 토큰을 키로 만들어 서버 메모리가 증가하지 않게 한다.</summary>
    internal IResult? CheckRequest(HttpContext context)
    {
        bool login = context.Request.Path.StartsWithSegments("/shop/session");
        using RateLimitLease lease = (login ? _login : _shop).AttemptAcquire();
        return GetRejection(context, lease);
    }

    /// <summary>구매 확인이 몰려도 같은 계정의 지갑 조회와 수령 확인에는 별도 한도를 둔다.</summary>
    internal IResult? CheckAccount(HttpContext context, string account, bool purchase)
    {
        using RateLimitLease lease = _accounts.AttemptAcquire((purchase ? "pay:" : "shop:") + account);
        return GetRejection(context, lease);
    }

    /// <summary>대기열 없이 1분을 6구간으로 나누어 사용량을 갱신한다.</summary>
    private static SlidingWindowRateLimiterOptions CreateOptions(int permits)
    {
        return new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0
        };
    }

    /// <summary>공유 한도는 자체 타이머로 갱신한다.</summary>
    private static SlidingWindowRateLimiter CreateWindow(int permits)
    {
        return new SlidingWindowRateLimiter(CreateOptions(permits));
    }

    /// <summary>한도를 넘은 경우에만 재조회 대기 시간과 상태 코드를 반환한다.</summary>
    private static IResult? GetRejection(HttpContext context, RateLimitLease lease)
    {
        if (lease.IsAcquired)
        {
            return null;
        }
        double seconds = lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retry) ? retry.TotalSeconds : 10;
        context.Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(seconds)).ToString(CultureInfo.InvariantCulture);
        return Results.Json(new { code = "rate_limited" }, statusCode: StatusCodes.Status429TooManyRequests);
    }

    /// <summary>서버가 종료될 때 구간 갱신과 계정별 제한기를 정리한다.</summary>
    public void Dispose()
    {
        _login.Dispose();
        _shop.Dispose();
        _accounts.Dispose();
    }
}
