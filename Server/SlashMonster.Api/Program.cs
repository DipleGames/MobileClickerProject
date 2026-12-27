using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using SlashMonster.Shop;

bool syncVoids = args.Contains("--sync-voids");
bool checkRefund = args.Contains("--check-refund");
var builder = WebApplication.CreateBuilder(args.Where(arg => arg != "--sync-voids" && arg != "--check-refund").ToArray());
if (checkRefund)
{
    // 주문 번호를 실행 인수나 로그에 기록하지 않는다. 사용 여부만 확인하는 운영자용 조회다.
    string? project = builder.Configuration["FirestoreProject"];
    if (syncVoids || string.IsNullOrWhiteSpace(project) || builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("환불 검토 전용 실행과 Firestore 프로젝트가 필요합니다.");
    }

    Console.WriteLine("Google Play 주문 번호를 입력하세요.");
    string? orderId = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(orderId))
    {
        Environment.ExitCode = 1;
        return;
    }
    var reviewSettings = builder.Configuration.GetSection("Play").Get<PlaySettings>() ?? new PlaySettings();
    var store = new FirestoreWalletStore(new ShopCollections(FirestoreDb.Create(project), reviewSettings));
    RefundReview review = await store.ReviewAsync(WalletService.GetKey(orderId), CancellationToken.None);
    Console.WriteLine(review switch
    {
        RefundReview.Used => "사용한 주문 · 단순 변심 환불 제외",
        RefundReview.Unused => "미사용 주문 · 환불 조건을 별도로 확인하세요",
        RefundReview.AlreadyRevoked => "이미 회수된 주문",
        _ => "기록 확인 필요 · 처리 보류"
    });
    return;
}
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 16 * 1024;
});
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.AllowDuplicateProperties = false;
    options.SerializerOptions.PropertyNameCaseInsensitive = false;
    options.SerializerOptions.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
    options.SerializerOptions.NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict;
});
builder.Services.ConfigureHttpClientDefaults(client =>
{
    client.RemoveAllLoggers();
    client.ConfigureHttpClient(http => http.Timeout = TimeSpan.FromSeconds(10));
    client.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
});
builder.Services.AddSingleton<ShopRequestLimits>();
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
builder.Services.AddScoped<WalletService>();

bool local = false;
#if DEBUG
if (builder.Environment.IsDevelopment() && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("K_SERVICE")))
{
    // 로컬 모의 결제는 Unity 에디터와 같은 PC에서만 사용할 수 있다.
    if (syncVoids)
    {
        throw new InvalidOperationException("개발 서버에서는 운영 회수 작업을 실행할 수 없습니다.");
    }
    local = true;
    builder.WebHost.UseUrls("http://127.0.0.1:5184");
    builder.Services.AddSingleton<EditorShop>();
    builder.Services.AddSingleton<IShopIdentity>(services => services.GetRequiredService<EditorShop>());
    builder.Services.AddSingleton<IPurchaseVerifier>(services => services.GetRequiredService<EditorShop>());
    builder.Services.AddSingleton<IWalletStore>(services => services.GetRequiredService<EditorShop>());
}
#endif

var catalog = builder.Configuration.GetSection("Shop").Get<ShopCatalog>() ?? new ShopCatalog();
if (!syncVoids)
{
    catalog.Validate(local);
}
builder.Services.AddSingleton(catalog);
if (!local)
{
    var settings = builder.Configuration.GetSection("Play").Get<PlaySettings>();
    string? project = builder.Configuration["FirestoreProject"];
    if (string.IsNullOrWhiteSpace(project) || settings == null || string.IsNullOrWhiteSpace(settings.PublisherServiceAccount) ||
        (!syncVoids && (string.IsNullOrWhiteSpace(settings.ClientId) || string.IsNullOrWhiteSpace(settings.ClientSecret))))
    {
        throw new InvalidOperationException("Firestore 프로젝트, Play 웹 클라이언트와 구매 조회 서비스 계정이 필요합니다.");
    }

    builder.Services.AddSingleton(settings);
    builder.Services.AddSingleton(new ShopCollections(FirestoreDb.Create(project), settings));
    var credential = await GoogleCredential.GetApplicationDefaultAsync();
    builder.Services.AddSingleton<ITokenAccess>(credential.CreateScoped("https://www.googleapis.com/auth/cloud-platform"));
    builder.Services.AddHttpClient<PublisherAccess>();
    builder.Services.AddSingleton<FirestoreWalletStore>();
    builder.Services.AddSingleton<IWalletStore>(services => services.GetRequiredService<FirestoreWalletStore>());
    builder.Services.AddSingleton<IRefundStore>(services => services.GetRequiredService<FirestoreWalletStore>());
    builder.Services.AddHttpClient<VoidedPurchaseSync>();
    builder.Services.AddHttpClient<IShopIdentity, PlayGamesIdentity>();
    builder.Services.AddHttpClient<IPurchaseVerifier, GooglePurchaseVerifier>();
}

