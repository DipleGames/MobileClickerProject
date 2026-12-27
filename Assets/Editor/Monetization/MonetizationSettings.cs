using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

/// <summary>화면에서 수정하는 사본이다. 저장 전에 클라이언트와 배포에서 사용하는 조건을 함께 확인한다.</summary>
internal sealed class MonetizationSettings
{
    internal const string TestAppId = "ca-app-pub-3940256099942544~3347511713"; // Google Android 테스트 앱이다.
    internal JObject Server; // 모의 서버와 배포 스크립트가 공유하는 설정 원문이다.
    internal JObject Ads; // Android 출시 빌드의 광고 단위와 사용 여부다.
    internal string AppId; // SDK가 Android 빌드에 기록할 앱 ID다.
    internal string Address; // 상점 프리팹에 저장할 서버 기본 주소다.
    internal JArray Products => (JArray)Server["Shop"]["Products"];
    internal JArray Offers => (JArray)Server["Shop"]["Offers"];
    internal JObject Preview => (JObject)Server["DeploymentPreview"];
    internal bool Production => (bool)Ads["useProduction"];

    /// <summary>관계없는 JSON 필드도 보존하도록 편집할 때 전체 사본을 만든다.</summary>
    internal MonetizationSettings Copy()
    {
        return new MonetizationSettings
        {
            Server = (JObject)Server.DeepClone(), Ads = (JObject)Ads.DeepClone(), AppId = AppId, Address = Address
        };
    }

    /// <summary>디스크에서 읽은 값과 편집 중인 값을 비교한다.</summary>
    internal bool Matches(MonetizationSettings other)
    {
        return AppId == other.AppId && Address == other.Address &&
            JToken.DeepEquals(Server, other.Server) && JToken.DeepEquals(Ads, other.Ads);
    }

    /// <summary>필드가 빠지거나 구조가 바뀐 파일은 입력창으로 덮어쓰지 않는다.</summary>
    internal void CheckStructure()
    {
        if (Products?.Count != 3 || Offers?.Count != 3 || Preview == null ||
            Preview["SecretVersion"]?.Type != JTokenType.Integer || Preview["WithRefundSchedule"]?.Type != JTokenType.Boolean ||
            Ads["useProduction"]?.Type != JTokenType.Boolean || Ads["androidBlessing"]?.Type != JTokenType.String ||
            Ads["androidOfflineReward"]?.Type != JTokenType.String ||
            Products.Any(p => p["Amount"]?.Type != JTokenType.Integer || p["Bonus"]?.Type != JTokenType.Integer ||
                p["PreviewPrice"]?.Type != JTokenType.String) ||
            Offers.Any(o => o["Cost"]?.Type != JTokenType.Integer || o["Count"]?.Type != JTokenType.Integer ||
                o["ItemId"]?.Type != JTokenType.Integer) ||
            Products.Concat(Offers).Any(r => r["PlayId"]?.Type != JTokenType.String || r["Id"]?.Type != JTokenType.String))
        {
            throw new InvalidOperationException("상점 또는 광고 설정 형식을 확인해 주세요. 파일은 변경되지 않았습니다.");
        }
    }

