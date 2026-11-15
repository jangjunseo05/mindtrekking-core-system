using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// ==========================================================================
// [파일 개요] SceneLauncher.cs
// --------------------------------------------------------------------------
// [A팀 공통 핵심]
//
// 이 클래스는 실제 씬을 로드하고 언로드하는 역할만 담당합니다.
//
// [핵심 역할]
//   1) Environment 씬을 Additive 방식으로 항상 유지 (배경 씬)
//   2) Session_01 ~ Session_08 씬을 순서대로 교체 로드
//   3) 중복 로딩 / 동시 호출 방지
//   4) 로드 완료 후 GameManager에 결과 통보
//
// [다른 팀 사용법]
//   - 씬 전환을 직접 호출하지 마세요.
//   - GameManager.Instance.GoToNextSession() 을 사용하면
//     GameManager가 이 클래스를 통해 씬 전환을 처리합니다.
//
// [설계 원칙 — 역할 분리]
//   - GameManager : "무엇을 로드할지" 결정
//   - SceneLauncher: "어떻게 로드할지" 실행
//
// [씬 명명 규칙]
//   - 배경 씬:  "Environment"
//   - 회기 씬:  "Session_01" ~ "Session_08"  (두 자리 숫자, 예: Session_01)
//   - 이 이름들은 Unity Build Settings에 등록되어 있어야 합니다.
// ==========================================================================

public class SceneLauncher : MonoBehaviour
{
    // ======================================================================
    // [싱글톤 인스턴스]
    // ======================================================================

    /// 프로젝트 전체에서 단 하나만 존재하는 SceneLauncher 인스턴스입니다.
    /// 외부에서 직접 LoadSession을 호출하지 말고 GameManager를 통해 사용하세요.
    public static SceneLauncher Instance { get; private set; }

    // ======================================================================
    // [Inspector 노출 변수]
    // ======================================================================

    [Header("Scene Naming Rules")]
    [Tooltip("배경 씬 이름. Build Settings의 씬 이름과 정확히 일치해야 합니다.")]
    [SerializeField] private string environmentSceneName = "Environment";

    [Tooltip("회기 씬 이름 앞에 붙는 접두어. 예: 'Session_' → Session_01, Session_02 ...")]
    [SerializeField] private string sessionScenePrefix = "Session_";

    // ======================================================================
    // [내부 상태 변수]
    // ======================================================================

    /// 현재 로드되어 있는 회기 씬의 이름. 언로드할 때 사용합니다.
    private string currentSessionScene = string.Empty;

    /// 현재 씬 로딩이 진행 중인지 여부. 중복 호출을 방지합니다.
    private bool isLoading = false;

    // ======================================================================
    // [Unity 생명주기]
    // ======================================================================

    private void Awake()
    {
        // ------------------------------------------------------------------
        // 싱글톤 보장
        // 씬에 SceneLauncher가 두 개 이상 존재하면 나중 것을 제거합니다.
        // ------------------------------------------------------------------
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[SceneLauncher] 중복 SceneLauncher가 감지되어 제거합니다.");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 씬이 전환되어도 이 오브젝트는 파괴되지 않도록 설정
        DontDestroyOnLoad(gameObject);

        Debug.Log("[SceneLauncher] 초기화 완료");
    }

    // ======================================================================
    // [공개 함수]
    // ======================================================================

    /// 특정 회기 번호에 해당하는 씬을 로드합니다.
    /// GameManager.LoadCurrentSession()이 이 함수를 호출합니다.
    ///
    /// [동작 순서]
    ///   1. Environment 씬이 없으면 먼저 Additive 로드
    ///   2. 기존 회기 씬 언로드
    ///   3. 새 회기 씬 Additive 로드
    ///   4. 새 씬을 Active Scene으로 설정
    ///   5. GameManager에 로드 완료 통보
    ///
    /// [주의] 로딩 중 중복 호출은 자동으로 무시됩니다.
    /// <param name="sessionNumber">로드할 회기 번호 (1~8)</param>
    public void LoadSession(int sessionNumber)
    {
        // 이미 로딩 중이라면 중복 호출 무시
        if (isLoading)
        {
            Debug.LogWarning("[SceneLauncher] 이미 씬 로딩 중입니다. 중복 호출 무시");
            return;
        }

        StartCoroutine(LoadSessionRoutine(sessionNumber));
    }

    // ======================================================================
    // [내부 코루틴 — 실제 씬 로딩 처리]
    // ======================================================================

