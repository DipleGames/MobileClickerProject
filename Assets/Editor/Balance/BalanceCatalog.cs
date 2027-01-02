using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static BalancePage;
using static BalanceUnit;

internal sealed partial class BalanceBook
{
    private const string Root = "Assets/GameDatas/"; // 실제 게임 설정과 아이콘의 루트다.
    private const string Menu = "UI/Sprites/Icons/Menu/Menu_"; // 메뉴 공용 아이콘의 접두어다.
    private const string Upgrade = "UI/Sprites/Icons/Upgrade/Upgrade_"; // 강화 아이콘의 접두어다.
    public readonly Texture[] Icons = new Texture[11]; // 탭 번호에 대응하는 게임 아이콘이다.

    /// <summary>런타임 설정에서 편집 대상만 선별하고 핵심 배율에는 같은 필드를 연결한다.</summary>
    public void Load()
    {
        string[] paths =
        {
            Menu + "Selection", Menu + "Upgrade", Menu + "SpiritAwakening", Menu + "Skill",
            "Skill/Sprites/Icons/Skill_DeathCurse", "UI/Sprites/HUD/Coin/coin_pickup",
            "Artifact/Sprites/Awakening/Artifact_10026_PrimordialFlame", Menu + "Refinement",
            Menu + "SpiritAwakening", Menu + "Artifact", Menu + "Ads"
        };
        for (int i = 0; i < paths.Length; i++)
        {
            Icons[i] = LoadIcon(paths[i]);
        }
        AddStats(Hero);
        AddStats(BalancePage.Spirit);
        AddSkills();
        AddMonsters();
        AddGold();
        AddRebirth();
        AddRefinement();
        AddAwakening();
        AddCollectibles();
        Fields.AddRange(Rows.SelectMany(row => row.Fields));

        AddShortcut(Hero, "attackMultiplier", "용사 공격력", "강화 1회");
        AddShortcut(Hero, "abilityMultiplier", "용사 주문력", "강화 1회");
        AddShortcut(BalancePage.Spirit, "attackMultiplier", "정령 공격력", "강화 1회");
        AddShortcut(Skills, "damageGrowthMultiplier", "스킬 계수 증가", Rows.First(r => r.Page == Skills).Name + " · 강화 1회");
        AddShortcut(Monsters, "hpMultiplier", "몬스터 체력", "1계층 · 층마다");
        AddShortcut(Monsters, "laterStageHpMultiplier", "몬스터 체력", "2계층부터 · 층마다");
        AddShortcut(Monsters, "layerTransitionMultiplier", "계층 진입 체력", "50층 돌파마다");
        AddShortcut(Gold, "stageGoldMultiplier", "골드 드롭량", "2계층 외 · 층마다");
        AddShortcut(Rebirth, "stoneMultiplier", "영혼석 획득량", "환생 1회");
        AddShortcut(Rebirth, "damageCoefficient", "최종 데미지 계수", "영혼의 각인");
    }

    /// <summary>상세 탭에서 쓰는 입력 칸을 그대로 재사용한다.</summary>
    private void AddShortcut(BalancePage page, string path, string name, string note)
    {
        var field = Fields.First(f => f.Row.Page == page && f.Path == path);
        var shortcut = AddRow(Quick, "", name, field.Row.Source, field.Row.Icon ?? Icons[(int)page]);
        shortcut.Note = note;
        shortcut.Fields.Add(field);
    }

    /// <summary>경로가 바뀐 필수 설정은 누락된 파일 이름을 표시한다.</summary>
    private static T LoadAsset<T>(string path) where T : ScriptableObject
    {
        return AssetDatabase.LoadAssetAtPath<T>(Root + path + ".asset")
            ?? throw new InvalidOperationException($"설정을 찾지 못했습니다. {path}.asset");
    }

    /// <summary>콘텐츠 폴더에 추가된 같은 형식의 설정도 함께 가져온다.</summary>
    private static T[] FindAssets<T>(string folder) where T : ScriptableObject
    {
        return AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Root + folder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
    }

