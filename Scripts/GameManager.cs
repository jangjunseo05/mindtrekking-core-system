using UnityEngine;

// ==========================================================================
// [파일 개요] GameManager.cs
// --------------------------------------------------------------------------
// [A팀 — 장준서 담당]
//
// 이 클래스는 게임 전체 상태와 회기 진행 흐름을 관리하는 최상위 관리자입니다.
//
// [핵심 역할]
//   1) 게임 시작 / 다음 회기 이동 / 전체 종료
//   2) 현재 회기 번호(currentSession) 관리
//   3) 현재 게임 흐름 상태(GameFlowState) 관리
//   4) 다른 팀이 참조할 수 있는 중앙 기준점 제공
//
// [다른 팀 사용법]
//   - 현재 회기 번호 읽기: GameManager.Instance.CurrentSession
//   - 현재 흐름 상태 읽기: GameManager.Instance.CurrentFlowState
//   - 게임 시작 버튼에 연결: GameManager.Instance.StartGame()
//   - 회기 종료 후 다음으로: GameManager.Instance.GoToNextSession()
//
// [설계 원칙]
//   - "무엇을 로드할지 결정"만 여기서 담당
//   - "실제 씬 로딩 실행"은 SceneLauncher가 담당
//   - 싱글톤 패턴으로 씬이 전환되어도 파괴되지 않음 (DontDestroyOnLoad)
// ==========================================================================

public class GameManager : MonoBehaviour
{
    // ======================================================================
    // [싱글톤 인스턴스]
    // ======================================================================

    /// 프로젝트 전체에서 단 하나만 존재하는 GameManager 인스턴스입니다.
    /// 다른 스크립트에서 GameManager.Instance.함수명() 형태로 접근하세요.
    public static GameManager Instance { get; private set; }

    // ======================================================================
    // [Inspector 노출 변수]
    // 유니티 에디터에서 직접 값을 확인하고 수정할 수 있습니다.
    // ======================================================================

    [Header("Game Progress")]
    [Tooltip("현재 진행 중인 회기 번호 (1~8)")]
    [SerializeField] private int currentSession = 1;

    [Tooltip("총 회기 수 (기본값 8, 변경 시 팀 전체 합의 필요)")]
    [SerializeField] private int maxSession = 8;

    [Header("Game State")]
    [Tooltip("현재 게임이 활성 상태인지 여부 (시작 후 종료 전까지 true)")]
    [SerializeField] private bool isGameActive = false;

    [Tooltip("현재 게임 흐름 단계 — GameFlowState Enum 참고")]
    [SerializeField] private GameFlowState currentFlowState = GameFlowState.None;

    // ======================================================================
    // [읽기 전용 프로퍼티]
    // 외부 팀이 상태를 읽을 수 있도록 제공합니다. (직접 변경은 불가)
    // ======================================================================

    /// 현재 진행 중인 회기 번호 (1~8)
    public int CurrentSession => currentSession;

    /// 총 회기 수
    public int MaxSession => maxSession;

    /// 게임이 현재 활성 상태인지 여부
    public bool IsGameActive => isGameActive;

    /// 현재 게임 흐름 단계
    public GameFlowState CurrentFlowState => currentFlowState;

    // ======================================================================
    // [Unity 생명주기]
    // ======================================================================

    private void Awake()
    {
        // ------------------------------------------------------------------
        // 싱글톤 보장
        // 씬에 GameManager가 두 개 이상 존재하면 나중에 생성된 것을 제거합니다.
        // ------------------------------------------------------------------
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[GameManager] 중복 GameManager가 감지되어 제거합니다.");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 씬이 전환되어도 이 오브젝트는 파괴되지 않도록 설정
        DontDestroyOnLoad(gameObject);

        // 게임 최초 실행 단계로 상태 설정
        SetFlowState(GameFlowState.Bootstrap);

        Debug.Log("[GameManager] 초기화 완료");
    }

    // ======================================================================
    // [공개 함수 — 다른 팀이 호출하는 핵심 API]
    // ======================================================================

    /// 게임을 시작합니다.
    /// 타이틀 화면의 "시작하기" 버튼이 이 함수를 호출하면 됩니다.
    ///
    /// [동작 순서]
    ///   1. 게임 상태를 활성화 (isGameActive = true)
    ///   2. 회기를 1로 초기화
    ///   3. 1회기 씬 로드 요청
    public void StartGame()
    {
        // 이미 게임이 진행 중이라면 중복 실행 방지
        if (isGameActive)
        {
            Debug.LogWarning("[GameManager] 이미 게임이 진행 중입니다. StartGame() 중복 호출 무시");
            return;
        }

        isGameActive = true;
        currentSession = 1;

        // 필요한 경우 이전 플레이 데이터를 초기화하려면 아래 주석을 해제하세요.
        // LocalSessionDataManager.Instance?.ClearAllData();

        Debug.Log("[GameManager] 게임 시작 — 1회기로 이동합니다.");
        LoadCurrentSession();
    }

