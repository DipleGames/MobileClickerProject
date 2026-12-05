using UnityEngine;

[CreateAssetMenu(fileName = "BuffConfig", menuName = "Config/BuffConfig")]
public class BuffConfig : ScriptableObject
{
    public BuffType buffType; // 축복 대상 능력치다.
    public string buffName; // 표시 이름이다.
    public string description; // 효과 설명이다.
    public Sprite icon; // 목록 아이콘이다.
    [Min(0.01f)] public float multiplier = 2f; // 효과 배율이다.
    [Min(1f)] public float durationSeconds = 600f; // 실제 시간 기준 지속시간이다.
}
