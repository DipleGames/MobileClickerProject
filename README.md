<div align="center">
  <img src="Assets/GameDatas/UI/Sprites/logo.png" width="340" alt="슬래시 몬스터 · Slash Monster">
  <p><strong>터치로 4연타를 잇고, 정령과 함께 제한 시간 안에 보스를 쓰러뜨리세요.</strong></p>
  <p>Android · 2D 방치형 클리커 RPG · Unity 6 · C# · 1인 개발</p>
</div>

## 전투와 성장

| 시스템 | 플레이 방식 |
| :--- | :--- |
| **4연속 베기** | 화면을 누를 때마다 다음 베기로 이어지고 검기가 날아갑니다. |
| **정령과 스킬** | 정령은 자동으로 공격합니다. 정령의 공격 속도를 높이고, 강화한 스킬을 슬롯에 장착해 보세요. |
| **보스와 지역** | 5스테이지마다 보스전이 열립니다. 제한 시간 안에 보스를 쓰러뜨리며 10스테이지를 클리어할 때마다 다음 지역으로 넘어갑니다. |
| **유물 수집** | 누적 공격 횟수와 보스 처치 등 조건을 달성하면 유물이 해금되고 능력치가 오릅니다. |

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

골드를 써서 공격력을 확실히 올릴까요, 한 단계 더 재련해 볼까요?

재련 결과는 **성공(+1) · 유지(±0) · 실패(−1)** 중 하나입니다. 단계가 높아질수록 공격력 배율은 커지고 성공 확률은 낮아집니다.

**5단계마다** 검의 모습이 달라집니다. 새 검은 대기 자세부터 4연타, 스킬, 축복까지 모든 동작에 반영됩니다.

---

<details>
<summary><strong>개발 노트 · Unity 구현과 소스 코드</strong></summary>

- [스테이지 생성](Assets/Scripts/Data/StageDataGenerator.cs) — 스테이지 번호로 지역과 몬스터를 정하고 성장 계수로 체력을 계산합니다.
- [재련 판정](Assets/Scripts/Manager/RefinementManager.cs) — [단계별 확률표](Assets/GameDatas/Refinement/RefinementTable.tsv)와 [비용·공격력 설정](Assets/Scripts/Data/Config/RefinementConfig.cs)을 분리해 각각 조정합니다.
- [무기 편집기](Assets/Editor/WeaponSprites/WeaponMotionExporter.cs) — 46개 자세에 검 7종을 합성해 스프라이트 322장과 애니메이션 클립 49개를 일괄 출력합니다.
- [모션 교체](Assets/Scripts/Object/Player.cs) — 재련 구간이 바뀌면 `AnimatorOverrideController`로 기존 공격 순서를 유지하며 클립 7개를 교체합니다.

</details>
