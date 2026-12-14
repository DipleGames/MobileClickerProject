using UnityEngine;

public class ViewContainer : SingleTon<ViewContainer>
{
    public GameView gameView;
    public MonsterView monsterView;
    public MenuView menuView;
    public ArtifactView artifactView;
    public SkillView skillView; // 슬롯 여섯 개와 스킬 목록의 화면 표시 담당이다.
    public VolumeView volumeView;
    public RefinementView refinementView;
}
