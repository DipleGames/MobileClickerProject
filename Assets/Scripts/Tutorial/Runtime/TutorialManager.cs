using System.Collections;
using UnityEngine;

/// <summary>훈련 단계를 순서대로 진행하고 입력이 확정되면 다음 동작을 요청한다.</summary>
public sealed class TutorialManager : MonoBehaviour
{
    [SerializeField] private TutorialCatalog _catalog; // 문구와 연출 시간, 대상 스킬
    [SerializeField] private TutorialView _view; // 정령과 손가락, 명패 및 건너뛰기
    private readonly TutorialFlow _flow = new(); // 이번 훈련에서만 쓰는 수치
    private readonly TutorialEventListener _input = new(); // 현재 안내에서 허용한 터치
    private TutorialStage _stage; // 로비에서 입장한 훈련장
    private bool _leaving; // 건너뛰기와 마지막 적중의 중복 종료 차단

    /// <summary>훈련장과 프리팹을 연결하고 몬스터를 불러오는 동안에도 건너뛰기를 허용한다.</summary>
    internal void Begin(TutorialStage stage)
    {
        _stage = stage;
        _view.SkipButton.onClick.AddListener(SkipTraining);
        _view.ShowSkipOnly();
        StartCoroutine(RunTrainingRoutine());
    }

    /// <summary>장면 이탈 시 남은 입력 구독을 정리한다.</summary>
    private void OnDestroy()
    {
        _input.Close();
        if (_view != null && _view.SkipButton != null)
        {
            _view.SkipButton.onClick.RemoveListener(SkipTraining);
        }
    }

    /// <summary>안내한 입력을 한 번 받으면 다음 동작이 끝날 때까지 건너뛰기만 남긴다.</summary>
    private IEnumerator WaitForActionRoutine(TutorialStep step)
    {
        TutorialStepDefinition entry = _catalog.GetStep(step);
        RectTransform target = _stage.Targets.EnableStep(step, _flow.Slot, _input);
        string message = entry.message.Replace("{skill}", _catalog.Skill.skillName);
        if (step == TutorialStep.Attack)
        {
            message = message.Replace("{hits}", _flow.RemainingHits.ToString());
        }
        _view.Show(entry, target, message, null);
        while (_input.Waiting)
        {
            yield return null;
        }
        _view.ShowSkipOnly();
    }

    /// <summary>첫 전투 후 분노 게이지를 보여주고 강화, 스킬 장착과 성장 메뉴를 거쳐 보스에게 스킬을 시전한다.</summary>
    private IEnumerator RunTrainingRoutine()
    {
        yield return _stage.Battle.LoadMonstersRoutine();
        if (!_stage.Battle.IsReady)
        {
            _stage.Battle.ShowLoadFailure();
            yield break;
        }
        yield return FightRoutine(TutorialEncounter.First, TutorialStep.Attack);
        TutorialStepDefinition rage = _catalog.GetStep(TutorialStep.RageGauge);
        _view.Show(rage, _stage.Battle.RagePanel, rage.message, null);
        yield return _stage.Battle.PlayRageDemoRoutine(rage.seconds);
        yield return UpgradeRoutine();
        yield return FightRoutine(TutorialEncounter.AfterUpgrade, TutorialStep.SecondAttack);
        yield return EquipSkillRoutine();
        yield return ExploreGrowthRoutine();
        yield return FightRoutine(TutorialEncounter.Boss, TutorialStep.Cast);
        FinishTraining(TutorialProgress.Completed);
    }

    /// <summary>허용한 터치마다 피해를 확정하고 그 결과를 표시한 뒤 다시 입력을 연다.</summary>
    private IEnumerator FightRoutine(TutorialEncounter encounter, TutorialStep step)
    {
        _flow.StartBattle(encounter);
        yield return _stage.Battle.ShowEnemyRoutine(_flow);
        SkillConfig skill = step == TutorialStep.Cast ? _catalog.Skill : null;
        while (_flow.Health > 0)
        {
            yield return WaitForActionRoutine(step);
            int damage = _flow.ApplyHit();
            yield return _stage.Battle.StrikeRoutine(_flow, damage, skill);
        }
    }

