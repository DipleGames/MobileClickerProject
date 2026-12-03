using UnityEngine;

/// <summary>
/// 개인정보 처리방침 링크를 여는 기능을 제공한다.
/// </summary>
public static class PrivacyPolicyService
{
    private const string _privacyPolicyUrl = "https://sites.google.com/view/slashmonster-privacy"; // 공개된 개인정보 처리방침 주소

    /// <summary>
    /// 기기의 기본 브라우저에서 개인정보 처리방침을 연다.
    /// </summary>
    public static void Open()
    {
        Application.OpenURL(_privacyPolicyUrl);
    }
}