    /// <summary>거래 조건과 배포 ID, 광고 설정, 연결 주소의 오류를 탭 이름과 함께 반환한다.</summary>
    internal List<string> GetErrors()
    {
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (JToken row in Products.Concat(Offers))
        {
            string id = (string)row["PlayId"];
            if (!Regex.IsMatch(id, @"\A[a-z0-9][a-z0-9_.]{0,119}\z") || Regex.IsMatch(id, @"^(demo_|preview_|android\.test\.)"))
            {
                errors.Add($"상품 ID 오류 · {row["Id"]}의 ID는 소문자와 숫자로 시작하고 점과 밑줄만 추가할 수 있어요.");
            }
            else if (!ids.Add(id))
            {
                errors.Add($"상품 ID 중복 · {id}");
            }
        }
        for (int i = 0; i < Products.Count; i++)
        {
            JToken pack = Products[i];
            long total = (long)pack["Amount"];
            long bonus = (long)pack["Bonus"];
            if (bonus < 0 || total <= bonus || total > int.MaxValue || string.IsNullOrWhiteSpace((string)pack["PreviewPrice"]))
            {
                errors.Add($"충전 {i + 1} · 기본 수량 1 이상, 보너스 0 이상, 합계 21억 4748만 3647 이하와 예시 가격이 필요해요.");
            }
        }
        for (int i = 0; i < Offers.Count; i++)
        {
            JToken offer = Offers[i];
            int item = (int)offer["ItemId"];
            if (item < 1 || item > 3 || !ItemCatalog.TryGetItem(item, out _) ||
                (int)offer["Count"] <= 0 || (int)offer["Cost"] <= 0)
            {
                errors.Add($"상품 {i + 1} · 등록된 아이템과 1 이상의 수량 및 가격을 선택하세요.");
            }
        }
        if (!string.IsNullOrEmpty(Address) && !IsValidAddress(Address))
        {
            errors.Add("서버 · 인증 정보와 쿼리 없이 HTTPS 기본 주소를 입력하세요. /shop은 앱에서 붙입니다.");
        }
        if ((int)Preview["SecretVersion"] < 1)
        {
            errors.Add("서버 · 보안 비밀 버전은 1 이상이어야 합니다.");
        }
        CheckAds(errors);
        return errors;
    }

    /// <summary>앱 ID와 광고 단위를 구분하고 출시 요청은 같은 게시자의 두 단위가 있을 때만 허용한다.</summary>
    private void CheckAds(List<string> errors)
    {
        if (!Regex.IsMatch(AppId, @"\Aca-app-pub-[0-9]{16}~[0-9]{10}\z") || (Production && AppId == TestAppId))
        {
            errors.Add("광고 · Android 앱 ID 형식과 테스트 앱 여부를 확인하세요.");
        }
        string battle = (string)Ads["androidBlessing"];
        string offline = (string)Ads["androidOfflineReward"];
        if (battle.Length > 0 && battle == offline)
        {
            errors.Add("광고 · 축복과 복귀 보상의 단위 ID가 같아요.");
        }
        foreach (string unit in new[] { battle, offline })
        {
            if (!Production && unit.Length == 0)
            {
                continue;
            }
            if (!Regex.IsMatch(unit, @"\Aca-app-pub-[0-9]{16}/[0-9]{10}\z") ||
                (Production && (unit.Split('/')[0] != AppId.Split('~')[0] || unit.StartsWith("ca-app-pub-3940256099942544/"))))
            {
                errors.Add("광고 · 운영 시 앱과 같은 게시자의 광고 단위 ID 2개를 입력하세요. 단위 ID에는 /가 들어갑니다.");
                break;
            }
        }
    }

    /// <summary>기기에서 상점 경로를 덧붙일 수 있는 HTTPS 기본 주소인지 확인한다.</summary>
    internal static bool IsValidAddress(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps &&
            !value.Any(char.IsWhiteSpace) && !value.Contains('\\') && string.IsNullOrEmpty(uri.UserInfo) &&
            string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) &&
            !uri.AbsolutePath.TrimEnd('/').EndsWith("/shop", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>검증된 상품 ID와 비밀 버전 번호, 환불 예약 선택만 PowerShell 파일 인자로 만든다.</summary>
    internal string GetScriptArguments()
    {
        if (GetErrors().Count != 0)
        {
            throw new InvalidOperationException("먼저 설정 검증 오류를 수정하세요.");
        }
        string packs = string.Join(" ", Products.Select((p, i) => $"-Pack{i + 1} {p["PlayId"]}"));
        string schedule = (bool)Preview["WithRefundSchedule"] ? " -WithRefundSchedule" : "";
        return @"-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File .\Server\Deploy\Deploy-Shop.ps1 " +
            $"{packs} -SecretVersion {Preview["SecretVersion"]}{schedule}";
    }

    /// <summary>복사하는 명령에는 항상 미리보기 인자만 넣는다.</summary>
    internal string GetPreviewCommand()
    {
        return "powershell.exe " + GetScriptArguments();
    }
}
