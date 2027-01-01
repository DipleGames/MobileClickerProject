using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>각 콘텐츠가 소유하는 해금 문구, 그림과 실제 버튼의 아이콘이다.</summary>
[Serializable]
public sealed class ContentUnlockNotice
{
    public string title; // 중앙에 표시할 해금 제목이다.
    [TextArea] public string description; // 콘텐츠를 소개하는 짧은 설명이다.
    public Sprite background; // 연출 배경으로 사용할 그림이다.
    public Image destination; // 표시할 스프라이트와 비행 종착점을 함께 제공하는 HUD 아이콘이다.
}

/// <summary>콘텐츠별 해금 판단과 분리해 전투 HUD의 공개 순서와 일시정지를 관리한다.</summary>
public sealed class ContentUnlockPresenter : MonoBehaviour
{
    [SerializeField] private LayerGateMotion _gateMotion; // 같은 층에서 먼저 열릴 계층 입구다.
    [SerializeField] private ContentUnlockView _view; // 모든 알림이 공유하는 전체 화면 연출이다.

    private readonly Queue<(ContentUnlockNotice notice, string milestone, GameObject entry)> _pending = new(); // 재생 중인 항목을 맨 앞에 둔다.
    private GameManager _pausedGame; // 이 연출이 직접 정지한 전투만 재개한다.

    public bool IsPlaying => _pending.Count > 0;

    /// <summary>해금이 확정된 순서대로 등록하고 첫 요청에서만 입력을 차단한다.</summary>
    public void Enqueue(ContentUnlockNotice notice, string milestone, GameObject entry)
    {
        _pending.Enqueue((notice, milestone, entry));
        if (_pending.Count == 1)
        {
            StartCoroutine(PlayPending());
        }
    }

    /// <summary>입구 개방을 기다린 뒤 전투를 정지한다. 이미 정지된 경우에는 멈춘 입구 연출을 기다리지 않는다.</summary>
    private IEnumerator PlayPending()
    {
        GameManager game = GameManager.Instance;
        _view.gameObject.SetActive(true);
        while (_gateMotion != null && _gateMotion.IsOpening && !game.IsPaused)
        {
            yield return null;
        }

        if (!game.IsPaused)
        {
            game.PauseGame();
            _pausedGame = game;
        }

        while (_pending.Count > 0)
        {
            var (notice, milestone, entry) = _pending.Peek();
            if (entry != null && notice.destination != null)
            {
                yield return _view.Play(notice, milestone, entry);
            }
            RevealNextEntry();
        }
        EndPresentation();
    }

    /// <summary>연출이 중단되더라도 이미 열린 콘텐츠에 진입할 수 있게 한다.</summary>
    private void RevealNextEntry()
    {
        GameObject entry = _pending.Dequeue().entry;
        if (entry != null && !entry.activeSelf)
        {
            entry.SetActive(true);
        }
    }

    /// <summary>화면을 닫고 연출이 소유한 일시정지를 해제한다.</summary>
    private void EndPresentation()
    {
        _view.gameObject.SetActive(false);
        if (_pausedGame != null)
        {
            _pausedGame.ResumeGame();
            _pausedGame = null;
        }
    }

    /// <summary>HUD가 사라지면 대기 중인 알림과 입력 차단을 정리한다.</summary>
    private void OnDisable()
    {
        StopAllCoroutines();
        while (_pending.Count > 0)
        {
            RevealNextEntry();
        }
        EndPresentation();
    }
}
