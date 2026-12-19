using UnityEngine;
using UnityEngine.UI;

public class SkillRowReferences : MonoBehaviour
{
    public SkillBtn Controller; // 구매 요청 담당이다.
    public ActionRowUI UI; // 공통 행 표시와 버튼 참조다.
    public Button SelectButton; // 아이콘과 이름 영역에서 장착할 스킬을 고르는 버튼이다.
    public Button InfoButton; // 습득 여부에 관계없이 스킬 상세 정보를 여는 버튼이다.
    [System.NonSerialized] public UnityEngine.Events.UnityAction InfoAction; // 현재 행의 상세 정보 표시 콜백이다.
    [System.NonSerialized] public UnityEngine.Events.UnityAction SelectionAction; // 중앙 View가 연결한 장착 선택 콜백이다.
}