    /// 씬 로딩 전 과정을 순서대로 처리하는 코루틴입니다.
    /// 비동기 로딩(AsyncOperation)을 사용해 게임이 멈추지 않도록 합니다.
    private IEnumerator LoadSessionRoutine(int sessionNumber)
    {
        isLoading = true;

        // ------------------------------------------------------------------
        // [Step 1] Environment 씬 로드
        // 배경 씬은 모든 회기에서 공통으로 사용하므로 한 번만 로드합니다.
        // 이미 로드되어 있으면 이 단계를 건너뜁니다.
        // ------------------------------------------------------------------
        if (!SceneManager.GetSceneByName(environmentSceneName).isLoaded)
        {
            Debug.Log($"[SceneLauncher] Environment 씬 로드 시작: {environmentSceneName}");

            AsyncOperation envOp = SceneManager.LoadSceneAsync(environmentSceneName, LoadSceneMode.Additive);

            // 씬 이름이 Build Settings에 없으면 null 반환됨
            if (envOp == null)
            {
                Debug.LogError($"[SceneLauncher] Environment 씬 로드 실패: '{environmentSceneName}'" +
                               " — Unity Build Settings에 해당 씬이 등록되어 있는지 확인하세요.");
                isLoading = false;
                yield break; // 코루틴 중단
            }

            // 로드가 완료될 때까지 한 프레임씩 대기
            while (!envOp.isDone)
                yield return null;

            Debug.Log($"[SceneLauncher] Environment 씬 로드 완료: {environmentSceneName}");
        }
        else
        {
            Debug.Log($"[SceneLauncher] Environment 씬이 이미 로드되어 있습니다. 건너뜁니다.");
        }

        // ------------------------------------------------------------------
        // [Step 2] 기존 회기 씬 언로드
        // 이전 회기 씬이 남아있으면 메모리에서 제거합니다.
        // ------------------------------------------------------------------
        if (!string.IsNullOrEmpty(currentSessionScene) &&
            SceneManager.GetSceneByName(currentSessionScene).isLoaded)
        {
            Debug.Log($"[SceneLauncher] 기존 회기 씬 언로드 시작: {currentSessionScene}");

            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(currentSessionScene);

            if (unloadOp != null)
            {
                while (!unloadOp.isDone)
                    yield return null;

                Debug.Log($"[SceneLauncher] 기존 회기 씬 언로드 완료: {currentSessionScene}");
            }
        }

        // ------------------------------------------------------------------
        // [Step 3] 새 회기 씬 이름 생성
        // 예: sessionNumber = 1 → "Session_01"
        //     sessionNumber = 8 → "Session_08"
        // ------------------------------------------------------------------
        currentSessionScene = $"{sessionScenePrefix}{sessionNumber:D2}";

        // ------------------------------------------------------------------
        // [Step 4] 새 회기 씬 Additive 로드
        // Additive: 기존 씬(Core, Environment)을 유지하면서 새 씬을 추가로 켭니다.
        // ------------------------------------------------------------------
        Debug.Log($"[SceneLauncher] 새 회기 씬 로드 시작: {currentSessionScene}");

        AsyncOperation loadOp = SceneManager.LoadSceneAsync(currentSessionScene, LoadSceneMode.Additive);

        if (loadOp == null)
        {
            Debug.LogError($"[SceneLauncher] 회기 씬 로드 실패: '{currentSessionScene}'" +
                           " — Unity Build Settings에 해당 씬이 등록되어 있는지 확인하세요.");
            isLoading = false;
            yield break; // 코루틴 중단
        }

        while (!loadOp.isDone)
            yield return null;

        // ------------------------------------------------------------------
        // [Step 5] 로드된 회기 씬을 Active Scene으로 설정
        // Active Scene이어야 새 오브젝트가 올바른 씬에 배치됩니다.
        // ------------------------------------------------------------------
        Scene loadedScene = SceneManager.GetSceneByName(currentSessionScene);

        if (loadedScene.IsValid() && loadedScene.isLoaded)
        {
            SceneManager.SetActiveScene(loadedScene);
            Debug.Log($"[SceneLauncher] 회기 씬 활성화 완료: {currentSessionScene}");
        }
        else
        {
            Debug.LogError($"[SceneLauncher] 로드된 회기 씬이 유효하지 않습니다: {currentSessionScene}" +
                           " — 씬 이름 오타 또는 Build Settings 미등록 가능성을 확인하세요.");
        }

        // ------------------------------------------------------------------
        // [Step 6] GameManager에 세션 로드 완료 알림
        // GameManager가 FlowState를 SessionPlaying으로 변경합니다.
        // ------------------------------------------------------------------
        if (GameManager.Instance != null)
        {
            GameManager.Instance.NotifySessionLoaded(sessionNumber);
            Debug.Log($"[SceneLauncher] GameManager에 세션 {sessionNumber} 로드 완료 통보");
        }
        else
        {
            Debug.LogWarning("[SceneLauncher] GameManager.Instance가 없어 로드 완료 통보를 전달하지 못했습니다. " +
                             "Core 씬에 GameManager 오브젝트가 있는지 확인하세요.");
        }

        isLoading = false;
    }
}
