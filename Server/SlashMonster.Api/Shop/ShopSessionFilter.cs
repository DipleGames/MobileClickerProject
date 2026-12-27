namespace SlashMonster.Shop;

internal sealed class ShopSessionFilter : IEndpointFilter
{
    /// <summary>세션 형식을 먼저 거르고 인증된 계정에 거래별 요청 한도를 적용한다.</summary>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var context = invocation.HttpContext;
        string header = context.Request.Headers.Authorization.ToString();
        if (header.Length != 71 || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ||
            header.AsSpan(7).ContainsAnyExcept("0123456789abcdef"))
        {
            return Results.Unauthorized();
        }

        var identity = context.RequestServices.GetRequiredService<IShopIdentity>();
        string? account = await identity.FindAccountAsync(header[7..], context.RequestAborted);
        if (string.IsNullOrEmpty(account))
        {
            return Results.Unauthorized();
        }

        var limits = context.RequestServices.GetRequiredService<ShopRequestLimits>();
        bool purchase = invocation.Arguments.Any(arg => arg is PurchaseRequest or PreparePurchaseRequest);
        IResult? rejection = limits.CheckAccount(context, account, purchase);
        if (rejection != null)
        {
            return rejection;
        }

        var name = new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, account);
        context.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([name], "Shop"));
        return await next(invocation);
    }
}
