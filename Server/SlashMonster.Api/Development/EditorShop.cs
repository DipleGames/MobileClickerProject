#if DEBUG
using System.Security.Cryptography;
using System.Text.Json;

namespace SlashMonster.Shop;

/// <summary>에디터 게스트용 모의 구매와 로컬 전용 지갑이다. Release 빌드에서 제외한다.</summary>
internal sealed class EditorShop : IShopIdentity, IPurchaseVerifier, IWalletStore, IRefundStore
{
    private sealed record Ledger(Wallet Wallet, Dictionary<string, Receipt> Receipts)
    {
        public Dictionary<string, PurchaseIntent> Intents { get; init; } = new();
    }

    private readonly Lock _gate = new(); // 같은 프로세스의 읽기와 파일 교체를 직렬화한다.
    private readonly string _path; // 프로젝트별로 분리된 에디터 지갑 경로다.
    private readonly string _token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)); // 재시작하면 폐기할 로컬 세션이다.

    /// <summary>계정별 운영 저장소와 무관한 모의 결제 전용 경로를 만든다.</summary>
    public EditorShop(IHostEnvironment environment)
    {
        string directory = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "editor-wallet.json");
    }

    /// <summary>모바일 로그인 코드나 임의의 플레이어 ID를 받지 않고 에디터 게스트만 연다.</summary>
    public Task<ShopSession> SignInAsync(string code, CancellationToken cancellation)
    {
        if (code != "editor-guest")
        {
            throw new ShopException(401, "editor_only");
        }
        return Task.FromResult(new ShopSession(_token, "editor-guest", "editor-guest", DateTimeOffset.MaxValue));
    }

    /// <summary>현재 로컬 서버에서 발급한 세션을 확인한다.</summary>
    public Task<string?> FindAccountAsync(string token, CancellationToken cancellation)
    {
        return Task.FromResult(token == _token ? "editor-guest" : null);
    }

    /// <summary>모의 토큰에 포함한 결제 참조와 테스트 주문 해시를 반환한다.</summary>
    public Task<VerifiedPurchase> VerifyAsync(string accountKey, PurchaseRequest request, CancellationToken cancellation)
    {
        if (!request.PurchaseToken.StartsWith("editor-", StringComparison.Ordinal) ||
            !Guid.TryParseExact(request.PurchaseToken[7..], "N", out var id))
        {
            throw new ShopException(400, "invalid_mock_purchase");
        }
        return Task.FromResult(new VerifiedPurchase(WalletService.GetKey("mock-" + request.PurchaseToken), id.ToString("N")));
    }

    /// <summary>모의 결제도 서버 재시작 전의 지급량을 보관한다.</summary>
    public Task CreateIntentAsync(PurchaseIntent intent, CancellationToken cancellation)
    {
        lock (_gate)
        {
            Ledger ledger = LoadLedger();
            ledger.Intents.Add(intent.Id, intent);
            SaveLedger(ledger);
            return Task.CompletedTask;
        }
    }

    /// <summary>저장 실패 시 새 지갑을 만들지 않고 원본 읽기 오류를 전달한다.</summary>
    private Ledger LoadLedger()
    {
        if (!File.Exists(_path))
        {
            return new Ledger(new Wallet(), new Dictionary<string, Receipt>());
        }
        return JsonSerializer.Deserialize<Ledger>(File.ReadAllBytes(_path)) ?? throw new InvalidDataException();
    }

    /// <summary>서버를 껐다 켜도 직전 거래와 미수령 아이템을 돌려준다.</summary>
    public Task<Wallet> ReadAsync(string accountKey, CancellationToken cancellation)
    {
        lock (_gate)
        {
            return Task.FromResult(LoadLedger().Wallet);
        }
    }

    /// <summary>운영과 같은 회수 규칙을 분리된 모의 지갑에 적용한다.</summary>
    public Task<bool> RevokeAsync(string receiptKey, CancellationToken cancellation)
    {
        lock (_gate)
        {
            Ledger ledger = LoadLedger();
            Receipt? original = ledger.Receipts.GetValueOrDefault(receiptKey);
            Receipt? revoked = Refund.MarkRevoked(original);
            if (revoked == null)
            {
                return Task.FromResult(false);
            }
            ledger.Receipts[receiptKey] = revoked;
            Wallet wallet = original == null ? ledger.Wallet : Refund.Debit(ledger.Wallet, original);
            SaveLedger(ledger with { Wallet = wallet });
            return Task.FromResult(original != null);
        }
    }

    /// <summary>전체 지갑과 거래 기록을 임시 파일에 쓴 뒤 같은 디렉터리에서 교체한다.</summary>
    private void SaveLedger(Ledger ledger)
    {
        string temp = _path + ".tmp";
        using (FileStream stream = File.Create(temp))
        {
            JsonSerializer.Serialize(stream, ledger);
            stream.Flush(true);
        }
        File.Move(temp, _path, true);
    }

    /// <summary>모의 거래의 지갑, 결제 참조와 영수증 변경을 함께 반영한다.</summary>
    public Task<Wallet> UpdateAsync(string accountKey, string? receiptKey,
        Func<Wallet, Receipt?, PurchaseIntent?, WalletChange> change, CancellationToken cancellation, string? intentId = null)
    {
        lock (_gate)
        {
            Ledger ledger = LoadLedger();
            Receipt? previous = receiptKey == null ? null : ledger.Receipts.GetValueOrDefault(receiptKey);
            PurchaseIntent? intent = intentId == null ? null : ledger.Intents.GetValueOrDefault(intentId);
            WalletChange result = change(ledger.Wallet, previous, intent);
            if (result.Receipt != null)
            {
                if (intentId != null)
                {
                    ledger.Intents.Remove(intentId);
                }
                ledger.Receipts.Add(receiptKey!, result.Receipt);
            }
            if (result.Wallet != ledger.Wallet)
            {
                SaveLedger(ledger with { Wallet = result.Wallet });
            }
            return Task.FromResult(result.Wallet);
        }
    }
}
#endif
