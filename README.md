<div align="center">
  <img src="Assets/GameDatas/UI/Sprites/logo.png" width="340" alt="슬래시 몬스터 · Slash Monster">
  <p><strong>터치로 4연타를 잇고, 정령과 함께 제한 시간 안에 보스를 쓰러뜨리세요.</strong></p>
  <p>Android · 2D 방치형 클리커 RPG · Unity 6 · C# · 1인 개발</p>
</div>

## 전투와 원정

| 4연속 베기 | 정령의 자동 공격 |
| :---: | :---: |
| <img src="Assets/GameDatas/UI/Sprites/Icon/Menu/Menu_Battle.png" height="56" alt="전투"><br>터치할 때마다 검기를 날리며 네 가지 베기 동작을 차례로 이어갑니다. | <img src="Assets/GameDatas/Spirit/Sprites/Spirit_Attack_02.png" height="56" alt="공격하는 정령"><br>정령은 스스로 투사체를 발사합니다. 골드로 공격력을 높이거나 발사 간격을 줄여 보세요. |
| **스킬 장착** | **시간제한 보스전** |
| <img src="Assets/GameDatas/UI/Sprites/Icon/Skill/Skill_CriticalHit.png" height="48" alt="급소 강타"> <img src="Assets/GameDatas/UI/Sprites/Icon/Skill/Skill_ThunderBolt.png" height="48" alt="썬더 볼트"><br>급소 강타와 썬더 볼트를 강화해 원하는 슬롯에 장착하세요. 짧게 누르면 발동하고 길게 누르면 해제됩니다. | <img src="Assets/GameDatas/Monster/Sprites/101/101_Idle_01.png" height="64" alt="지역 보스"><br>5스테이지마다 보스가 등장합니다. 제한 시간 안에 쓰러뜨리고 10스테이지마다 새 지역에 도전하세요. |

## 유물과 축복

<p align="center">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Artifact/Artifact_0_BloodGauntlet.png" width="56" alt="피의 건틀릿">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Artifact/Artifact_1_SoulSkull.png" width="56" alt="영혼의 해골">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Artifact/Artifact_2_GoldenChalice.png" width="56" alt="황금 성배">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Artifact/Artifact_3_TimeHourglass.png" width="56" alt="시간의 모래시계">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Artifact/Artifact_4_AncientRune.png" width="56" alt="고대의 룬">
</p>

**유물 5종**은 플레이 기록에 따라 해금됩니다. 보스를 세 번 쓰러뜨리면 **영혼의 해골**을 얻습니다. 터치 횟수, 광고 시청 횟수, 최고 스테이지, 스킬 사용 횟수로도 각각 유물을 얻을 수 있습니다.

<p align="center">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_AttackPower.png" width="44" alt="공격력">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_SpiritAttack.png" width="44" alt="정령 공격력">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_SpiritAttackSpeed.png" width="44" alt="정령 공격 속도">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_SkillCooldown.png" width="44" alt="스킬 재사용 시간">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_GoldGain.png" width="44" alt="골드 획득량">
  <img src="Assets/GameDatas/UI/Sprites/Icon/AdBuff/AdBuff_GoldDropRate.png" width="44" alt="골드 드롭 확률">
</p>

**축복 6종**은 보상형 광고를 시청하면 **10분간** 적용됩니다. 보스전에서 스킬을 더 자주 쓰고 싶다면 재사용 시간을 30% 줄여 주는 **마력의 축복**을 선택하세요.

## 무기 재련

<div align="center">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Refinement/Weapon_00.png" width="11%" alt="+0">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Refinement/Weapon_05.png" width="11%" alt="+5">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Refinement/Weapon_10.png" width="11%" alt="+10">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Refinement/Weapon_15.png" width="11%" alt="+15">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Refinement/Weapon_20.png" width="11%" alt="+20">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Refinement/Weapon_25.png" width="11%" alt="+25">
  <img src="Assets/GameDatas/UI/Sprites/Icon/Refinement/Weapon_30.png" width="11%" alt="+30">
  <p><strong>+0에서 +30까지 · 일곱 가지 무기 외형</strong></p>
</div>

골드로 재련하면 **성공(+1) · 유지(±0) · 실패(−1)** 중 하나가 결정됩니다. 단계가 높아질수록 공격력 배율은 커지고 성공 확률은 낮아집니다. **5단계마다** 모든 동작에서 검의 모습이 바뀝니다.

## 오프라인 보상

게임을 다시 켜면 자리를 비운 시간과 유물 효과에 따라 골드를 받습니다. 모은 골드로 용사와 정령을 강화하거나 다음 재련에 도전하세요.

---

<details>
<summary><strong>개발 노트 · Unity 구현과 소스 코드</strong></summary>

- [스테이지 생성](Assets/Scripts/Data/StageDataGenerator.cs) — 스테이지 번호로 지역과 몬스터를 정하고 성장 계수로 체력을 계산합니다.
- [정령](Assets/Scripts/Object/Spirit.cs) · [스킬 슬롯](Assets/Scripts/Skill/SkillExecutor.cs) — 정령은 공격 간격에 따라 투사체를 발사하고, 스킬은 슬롯 입력에 따라 발동합니다.
- [유물](Assets/Scripts/Manager/ArtifactManager.cs) · [축복](Assets/Scripts/Manager/BuffManager.cs) — 누적 기록으로 해금한 효과와 시간이 지나면 만료되는 효과를 따로 관리합니다.
- [저장](Assets/Scripts/Manager/SaveManager.cs) · [복귀 보상](Assets/Scripts/Manager/GameManager.cs) — 저장 시각과 복귀 시각의 차이에 유물 보너스를 적용해 골드를 지급합니다.
- [재련 판정](Assets/Scripts/Manager/RefinementManager.cs) — [단계별 확률표](Assets/GameDatas/Refinement/RefinementTable.tsv)와 [비용·공격력 설정](Assets/Scripts/Data/Config/RefinementConfig.cs)을 분리해 각각 조정합니다.
- [무기 편집기](Assets/Editor/WeaponSprites/WeaponMotionExporter.cs) — 46개 자세에 검 7종을 합성해 스프라이트 322장과 애니메이션 클립 49개를 일괄 출력합니다.
- [모션 교체](Assets/Scripts/Object/Player.cs) — 재련 구간이 바뀌면 `AnimatorOverrideController`로 기존 공격 순서를 유지하며 클립 7개를 교체합니다.

</details>
