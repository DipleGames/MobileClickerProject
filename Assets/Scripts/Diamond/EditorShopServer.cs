#if UNITY_EDITOR
using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

/// <summary>재생 중에는 로컬 상점 서버 하나를 공유하고 직접 띄운 서버만 종료한다.</summary>
[InitializeOnLoad]
internal static class EditorShopServer
{
    internal const string Address = "http://127.0.0.1:5184"; // 모의 결제 전용 루프백 주소다.
    private static CancellationTokenSource _play; // 재생을 멈추면 진행 중인 연결 확인도 취소한다.
    private static Task<bool> _startup; // 로비 로그인과 재생 시작이 같은 준비 작업을 기다린다.
    private static Process _launcher; // Unity가 실행한 dotnet run의 빌드 실패를 감지한다.
    private static string _sessionFile; // 빌드 도중 재생이 끝나도 자식 서버가 남지 않도록 한다.

    /// <summary>도메인 재로드를 끈 에디터에서도 재생 종료와 스크립트 교체를 처리한다.</summary>
    static EditorShopServer()
    {
        EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += StopServer;
        EditorApplication.quitting += StopServer;
    }

    /// <summary>첫 씬을 여는 동안 서버 빌드와 연결을 시작한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void StartServer()
    {
        _ = EnsureReadyAsync();
    }

    /// <summary>진행 중인 시작 요청은 합치고 새로고침 때는 실제 서버 상태를 다시 조회한다.</summary>
    internal static Task<bool> EnsureReadyAsync()
    {
        if (!EditorShopGuest.Enabled || !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return Task.FromResult(false);
        }

        _play ??= new CancellationTokenSource();
        if (_startup == null || _startup.IsCompleted)
        {
            _startup = ConnectAsync(_play.Token);
        }
        return _startup;
    }

    /// <summary>수동 실행한 모의 서버가 있으면 재사용하고, 포트가 비었을 때만 실행한다.</summary>
    private static async Task<bool> ConnectAsync(CancellationToken cancellation)
    {
        try
        {
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            {
                Timeout = TimeSpan.FromSeconds(2)
            };
            if (_launcher != null && _launcher.HasExited)
            {
                ReleaseServer();
            }
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (timer.Elapsed < TimeSpan.FromSeconds(60))
            {
                string session = await GetServerSessionAsync(client, cancellation);
                cancellation.ThrowIfCancellationRequested();
                if (session == string.Empty || session != null && session == Path.GetFileName(_sessionFile))
                {
                    return true;
                }
                if (session == null && _launcher == null)
                {
                    LaunchServer();
                }
                if (_launcher != null && _launcher.HasExited)
                {
                    throw new InvalidOperationException("상점 서버가 종료됐습니다. .NET 10 SDK와 서버 빌드를 확인해 주세요.");
                }
                // 빠르게 다시 재생한 경우 이전 서버가 포트를 반납할 때까지 기다린다.
                await Task.Delay(250, cancellation);
            }
            throw new TimeoutException("로컬 서버 시작 시간이 초과되었습니다.");
        }
        catch (Exception error)
        {
            if (!cancellation.IsCancellationRequested)
            {
                ReleaseServer();
                Debug.LogWarning($"다이아 상점 연결 실패 · {error.Message}");
            }
            return false;
        }
    }

    /// <summary>서버의 재생 세션을 조회한다. 응답이 없으면 재시도하고 재생 종료 시에만 확인을 중단한다.</summary>
    private static async Task<string> GetServerSessionAsync(HttpClient client, CancellationToken cancellation)
    {
        const string prefix = "slash-monster-editor/";
        try
        {
            using var response = await client.GetAsync(Address + "/shop/editor", cancellation);
            string name = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode || !name.StartsWith(prefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("5184 포트에서 다른 서비스가 응답했습니다.");
            }
            return name.Substring(prefix.Length);
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            // Windows에서 빈 포트의 연결 거절보다 HttpClient의 개별 요청 제한 시간이 먼저 끝날 수 있다.
            return null;
        }
    }

    /// <summary>콘솔 창 없이 Editor 프로필로 실행하고 이 재생에서만 유효한 파일을 전달한다.</summary>
    private static void LaunchServer()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        var start = new ProcessStartInfo("dotnet", "run --launch-profile Editor")
        {
            WorkingDirectory = Path.Combine(root, "Server", "SlashMonster.Api"),
            UseShellExecute = false,
            CreateNoWindow = true
        };
        _sessionFile = Path.GetTempFileName();
        start.EnvironmentVariables["SLASH_MONSTER_EDITOR_SESSION"] = _sessionFile;
        _launcher = Process.Start(start);
    }

    /// <summary>씬 이동이나 일시정지에는 서버를 유지한다.</summary>
    private static void HandlePlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            StopServer();
        }
    }

    /// <summary>이전 재생의 비동기 작업이 다음 재생의 서버를 건드리지 않게 한다.</summary>
    private static void StopServer()
    {
        _play?.Cancel();
        _play?.Dispose();
        _play = null;
        _startup = null;
        ReleaseServer();
    }

    /// <summary>자동 실행한 서버에만 종료를 알린다. 포트를 점유한 프로세스를 강제 종료하지 않는다.</summary>
    private static void ReleaseServer()
    {
        _launcher?.Dispose();
        _launcher = null;
        if (_sessionFile != null)
        {
            File.Delete(_sessionFile);
            _sessionFile = null;
        }
    }
}
#endif
