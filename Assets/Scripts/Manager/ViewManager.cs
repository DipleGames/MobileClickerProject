using UnityEngine;

public class ViewManager : SingleTon<ViewManager>
{
    public GameView gameView;
    public MonsterView monsterView;
    public MenuView menuView;
    public ArtifactView artifactView;
}