    /// <summary>화면 표시용 텍스처를 불러온다.</summary>
    private static Texture LoadIcon(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Root + path + ".png");
    }

    /// <summary>공격·주문·치명타 복리 성장과 확률·공격 간격의 상한을 구분한다.</summary>
    private void AddStats(BalancePage page)
    {
        bool hero = page == Hero;
        string folder = hero ? "Player/Configs/" : "Spirit/Configs/Stats/Spirit";
        string icon = Upgrade + (hero ? "" : "Spirit");
        var attack = LoadAsset<UpgradeableConfig>(folder + (hero ? "AttackConfig" : "AttackPowerConfig"));
        var row = AddRow(page, "복리 성장", "공격력", attack, LoadIcon(icon + (hero ? "Attack" : "Power")));
        row.Add(hero ? "baseAttack" : "baseAttackPower", "기본값");
        row.Add("attackMultiplier", "강화 증가율", Growth);
        if (hero)
        {
            row = AddRow(page, "복리 성장", "주문력", LoadAsset<AbilityConfig>(folder + "AbilityConfig"), LoadIcon(icon + "SpellPower"));
            row.Add("baseAbility", "기본값");
            row.Add("abilityMultiplier", "강화 증가율", Growth);
        }
        row = AddRow(page, "복리 성장", "치명타 피해", LoadAsset<UpgradeableConfig>(folder + "CriticalValueConfig"), LoadIcon(icon + "CriticalDamage"));
        row.Add("baseValue", "기본값", Multiplier);
        row.Add("valueBonus", "강화 증가율", Ratio);

        row = AddRow(page, "확률 성장", "치명타 확률", LoadAsset<UpgradeableConfig>(folder + "CriticalChanceConfig"), LoadIcon(icon + "CriticalChance"));
        row.Add("baseChance", "시작 확률", Percent, 0, 100);
        if (hero)
        {
            row = AddRow(page, "확률 성장", "골드 드롭 확률", LoadAsset<DropConfig>(folder + "DropConfig"), LoadIcon(icon + "GoldDrop"));
            row.Add("baseProb", "시작 확률", Percent, 0, 100);
        }
        else
        {
            row = AddRow(page, "공격 속도", "공격 간격", LoadAsset<SpiritAttackIntervalConfig>(folder + "AttackIntervalConfig"), LoadIcon(icon + "Interval"));
            row.Add("baseInterval", "시작 간격", Seconds, 0.1);
            row.Add("minimumInterval", "최소 간격", Seconds, 0.01);
            row.Add("maxLevel", "최대 Lv", Number, 1);
        }

        foreach (var stat in Rows.Where(r => r.Page == page))
        {
            if (stat.Fields[0].Path is "baseChance" or "baseProb")
            {
                stat.Add("maxChance", "최대 확률", Percent, 0, 100);
                stat.Add("maxLevel", "최대 Lv", Number, 2);
            }
            stat.Add("baseUpgradeCost", "기본 비용");
            stat.Add("upgradeCostMultiplier", "비용 증가율", Growth);
        }
    }

    /// <summary>스킬별 전투 계수와 습득·강화 조건을 두 표로 나눈다.</summary>
    private void AddSkills()
    {
        var skills = FindAssets<SkillConfig>("Skill/Configs/Definitions").OrderBy(s => s.skillID).ToArray();
        foreach (var skill in skills)
        {
            var row = AddRow(Skills, "타격당 피해와 재사용 시간", skill.skillName, skill, skill.skillIcon ? skill.skillIcon.texture : null);
            row.Add("skillMultiplier", "기본 계수", Multiplier);
            row.Add("damageGrowthMultiplier", "강화 증가율", Growth);
            row.Add("skillCoolTime", "쿨타임", Seconds, 0.01);
            row.Add("upgradeSettings.maxLevel", "최대 Lv");
        }
        foreach (var skill in skills)
        {
            var row = AddRow(Skills, "습득 조건과 강화 비용", skill.skillName, skill, skill.skillIcon ? skill.skillIcon.texture : null);
            row.Add("purchaseSettings.requiredClearedLayers", "돌파 계층");
            row.Add("purchaseSettings.requiredGold", "구매 골드");
            row.Add("upgradeSettings.baseUpgradeCost", "강화 비용");
            row.Add("upgradeSettings.upgradeCostMultiplier", "비용 증가율", Growth);
        }
    }

    /// <summary>층별 성장과 지역 보스, 계층 보스의 기본값·등급 보정을 분리한다.</summary>
    private void AddMonsters()
    {
        var stage = LoadAsset<StageConfig>("Stage/Configs/StageConfig");
        var row = AddRow(Monsters, "층별 체력", "몬스터 체력", stage, Icons[(int)Monsters]);
        row.Add("hpMultiplier", "1계층 증가율", Growth);
        row.Add("laterStageHpMultiplier", "2계층 이후", Growth);
        row.Add("layerTransitionMultiplier", "계층 진입", Multiplier, 1);
        row = AddRow(Monsters, "지역 보스", "5층마다", stage);
        row.Add("bossHpMultiplier", "1계층 체력", Multiplier, 1);
        row.Add("laterRegionBossMultiplier", "2계층 이후", Multiplier, 1);
        row.Add("regionBossDefensePercent", "방어력", Percent, 0, 100);

        var catalog = LoadAsset<LayerBossCatalog>("LayerBoss/Configs/LayerBossCatalog");
        using var serialized = new SerializedObject(catalog);
        var bosses = serialized.FindProperty("_bosses");
        for (int i = 0; i < bosses.arraySize; i++)
        {
            var boss = bosses.GetArrayElementAtIndex(i);
            row = AddRow(Monsters, "계층 보스 · 50층마다", boss.FindPropertyRelative("name").stringValue, catalog);
            row.Add(boss.propertyPath + ".monster.monsterHP", "기본 체력", Number, 1);
            row.Add(boss.propertyPath + ".healthMultiplier", "체력 배율", Multiplier, 1);
        }
        var ranks = serialized.FindProperty("_ranks");
        for (int i = 0; i < ranks.arraySize; i++)
        {
            var rank = ranks.GetArrayElementAtIndex(i);
            string name = rank.FindPropertyRelative("prefix").stringValue;
            row = AddRow(Monsters, "계층 보스 등급", string.IsNullOrEmpty(name) ? "기본" : name, catalog);
            row.Add(rank.propertyPath + ".healthMultiplier", "체력 보정", Multiplier, 0.01);
            row.Add(rank.propertyPath + ".defensePercent", "방어력", Percent, 0, 100);
        }
    }

    /// <summary>정산 최고층의 골드 성장과 계층별 진입 배율을 연결한다.</summary>
    private void AddGold()
    {
        var drop = LoadAsset<DropConfig>("Player/Configs/DropConfig");
        var row = AddRow(Gold, "드롭 1회 기준", "골드", drop, Icons[(int)Gold]);
        row.Add("baseGold", "기본 골드", Number, 1);
        row.Add("stageGoldMultiplier", "2계층 외", Growth);
        row.Add("secondLayerGoldMultiplier", "2계층", Growth);
        row.Add("trainingGoldMultiplier", "훈련 지급률", Ratio, 0, 100);
        int count = drop.layerEntryGoldMultipliers.Length;
        for (int i = 0; i < count; i++)
        {
            string label = $"{i + 2}계층" + (i == count - 1 ? "부터" : " 진입");
            row = AddRow(Gold, "계층 진입 · 층별 증가율 대신 적용", label, drop);
            row.Add($"layerEntryGoldMultipliers.Array.data[{i}]", "진입 배율", Multiplier, 1);
        }
    }

    /// <summary>환생 조건과 영혼의 각인 성장, 레벨당 포인트 지급량과 개별 각인 비용을 연결한다.</summary>
    private void AddRebirth()
    {
        var config = RebirthConfig.Current;
        var row = AddRow(Rebirth, "환생 조건", "환생", config, Icons[(int)Rebirth]);
        row.Add("firstStage", "최초 환생", Stage, 1);
        row.Add("repeatStage", "반복 환생", Stage, 1);
        row.Add("stoneMultiplier", "영혼석 배율", Multiplier, RebirthConfig.MinRewardRate, RebirthConfig.MaxRewardRate);
        row = AddRow(Rebirth, "영혼의 각인", "각인 성장", config);
        row.Add("baseStones", "기본 요구량", Number, 1);
        row.Add("stonesPerLevel", "레벨당 추가", Number, 1);
        row.Add("damageCoefficient", "최종뎀 계수", Multiplier);
        row = AddRow(Rebirth, "개별 각인", "분배 포인트", config);
        row.Add("pointsPerLevel", "레벨당 지급량", Number, 1, RebirthConfig.MaxPointsPerLevel);
        row.Add("levelsPerStep", "비용 증가 주기", Level, 1);
    }

    /// <summary>재련 시 바뀌는 공격력과 최대 분노 배율을 연결한다.</summary>
    private void AddRefinement()
    {
        var config = LoadAsset<RefinementConfig>("Refinement/Configs/RefinementConfig");
        var row = AddRow(Refinement, "재련 효과", "공격력", config, Icons[(int)Refinement]);
        row.Add("_attackBonusPerLevel", "일반 단계", Ratio);
        row.Add("_weaponChangeAttackBonus", "무기 교체", Ratio);
        row.Add("_efficiencyPerLayer", "계층당 효율", Ratio);
        using var serialized = new SerializedObject(config);
        int count = serialized.FindProperty("_maxRageMultipliers").arraySize;
        for (int i = 0; i < count; i++)
        {
            row = AddRow(Refinement, "무기별 최대 분노", $"+{i * RefinementConfig.WeaponChangeInterval} 재련", config);
            row.Add($"_maxRageMultipliers.Array.data[{i}]", "최대 분노", Multiplier, 1);
        }
    }

    /// <summary>정령의 각성 단계에 해당하는 단일 보너스와 성장 요구량을 연결한다.</summary>
    private void AddAwakening()
    {
        const string folder = "Spirit/Configs/Awakening/";
        var growth = LoadAsset<SpiritGrowthConfig>(folder + "SpiritGrowthConfig");
        var row = AddRow(Awakening, "진화 규칙", "정령 성장", growth, Icons[(int)Awakening]);
        row.Add("_feedInterval", "먹이 간격", Seconds, 0.1);
        row.Add("_earlyEvolutionPercent", "조기 진화", Percent, 0, 100);
        var config = LoadAsset<SpiritAwakeningEffectConfig>(folder + "SpiritAwakeningEffects");
        using var serialized = new SerializedObject(config);
        int count = serialized.FindProperty("_stages").arraySize;
        for (int i = 0; i < count; i++)
        {
            row = AddRow(Awakening, "각성 단계별 효과", $"{i + 1}단계", config);
            row.Add($"_stages.Array.data[{i}].bonusPercent", "공격력 증가", Percent);
            row = AddRow(Awakening, "단계별 진화 요구량", $"{i + 1}단계", growth);
            row.Add($"_thresholds.Array.data[{i}]", "필요 정수", Number, 1);
        }
    }

    /// <summary>유물 효과와 해금 수치, 축복의 지속시간과 배율을 읽는다.</summary>
    private void AddCollectibles()
    {
        string[] effects = { "용사 공격력", "치명타 확률", "치명타 피해", "골드 획득량", "정령 공격력", "스킬 피해량", "쿨타임 감소", "오프라인 보상" };
        foreach (var item in FindAssets<ArtifactConfig>("Artifact/Configs").OrderBy(a => a.artifactId))
        {
            var row = AddRow(Artifacts, "유물별 획득 조건과 효과", item.artifactName, item, item.icon ? item.icon.texture : null);
            row.Add("condition.requiredValue", "해금 수치", Number, 1);
            for (int i = 0; i < item.effects.Count; i++)
            {
                var type = item.effects[i].effectType;
                var unit = type == ArtifactEffectType.CriticalChance ? Points : Ratio;
                row.Add($"effects.Array.data[{i}].value", effects[(int)type], unit);
            }
            row.Note = string.Join(" · ", item.effects.Select(e => effects[(int)e.effectType]));
        }
        foreach (var buff in FindAssets<BuffConfig>("Buff/Configs").OrderBy(b => b.buffType))
        {
            var row = AddRow(Buffs, "축복 효과", buff.buffName, buff, buff.icon ? buff.icon.texture : null);
            row.Add("multiplier", "효과 배율", Multiplier, 0.01);
            row.Add("durationSeconds", "지속 시간", Seconds, 1);
        }
    }
}