var app = builder.Build();
if (syncVoids)
{
    // Cloud Run Job은 HTTP 포트를 열지 않고 처리 결과만 반환한다.
    try
    {
        var sync = app.Services.GetRequiredService<VoidedPurchaseSync>();
        var publisher = app.Services.GetRequiredService<PublisherAccess>();
        int count = await sync.RunAsync(publisher.GetTokenAsync, app.Lifetime.ApplicationStopping);
        app.Logger.LogInformation("회수한 구매 {Count}건", count);
    }
    catch (Exception error)
    {
        app.Logger.LogError("구매 회수 작업 실패 {ErrorType}", error.GetType().Name);
        Environment.ExitCode = 1;
    }
    return;
}
var requestLimits = app.Services.GetRequiredService<ShopRequestLimits>();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    if (local && (context.Connection.RemoteIpAddress == null ||
        !System.Net.IPAddress.IsLoopback(context.Connection.RemoteIpAddress) ||
        context.Request.Host.Host != "127.0.0.1" || context.Request.Headers.ContainsKey("Origin")))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    try
    {
        if (context.Request.Path.StartsWithSegments("/shop"))
        {
            IResult? rejection = requestLimits.CheckRequest(context);
            if (rejection != null)
            {
                await rejection.ExecuteAsync(context);
                return;
            }
        }
        await next();
    }
    catch (BadHttpRequestException error) when (!context.Response.HasStarted)
    {
        context.Response.StatusCode = error.StatusCode;
        await context.Response.WriteAsJsonAsync(new { code = "invalid_request" });
    }
    catch (ShopException error)
    {
        context.Response.StatusCode = error.Status;
        await context.Response.WriteAsJsonAsync(new { code = error.Message });
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
    {
        // 응답을 못 받은 요청은 다음 조회에서 저장된 거래 상태로 복구한다.
    }
    catch (Exception error) when (!context.Response.HasStarted)
    {
        app.Logger.LogError("상점 요청 실패 {TraceId} {ErrorType}", context.TraceIdentifier, error.GetType().Name);
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await context.Response.WriteAsJsonAsync(new { code = "unavailable" });
    }
});

app.MapPost("/shop/session", (LoginRequest body, IShopIdentity identity, CancellationToken ct) =>
    identity.SignInAsync(body.Code, ct));

var shop = app.MapGroup("/shop").AddEndpointFilter<ShopSessionFilter>();
shop.MapGet("/catalog", () => catalog);
shop.MapGet("/wallet", (HttpContext context, IWalletStore store, CancellationToken ct) =>
    store.ReadAsync(context.User.Identity!.Name!, ct));
shop.MapPost("/purchases/prepare", async (HttpContext context, WalletService service, PreparePurchaseRequest body, CancellationToken ct) =>
    new { intentId = await service.PreparePurchaseAsync(context.User.Identity!.Name!, body, ct) });
shop.MapPost("/purchases", (HttpContext context, WalletService service, PurchaseRequest body, CancellationToken ct) =>
    service.CreditAsync(context.User.Identity!.Name!, body, ct));
shop.MapPost("/exchanges", (HttpContext context, WalletService service, ExchangeRequest body, CancellationToken ct) =>
    service.ExchangeAsync(context.User.Identity!.Name!, body, ct));
shop.MapPost("/deliveries/claim", (HttpContext context, WalletService service, ClaimRequest body, CancellationToken ct) =>
    service.ClaimAsync(context.User.Identity!.Name!, body, ct));
shop.MapPost("/deliveries", (HttpContext context, WalletService service, DeliveryRequest body, CancellationToken ct) =>
    service.CompleteDeliveryAsync(context.User.Identity!.Name!, body, ct));

#if DEBUG
if (local)
{
    string? sessionFile = Environment.GetEnvironmentVariable("SLASH_MONSTER_EDITOR_SESSION");
    string serverName = "slash-monster-editor/" + Path.GetFileName(sessionFile);
    app.MapGet("/shop/editor", () => Results.Text(serverName));

    // dotnet run의 빌드가 끝나기 전에 Unity가 재생을 멈췄을 수도 있다.
    if (!string.IsNullOrEmpty(sessionFile))
    {
        if (!File.Exists(sessionFile))
        {
            return;
        }

        await app.StartAsync();
        while (!app.Lifetime.ApplicationStopping.IsCancellationRequested && File.Exists(sessionFile))
        {
            await Task.Delay(200);
        }
        await app.StopAsync();
        return;
    }
}
#endif
app.Run();
