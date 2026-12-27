using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// <summary>한 번에 한 작업만 실행하고, 검사한 설정에 사용자가 동의한 경우에만 실제 배포를 요청한다.</summary>
internal sealed class ShopDeployment
{
    internal static readonly ShopDeployment Shared = new(RunPowerShellAsync); // 창을 다시 열어도 진행 중인 작업을 공유한다.
    private readonly Func<string, Action<string>, Task<int>> _run; // 모의 점검에서는 PowerShell 대신 고정 응답을 사용한다.
    private MonetizationSettings _checked; // 로컬 검사를 마친 상품표와 옵션 사본이다.
    private string _plan; // PowerShell이 확인한 배포 입력의 식별값이다.
    private volatile string _stage; // 작업 스레드에서 전달한 마지막 단계다.
    private string _receivedPlan; // 프로세스가 정상 종료한 경우에만 사용할 검사 결과다.
    private readonly Stopwatch _timer = new(); // 실행 중 경과 시간을 표시한다.
    private static readonly Dictionary<string, string> _steps = new()
    {
        { "start", "Windows PowerShell 시작" },
        { "files", "서버 소스와 배포 파일 확인" },
        { "changed", "파일이 변경됐습니다. 설정을 다시 불러오고 검사하세요" },
        { "client", "Play Games 웹 클라이언트 ID 확인" },
        { "catalog", "상품 ID·수량·비밀 버전 확인" },
        { "cli", "Google Cloud CLI 설치 확인" },
        { "account", "Google 로그인·결제 계정·서비스 계정 확인" },
        { "upload", "업로드 파일 목록 검사" },
        { "apis", "필요한 Google Cloud API 활성화" },
        { "secret", "보안 비밀 버전과 접근 권한 설정" },
        { "deploy", "Cloud Run 서버 빌드와 배포" },
        { "revision", "새 서버 버전과 주소 확인" },
        { "job", "환불 확인 작업 배포와 권한 설정" },
        { "schedule", "매시간 환불 확인 예약 설정" },
        { "scheduled", "환불 예약 완료" }
    }; // 외부 로그나 계정 정보를 노출하지 않고 알려진 단계만 표시한다.

    internal bool Busy => _timer.IsRunning;
    internal string Status => Busy ? $"{_steps[_stage]}   ·   {(int)_timer.Elapsed.TotalSeconds}초 경과" : Result;
    internal string Result { get; private set; }
    internal string Url { get; private set; }
    internal bool Failed { get; private set; }

    /// <summary>실행기만 교체해 실제 클라우드 접속 없이 확인·거절·성공·실패를 점검할 수 있다.</summary>
    internal ShopDeployment(Func<string, Action<string>, Task<int>> run)
    {
        _run = run;
    }

    /// <summary>마지막 검사와 현재 편집본이 모두 일치할 때만 배포를 허용한다.</summary>
    internal bool CanDeploy(MonetizationSettings data)
    {
        return !Busy && _plan != null && _checked != null && _checked.Matches(data);
    }

    /// <summary>버튼을 누를 때 저장본을 새로 대조하고 검사와 실제 적용의 실행 인자를 분리한다.</summary>
    internal async Task RunAsync(MonetizationSettings data, MonetizationFiles files, Func<string, bool> confirm = null)
    {
        if (Busy)
        {
            return;
        }
        bool apply = confirm != null;
        bool locked = false;
        Failed = false;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || !data.Matches(files.Read()))
            {
                throw new InvalidOperationException("재생과 컴파일이 끝난 뒤 저장된 설정을 다시 불러오세요.");
            }
            MonetizationSettings snapshot = data.Copy();
            string arguments = snapshot.GetScriptArguments() + " -Editor";
            if (apply)
            {
                if (!CanDeploy(snapshot))
                {
                    throw new InvalidOperationException("현재 설정으로 배포 전 검사를 진행하세요.");
                }
                if (!confirm(GetConfirmation(snapshot)))
                {
                    Result = "배포 취소 · 클라우드에 요청을 보내지 않았습니다.";
                    return;
                }
                arguments += " -CheckedPlan " + _plan + " -Apply";
                EditorApplication.LockReloadAssemblies();
                locked = true;
            }

