using Google.Cloud.Firestore;

namespace SlashMonster.Shop;

/// <summary>같은 프로젝트의 결제 테스트가 실제 잔액과 세션에 섞이지 않도록 컬렉션을 구분한다.</summary>
internal sealed class ShopCollections(FirestoreDb database, PlaySettings settings)
{
    internal FirestoreDb Database => database;
    internal CollectionReference Sessions => database.Collection(settings.TestPurchasesOnly ? "test_shopSessions" : "shopSessions");
    internal CollectionReference Wallets => database.Collection(settings.TestPurchasesOnly ? "test_wallets" : "wallets");
    internal CollectionReference Receipts => database.Collection(settings.TestPurchasesOnly ? "test_receipts" : "receipts");
    internal CollectionReference Intents => database.Collection(settings.TestPurchasesOnly ? "test_purchaseIntents" : "purchaseIntents");
}