    /// <summary>처치 보상을 쓰고 강화 전후의 공격력을 명패로 비교한다.</summary>
    private IEnumerator UpgradeRoutine()
    {
        yield return WaitForActionRoutine(TutorialStep.OpenUpgrade);
        _stage.Menu.OpenUpgrade();
        yield return WaitForActionRoutine(TutorialStep.Upgrade);
        int before = _flow.Attack;
        _flow.UpgradeAttack();
        _stage.Battle.ShowGold(_flow.Gold);
        _stage.Battle.ShowAttack(_flow.Attack);
        _stage.Menu.ShowUpgrade(_flow);
        TutorialStepDefinition upgrade = _catalog.GetStep(TutorialStep.UpgradeResult);
        _view.Show(upgrade, null, upgrade.message, $"{before}  →  <color=#71FFCA>{_flow.Attack}</color>");
        yield return new WaitForSecondsRealtime(upgrade.seconds);
        yield return WaitForActionRoutine(TutorialStep.CloseUpgrade);
        _stage.Menu.SelectMenu(TutorialMenu.None);
    }

    /// <summary>스킬 습득과 장착을 진행하고 선택한 슬롯을 보스전까지 유지한다.</summary>
    private IEnumerator EquipSkillRoutine()
    {
        TutorialMenuView menu = _stage.Menu;
        yield return WaitForActionRoutine(TutorialStep.OpenSkills);
        menu.OpenSkills(_catalog.Skill);
        yield return WaitForActionRoutine(TutorialStep.SelectCard);
        menu.ShowSkillDetail();
        yield return WaitForActionRoutine(TutorialStep.Purchase);
        _flow.SpendGold();
        _stage.Battle.ShowGold(_flow.Gold);
        menu.ShowPurchase();
        yield return WaitForActionRoutine(TutorialStep.Equip);
        menu.ShowSlotChoices();
        yield return WaitForActionRoutine(TutorialStep.ChooseSlot);
        _flow.Slot = _input.Selection;
        menu.ShowEquippedSkill(_flow.Slot, _catalog.Skill.skillIcon);
    }

    /// <summary>유물 예시부터 연습 재련과 정수 흡수까지 하단 메뉴를 차례로 연다.</summary>
    private IEnumerator ExploreGrowthRoutine()
    {
        yield return WaitForActionRoutine(TutorialStep.OpenArtifacts);
        _stage.Menu.SelectMenu(TutorialMenu.Artifacts);
        yield return WaitForActionRoutine(TutorialStep.OpenForge);
        _stage.Menu.SelectMenu(TutorialMenu.Forge);
        yield return WaitForActionRoutine(TutorialStep.Refine);
        _flow.RefineWeapon();
        _stage.Growth.ShowRefinement();
        _stage.Battle.ShowAttack(_flow.Attack);
        yield return WaitForActionRoutine(TutorialStep.OpenAwakening);
        _stage.Menu.SelectMenu(TutorialMenu.Awakening);
        yield return WaitForActionRoutine(TutorialStep.Feed);
        yield return _stage.Growth.FeedRoutine();
        yield return WaitForActionRoutine(TutorialStep.CloseAwakening);
        _stage.Menu.SelectMenu(TutorialMenu.None);
    }

    /// <summary>처치나 패널 전환 중에도 대기 중인 입력과 연출을 즉시 중단한다.</summary>
    private void SkipTraining()
    {
        if (_leaving)
        {
            return;
        }
        StopAllCoroutines();
        FinishTraining(TutorialProgress.Skipped);
    }

    /// <summary>종료 입력을 한 번만 받고 저장과 로딩에 앞서 전환 연출을 시작한다.</summary>
    private void FinishTraining(TutorialProgress result)
    {
        _leaving = true;
        _input.Close();
        _view.SkipButton.onClick.RemoveListener(SkipTraining);
        TutorialTransition transition = _stage.Transition;
        _stage = null;
        StartCoroutine(transition.LeaveRoutine(result, _view, _catalog));
    }
}
