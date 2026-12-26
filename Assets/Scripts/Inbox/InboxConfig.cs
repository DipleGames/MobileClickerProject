using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>공지와 우편의 원격 설정 형식을 해석한다. 인스펙터 초안도 같은 규칙으로 확인한다.</summary>
public sealed class InboxConfig
{
    public const string NoticesKey = "notices_v1"; // 로비 공지 목록의 원격 설정 키다.
    public const string MailKey = "mailbox_v1"; // 전체 프로필에 공개할 보상 우편 목록의 원격 설정 키다.

    public InboxMessage[] Notices { get; }
    public InboxMessage[] Mails { get; }

    /// <summary>두 목록 중 형식이 잘못된 쪽만 null로 두고 미등록 키는 빈 목록으로 유지한다.</summary>
    private InboxConfig(string noticesJson, string mailJson)
    {
        if (TryReadList(noticesJson, false, out InboxMessage[] notices))
        {
            Notices = notices;
        }
        else
        {
            UnityEngine.Debug.LogWarning($"공지 설정을 확인하세요. {NoticesKey}");
        }
        if (TryReadList(mailJson, true, out InboxMessage[] mails))
        {
            Mails = mails;
        }
        else
        {
            UnityEngine.Debug.LogWarning($"우편 ID와 보상 설정을 확인하세요. {MailKey}");
        }
    }

    /// <summary>한 번의 온라인 조회로 받은 공지와 우편을 구분하고 캐시나 조회 실패 시에는 결과를 반환하지 않는다.</summary>
    internal static async Task<InboxConfig> FetchAsync()
    {
        string[] values = await RemoteConfigManager.FetchLiveJsonAsync(NoticesKey, MailKey);
        return values == null ? null : new InboxConfig(values[0], values[1]);
    }

    /// <summary>게시 전 빈 키는 빈 목록으로 취급한다. 중복 ID나 잘못된 항목이 있으면 해당 목록만 거부한다.</summary>
    public static bool TryReadList(string json, bool isMail, out InboxMessage[] messages)
    {
        messages = Array.Empty<InboxMessage>();
        if (json == null)
        {
            return true;
        }

        try
        {
            using var input = new StringReader(json);
            using var reader = new JsonTextReader(input) { DateParseHandling = DateParseHandling.None };
            JObject root = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read() || root.Count != 1 || root[isMail ? "mails" : "notices"] is not JArray entries)
            {
                return false;
            }

            var ids = new HashSet<int>();
            var result = new InboxMessage[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] is not JObject entry || entry.Count != (isMail ? 4 : 2) ||
                    !TryReadText(entry["title"], 30, out string title) || title.Contains('\n') || title.Contains('\r') ||
                    !TryReadText(entry["body"], 1000, out string body))
                {
                    return false;
                }

                int id = 0;
                PlayerReward reward = default;
                if (isMail && (!RewardJson.TryReadPositiveInteger(entry["id"], out id) || !ids.Add(id) ||
                    entry["reward"] is not JObject attachment || !RewardJson.TryReadReward(attachment, out reward)))
                {
                    return false;
                }
                result[i] = new InboxMessage(title, body, id, reward);
            }
            messages = result;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>문자열 입력만 허용하고 표시할 수 없는 빈 내용과 너무 긴 문구를 거부한다.</summary>
    private static bool TryReadText(JToken token, int limit, out string text)
    {
        text = token?.Type == JTokenType.String ? token.ToString().Trim() : null;
        return !string.IsNullOrWhiteSpace(text) && text.Length <= limit;
    }
}