            _checked = null;
            _plan = null;
            _receivedPlan = null;
            Url = null;
            _stage = "start";
            _timer.Restart();
            int code = await _run(arguments, ReadMarker);
            bool schedule = (bool)snapshot.Preview["WithRefundSchedule"];
            if (code != 0 || (apply ? Url == null || (schedule && _stage != "scheduled") : _receivedPlan == null))
            {
                Failed = true;
                string label = Url != null ? "서버 배포 후 예약 실패" : apply ? "배포 확인 실패" : "사전 검사 실패";
                Result = $"{label} · {_steps[_stage]}" + (code == 0 ? " · 완료 응답 누락" : $" (종료 코드 {code})");
                if (apply && _stage != "changed")
                {
                    Result += "\n일부 작업이 적용됐을 수 있습니다. Cloud Console에서 확인한 뒤 다시 시도하세요.";
                }
                return;
            }
            if (apply)
            {
                Result = schedule ? "테스트 서버 배포와 환불 예약 완료" : "테스트 서버 배포 완료";
            }
            else
            {
                _checked = snapshot;
                _plan = _receivedPlan;
                Result = "로컬 검사 통과 · 로그인, 권한, 결제 계정은 배포 실행 시 확인합니다.";
            }
        }
        catch (Exception error)
        {
            Failed = true;
            _plan = null;
            Result = error is InvalidOperationException ? error.Message : $"실행 실패 · {error.GetType().Name} · 파일과 PowerShell 설치를 확인하세요.";
        }
        finally
        {
            _timer.Stop();
            if (locked)
            {
                EditorApplication.UnlockReloadAssemblies();
            }
        }
    }

    /// <summary>청구 가능성, 대상 서버, 상품, 예약 여부를 적용 전에 명시한다.</summary>
    private static string GetConfirmation(MonetizationSettings data)
    {
        string packs = string.Join("\n", data.Products.Select(p => $"{p["PlayId"]}   →   {p["Amount"]}개"));
        string schedule = (bool)data.Preview["WithRefundSchedule"]
            ? "매시간 환불 확인 작업을 생성하거나 갱신합니다." : "기존 환불 예약은 변경하지 않습니다.";
        return "Google Cloud 프로젝트 slash-monster · 서울\nslash-monster-shop-test (테스트 구매 전용)\n\n" +
            packs + $"\n보안 비밀 버전 {data.Preview["SecretVersion"]} · 교환 상품 3종\n{schedule}\n\n" +
            "Play Console에 등록한 상품 ID와 일치하는지 확인하세요.\n" +
            "API와 접근 권한을 설정하고 외부 접속이 가능한 서버를 생성하거나 업데이트합니다. 실제 비용이 발생할 수 있습니다.\n\n" +
            "실행 후에는 창을 닫아도 계속 진행됩니다. 배포할까요?";
    }

    /// <summary>서버 URL, 검사 식별값과 단계 이름 외의 출력은 사용하지 않는다.</summary>
    private void ReadMarker(string line)
    {
        if (line.StartsWith("SHOP_STAGE ", StringComparison.Ordinal) && _steps.ContainsKey(line.Substring(11)))
        {
            _stage = line.Substring(11);
        }
        else if (Regex.IsMatch(line, @"\ASHOP_CHECKED [A-F0-9]{64}\z"))
        {
            _receivedPlan = line.Substring(13);
        }
        else if (Regex.IsMatch(line, @"\ASHOP_URL https://[a-z0-9.-]+\.run\.app/?\z"))
        {
            Url = line.Substring(9).TrimEnd('/');
        }
    }

    /// <summary>고정된 Windows 실행 파일로 스크립트를 호출하고 표준 출력과 오류를 동시에 읽어 창 멈춤을 방지한다.</summary>
    private static Task<int> RunPowerShellAsync(string arguments, Action<string> receive)
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string shell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        var start = new ProcessStartInfo(shell, arguments)
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        return Task.Run(() =>
        {
            using var process = new Process { StartInfo = start };
            process.Start();
            // 오류 원문에는 계정 정보가 포함될 수 있어 소비만 하고 표시하지 않는다.
            process.BeginErrorReadLine();
            string line;
            while ((line = process.StandardOutput.ReadLine()) != null)
            {
                receive(line);
            }
            process.WaitForExit();
            return process.ExitCode;
        });
    }
}
