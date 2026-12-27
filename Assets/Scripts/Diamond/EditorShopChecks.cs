#if UNITY_EDITOR
using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>게임을 시작하지 않고 임시 저장 파일과 모의 광고 설정으로 상점의 경계 조건을 점검한다.</summary>
public static class EditorShopChecks
{
    /// <summary>오프라인 검사는 네트워크 없이 동기적으로 마친다.</summary>
    [MenuItem("Tools/Slash Monster/Check Shop Recovery")]
    public static void Run()
    {
        RunIsolatedAsync(null).GetAwaiter().GetResult();
    }

    /// <summary>지정한 임시 서버 세션과 일치하는 경우에만 HTTP 교환 검사를 추가한다.</summary>
    public static async Task RunServerCheckAsync(Guid session)
    {
        using var probe = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
        string name = await probe.GetStringAsync(EditorShopServer.Address + "/shop/editor");
        Check(session != Guid.Empty && name == "slash-monster-editor/" + session.ToString("N"), "격리 서버 확인");
        using var client = new ShopClient(EditorShopServer.Address);
        await client.SignInAsync("editor-guest", "editor-guest");
        Check((await client.GetWalletAsync()).revision == 0, "빈 지갑 확인");
        await RunIsolatedAsync(client);
    }

    /// <summary>실제 프로필과 싱글톤을 사용하지 않고 미리보기 씬에서 검사한 뒤 임시 파일을 정리한다.</summary>
    private static async Task RunIsolatedAsync(ShopClient client)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            throw new InvalidOperationException("재생을 종료한 뒤 실행하세요.");
        }
        CheckAdUnits();
        string directory = Path.Combine(Path.GetTempPath(), "slash-delivery-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "profile.json");
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var host = new GameObject("Isolated shop check") { hideFlags = HideFlags.HideAndDontSave };
            host.SetActive(false);
            SceneManager.MoveGameObjectToScene(host, preview);
            SaveManager saves = host.AddComponent<SaveManager>();
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(SaveManager).GetField("_localSaveService", flags).SetValue(saves, new LocalSaveService(path));
            typeof(SaveManager).GetField("_cloudSaveService", flags).SetValue(saves, new CloudSaveService(() => null));
            if (client == null)
            {
                CheckDelivery(saves, path);
            }
            else
            {
                await CheckOfferChangesAsync(client, preview);
                await CheckExchangesAsync(client, saves, path);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            if (Directory.Exists(directory))
            {
                File.Delete(path);
                File.Delete(path + ".bak");
                if (Directory.Exists(path + ".tmp"))
                {
                    Directory.Delete(path + ".tmp");
                }
                else
                {
                    File.Delete(path + ".tmp");
                }
                Directory.Delete(directory);
            }
        }
        Debug.Log(client == null ? "상점 검사 통과 — 광고 분리, 저장 실패 복구, 잘못된 수령 차단" :
            "상점 HTTP 검사 통과 — 상품 변경 안내, 모의 충전, 저장 실패와 재조회, 재련석 30개·상급 3개·정수 3개, 잔액 25개");
    }

    /// <summary>오래된 두 종류의 주문을 차단하고 안내 닫기가 이전 구매를 실행하지 않는지 확인한다.</summary>
    private static async Task CheckOfferChangesAsync(ShopClient client, Scene preview)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameDatas/UI/Resources/DiamondShop.prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
        var dialog = instance.GetComponentInChildren<ShopPurchaseDialog>(true);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(ShopPurchaseDialog).GetMethod("Awake", flags).Invoke(dialog, null);
        var cancel = (UnityEngine.UI.Button)typeof(ShopPurchaseDialog).GetField("_cancel", flags).GetValue(dialog);
        var confirm = (UnityEngine.UI.Button)typeof(ShopPurchaseDialog).GetField("_confirm", flags).GetValue(dialog);
        bool purchased = false;
        ShopCatalog catalog = await client.GetCatalogAsync();
        DiamondPack pack = catalog.products[0];
        pack.amount++;
        ItemOffer offer = catalog.offers[0];
        offer.cost++;
        foreach (bool charging in new[] { true, false })
        {
            dialog.ShowPack(null, pack.amount, pack.previewPrice, () => purchased = true);
            Check(confirm.gameObject.activeSelf, "구매창 복원");
            try
            {
                if (charging)
                {
                    await client.PreparePurchaseAsync(pack);
                }
                else
                {
                    await client.ExchangeAsync(offer, 0, 1, 0);
                }
                throw new InvalidOperationException("변경된 상품이 승인됐습니다.");
            }
            catch (OfferChangedException)
            {
                dialog.ShowOfferChanged();
            }
            Check(dialog.ShowingChange && !confirm.gameObject.activeSelf && cancel.image.rectTransform.anchoredPosition == Vector2.zero,
                "변경 안내 표시");
            cancel.onClick.Invoke();
            Check(!dialog.ShowingChange && !dialog.gameObject.activeSelf && !purchased, "구매 없이 안내 닫기");
        }
        Check((await client.GetWalletAsync()).revision == 0, "변경된 주문 차단");
    }

    /// <summary>모의 서버의 충전 준비와 지급, 세 상품의 차감과 수령을 대조한다.</summary>
    private static async Task CheckExchangesAsync(ShopClient client, SaveManager saves, string path)
    {
        ShopCatalog catalog = await client.GetCatalogAsync();
        DiamondPack pack = Array.Find(catalog.products, entry => entry.id == "demo_diamonds_100");
        string intentId = await client.PreparePurchaseAsync(pack);
        DiamondWallet wallet = await client.SubmitPurchaseAsync(pack.id, "editor-" + intentId);
        Check(wallet.balance == 100, "모의 충전");
        string install = Guid.NewGuid().ToString("N");
        foreach (ItemOffer offer in catalog.offers)
        {
            long previous = wallet.lastDelivery;
            long balance = wallet.balance - 3L * offer.cost;
            await client.ExchangeAsync(offer, wallet.revision, 3, previous);
            DiamondWallet retry = await client.ExchangeAsync(offer, wallet.revision, 3, previous);
            Check(retry.balance == balance && retry.pending.itemId == offer.itemId &&
                retry.pending.count == 3 * offer.count, "재전송 후 수량과 차감");
            long sequence = retry.pending.sequence;
            DiamondWallet claimed = await client.ClaimAsync(sequence, previous, install);
            Check(!string.IsNullOrEmpty(claimed.claimHash), "수령 선점");
            if (offer.itemId == 2)
            {
                Directory.CreateDirectory(path + ".tmp");
                Check(!ShopDelivery.TryReceive(saves, claimed.pending, previous), "저장 차단");
                Directory.Delete(path + ".tmp");
                DiamondWallet pending = await client.GetWalletAsync();
                long saved = new LocalSaveService(path).Load().lastShopDelivery;
                Check(pending.balance == balance && pending.pending.sequence == sequence &&
                    ShopRecovery.GetStep(saved, pending.lastDelivery, sequence, pending.revision) == DeliveryStep.Claim,
                    "저장 실패 후 미수령 유지");
                claimed = await client.ClaimAsync(sequence, saved, install);
            }
            Check(ShopDelivery.TryReceive(saves, claimed.pending, previous) &&
                ShopDelivery.TryReceive(saves, claimed.pending, previous), "수령 재시도");
            SaveData recorded = new LocalSaveService(path).Load();
            Check(recorded.lastShopDelivery == sequence && ItemSaveData.GetCount(recorded.itemDatas, offer.itemId) == 3 * offer.count,
                "디스크 지급량");
            await client.CompleteDeliveryAsync(sequence);
            wallet = await client.CompleteDeliveryAsync(sequence);
            Check(wallet.balance == balance && wallet.lastDelivery == sequence && (wallet.pending?.sequence ?? 0) == 0,
                "완료 재전송");
        }
        SaveData final = new LocalSaveService(path).Load();
        Check(wallet.balance == 25 && ItemSaveData.GetCount(final.itemDatas, 1) == 30 &&
            ItemSaveData.GetCount(final.itemDatas, 2) == 3 && ItemSaveData.GetCount(final.itemDatas, 3) == 3, "최종 수량");
    }

    /// <summary>임시 파일 쓰기를 한 차례 막고 디스크에 남은 수량과 번호, 성공 알림을 대조한다.</summary>
    private static void CheckDelivery(SaveManager saves, string path)
    {
        var first = new ItemDelivery { sequence = 2, itemId = 1, count = 10 };
        var next = new ItemDelivery { sequence = 4, itemId = 1, count = 30 };
        int notices = 0;
        saves.LobbyProgressSaved += _ => notices++;
        Check(ShopDelivery.TryReceive(saves, first, 0), "첫 수령");
        string before = File.ReadAllText(path);
        Directory.CreateDirectory(path + ".tmp");
        Check(!ShopDelivery.TryReceive(saves, next, 2), "쓰기 실패 감지");
        Check(notices == 1 && File.ReadAllText(path) == before, "실패 시 기존 파일 보존");
        Directory.Delete(path + ".tmp");
        SaveData prior = new LocalSaveService(path).Load();
        Check(prior.lastShopDelivery == 2 && ItemSaveData.GetCount(prior.itemDatas, 1) == 10, "이전 진행 유지");
        Check(ShopRecovery.GetStep(prior.lastShopDelivery, 2, 4, 4) == DeliveryStep.Claim, "재시도 가능");
        Check(ShopDelivery.TryReceive(saves, next, 2), "세 묶음 재시도");
        string saved = File.ReadAllText(path);
        SaveData after = new LocalSaveService(path).Load();
        Check(after.lastShopDelivery == 4 && ItemSaveData.GetCount(after.itemDatas, 1) == 40 &&
            after.saveRevision == prior.saveRevision + 1, "정확히 한 번 저장");
        Check(ShopRecovery.GetStep(after.lastShopDelivery, 2, 4, 4) == DeliveryStep.Confirm, "확인만 재전송");
        Check(ShopDelivery.TryReceive(saves, next, 2), "같은 수령 재전송");
        Check(!ShopDelivery.TryReceive(saves, first, 0), "과거 수령 차단");
        Check(!ShopDelivery.TryReceive(saves, null, 4), "누락된 수령 차단");
        var invalid = new ItemDelivery { sequence = 6, itemId = 1, count = int.MaxValue };
        Check(!ShopDelivery.TryReceive(saves, invalid, 4), "보관 한도 초과 차단");
        invalid.count = 1;
        invalid.itemId = -1;
        Check(!ShopDelivery.TryReceive(saves, invalid, 4), "미등록 아이템 차단");
        Check(notices == 2 && File.ReadAllText(path) == saved, "중복 저장과 알림 차단");
    }

    /// <summary>SDK 호출 없이 운영 광고의 위치 구분과 미설정·중복 ID 차단을 확인한다.</summary>
    private static void CheckAdUnits()
    {
        var units = new RewardedAdUnits
        {
            androidBlessing = "ca-app-pub-0000000000000000/0000000001",
            androidOfflineReward = "ca-app-pub-0000000000000000/0000000002"
        };
        Check(!units.TryGetProductionId(RewardedPlacement.Blessing, out _), "운영 전환 전 차단");
        units.useProduction = true;
        Check(units.TryGetProductionId(RewardedPlacement.Blessing, out string battle) &&
            battle == units.androidBlessing, "축복 광고");
        Check(units.TryGetProductionId(RewardedPlacement.OfflineReward, out string lobby) &&
            lobby == units.androidOfflineReward, "복귀 광고");
        units.androidOfflineReward = units.androidBlessing;
        Check(!units.TryGetProductionId(RewardedPlacement.OfflineReward, out _), "중복 광고 차단");
        units.androidOfflineReward = "";
        Check(!units.TryGetProductionId(RewardedPlacement.Blessing, out _), "미설정 광고 차단");
    }

    /// <summary>검사에 실패한 첫 단계와 함께 실행을 중단한다.</summary>
    private static void Check(bool passed, string step)
    {
        if (!passed)
        {
            throw new InvalidOperationException("상점 검사 실패 — " + step);
        }
    }
}
#endif