    /// 현재 회기 번호에 해당하는 씬을 SceneLauncher에 로드 요청합니다.
    /// 외부에서 직접 호출할 수도 있지만, 보통은 StartGame / GoToNextSession을 통해 자동 호출됩니다.
    public void LoadCurrentSession()
    {
        // SceneLauncher가 씬에 존재하는지 먼저 확인
        if (!ValidateSceneLauncher()) return;

        SetFlowState(GameFlowState.SessionLoading);
        SceneLauncher.Instance.LoadSession(currentSession);

        Debug.Log($"[GameManager] Session_{currentSession:D2} 로드 요청");
    }

    /// SceneLauncher가 씬 로드를 완료하면 이 함수를 호출해 GameManager에게 알립니다.
    /// [호출 주체] SceneLauncher — 직접 호출하지 마세요.
    /// <param name="loadedSession">실제로 로드된 회기 번호</param>
    public void NotifySessionLoaded(int loadedSession)
    {
        currentSession = loadedSession;
        SetFlowState(GameFlowState.SessionPlaying);

        Debug.Log($"[GameManager] Session_{currentSession:D2} 플레이 시작");
    }

    /// 현재 회기를 종료하고 다음 회기로 넘어갑니다.
    /// 회기 종료 트리거 또는 마지막 선택지 완료 시점에 호출합니다.
    ///
    /// [동작 순서]
    ///   - 마지막 회기(8회기) 미만이라면 → 다음 회기 씬 로드
    ///   - 마지막 회기라면 → EndGame() 호출하여 전체 종료
    public void GoToNextSession()
    {
        // 게임이 시작되지 않은 상태라면 경고
        if (!isGameActive)
        {
            Debug.LogWarning("[GameManager] 게임이 시작되지 않은 상태에서 GoToNextSession() 호출됨. 무시합니다.");
            return;
        }

        SetFlowState(GameFlowState.SessionEnding);

        if (currentSession < maxSession)
        {
            currentSession++;
            Debug.Log($"[GameManager] 다음 회기로 이동 → Session_{currentSession:D2}");
            LoadCurrentSession();
        }
        else
        {
            // 8회기까지 모두 완료 → 게임 종료
            Debug.Log("[GameManager] 마지막 회기 완료. 게임을 종료합니다.");
            EndGame();
        }
    }

    /// 전체 게임을 종료하고 데이터를 저장합니다.
    /// 8회기 종료 후 GoToNextSession()에서 자동 호출됩니다.
    /// 필요 시 외부에서 수동 호출도 가능합니다.
    public void EndGame()
    {
        isGameActive = false;
        SetFlowState(GameFlowState.GameEnded);

        Debug.Log("[GameManager] 전체 세션 종료. 데이터를 저장합니다.");

        // 데이터 매니저가 존재하면 파일 저장
        if (LocalSessionDataManager.Instance != null)
        {
            LocalSessionDataManager.Instance.SaveToFile();
        }
        else
        {
            Debug.LogError("[GameManager] LocalSessionDataManager를 찾지 못해 데이터 저장에 실패했습니다. " +
                           "Core 씬에 LocalSessionDataManager 오브젝트가 있는지 확인하세요.");
        }
    }

    // ======================================================================
    // [내부 유틸리티 함수]
    // ======================================================================

    /// 현재 게임 흐름 상태를 변경하고 로그를 남깁니다.
    /// 상태 변화를 추적해 디버깅을 쉽게 합니다.
    /// <param name="newState">변경할 새 상태</param>
    public void SetFlowState(GameFlowState newState)
    {
        GameFlowState prevState = currentFlowState;
        currentFlowState = newState;

        Debug.Log($"[GameManager] FlowState 변경: {prevState} → {newState}");
    }

    /// SceneLauncher 싱글톤 인스턴스가 존재하는지 확인합니다.
    /// 없으면 에러 로그를 출력하고 false를 반환합니다.
    private bool ValidateSceneLauncher()
    {
        if (SceneLauncher.Instance == null)
        {
            Debug.LogError("[GameManager] SceneLauncher.Instance가 없습니다. " +
                           "Core 씬의 Hierarchy에 SceneLauncher 오브젝트가 있는지 확인하세요.");
            return false;
        }
        return true;
    }
}
