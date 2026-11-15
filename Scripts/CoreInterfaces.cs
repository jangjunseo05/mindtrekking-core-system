using System;
using System.Collections.Generic;

// ==========================================================================
// [파일 개요] CoreInterfaces.cs
// --------------------------------------------------------------------------
// 프로젝트 전체 팀이 공유하는 "공통 약속" 파일입니다.
//
// [포함 내용]
//   1) EmotionType           - 감정 분류 열거형 (Enum)
//   2) GameFlowState         - 게임 흐름 상태 열거형
//   3) SessionDataEntry      - 단일 데이터 저장 레코드
//   4) SessionDataCollection - 전체 저장 파일 구조
//   5) ISessionDataManager   - 데이터 저장/조회 규칙 인터페이스 (팀원 구현)
//   6) IDialoguePresenter    - AI 응답 → UI 전달 규칙 인터페이스 (팀원 구현)
//
// [협업 규칙]
//   - B팀(UI), C팀(LLM/NPC), D팀(연출), E팀(씬 조립)은
//     이 파일의 타입과 인터페이스를 기준으로 협업합니다.
//   - 이 파일을 수정할 때는 반드시 팀 전체 동의 후 단톡방 공지 필수!
//     (무단 수정 시 전 팀원 코드에 에러 발생)
// ==========================================================================


// ======================================================================
// [1] EmotionType — 감정 분류 열거형
// ======================================================================

/// <summary>
/// 플레이어의 심리적 반응을 기록하기 위한 표준 감정 분류입니다.
/// <para>[사용 규칙]</para>
/// <para>- 감정을 문자열("happy", "HAPPY", "기쁨")로 직접 쓰지 않습니다.</para>
/// <para>- 반드시 이 Enum 값을 사용해 팀 간 표기 불일치를 방지합니다.</para>
/// <para>[예시]</para>
/// <para>  EmotionType emotion = EmotionType.Happy;</para>
/// <para>  LocalSessionDataManager.Instance.RecordEmotion(1, emotion);</para>
/// </summary>
public enum EmotionType
{
    Neutral,   // 중립 (기본값)
    Angry,     // 분노
    Disgust,   // 혐오
    Excited,   // 흥분/설렘
    Fear,      // 두려움
    Happy,     // 기쁨
    Sadness,   // 슬픔
    Surprise   // 놀람
}

// ======================================================================
// [2] GameFlowState — 게임 전체 흐름 상태 열거형
// ======================================================================

/// <summary>
/// 현재 게임이 어떤 단계에 있는지를 나타내는 상태값입니다.
/// <para>[사용 팀]</para>
/// <para>- B팀(자동 이동): 이동 허용/차단 조건 판별에 활용</para>
/// <para>- C팀(대화/AI):   대화 시작 조건 확인에 활용</para>
/// <para>- E팀(씬 조립):   씬 전환 타이밍 확인에 활용</para>
/// <para>[상태 흐름 예시]</para>
/// <para>  Bootstrap → EnvironmentLoading → SessionLoading</para>
/// <para>  → SessionPlaying → Dialogue → Choice</para>
/// <para>  → SessionEnding → (반복 또는) GameEnded</para>
/// </summary>
public enum GameFlowState
{
    None,               // 초기화 전 (게임 시작 전)
    Bootstrap,          // 핵심 매니저들이 초기화되는 단계
    EnvironmentLoading, // 배경 씬(Environment) 로드 중
    SessionLoading,     // 회기 씬(Session_XX) 로드 중
    SessionPlaying,     // 회기 씬이 로드 완료되어 플레이 중
    Dialogue,           // NPC 대화 중
    Choice,             // 플레이어 감정/선택지 선택 중
    SessionEnding,      // 회기 종료 처리 중 (데이터 저장 등)
    GameEnded           // 전체 게임(8회기) 종료
}

// ======================================================================
// [3] SessionDataEntry — 단일 데이터 저장 레코드
// ======================================================================

/// <summary>
/// 게임 중 발생하는 하나의 기록 단위입니다.
/// <para>[저장 예시]</para>
/// <para>  sessionId  = 1</para>
/// <para>  dataType   = "Emotion"</para>
/// <para>  key        = "Happy"</para>
/// <para>  value      = "숲길이 예뻐서 기뻤다"</para>
/// <para>  timestamp  = "2025-07-01 14:32:05"</para>
/// <para>[dataType 종류]</para>
/// <para>  "Emotion"       - 감정 기록</para>
/// <para>  "Choice"        - 선택지 기록</para>
/// <para>  "DwellTime"     - 특정 지점 체류 시간</para>
/// <para>  "GenericValue"  - float 값 기록 (범용)</para>
/// <para>  "GenericString" - string 값 기록 (범용)</para>
/// </summary>
[Serializable]
public class SessionDataEntry
{
    /// <summary>몇 회기에서 발생한 데이터인가 (1~8)</summary>
    public int sessionId;

    /// <summary>데이터 종류 (Emotion / Choice / DwellTime 등)</summary>
    public string dataType;

    /// <summary>세부 키 (예: "PrimaryEmotion", "ForestPath")</summary>
    public string key;

    /// <summary>실제 저장 값 (모든 값은 문자열로 통일해서 저장)</summary>
    public string value;

    /// <summary>기록 시각 (yyyy-MM-dd HH:mm:ss 형식)</summary>
    public string timestamp;
}

// ======================================================================
// [4] SessionDataCollection — JSON 저장 파일 전체 구조
// ======================================================================

/// <summary>
/// 게임 전체 플레이에서 쌓인 모든 SessionDataEntry를 담는 컨테이너입니다.
/// <para>[역할]</para>
/// <para>- JSON 파일로 저장하거나 불러올 때 이 객체가 루트(최상위)가 됩니다.</para>
/// <para>- LocalSessionDataManager가 내부적으로 이 객체를 보관합니다.</para>
/// <para>[JSON 저장 예시]</para>
/// <para>  {</para>
/// <para>    "items": [</para>
/// <para>      { "sessionId": 1, "dataType": "Emotion", ... },</para>
/// <para>      { "sessionId": 2, "dataType": "Choice", ... }</para>
/// <para>    ]</para>
/// <para>  }</para>
/// </summary>
[Serializable]
public class SessionDataCollection
{
    /// <summary>누적된 모든 기록의 목록</summary>
    public List<SessionDataEntry> items = new List<SessionDataEntry>();
}

// ======================================================================
// [5] ISessionDataManager — 데이터 저장/조회 인터페이스
// ======================================================================

/// <summary>
/// [A팀 팀원 담당] 세션 데이터 저장·조회·내보내기 규칙입니다.
/// <para>[협업 규칙]</para>
/// <para>- 다른 팀은 절대 직접 파일을 건드리지 않습니다.</para>
/// <para>- 데이터 기록/조회가 필요하면 반드시 이 인터페이스만 사용합니다.</para>
/// <para>  예) LocalSessionDataManager.Instance.RecordEmotion(1, EmotionType.Happy);</para>
/// <para>[구현체]</para>
/// <para>  → LocalSessionDataManager.cs (팀원 담당)</para>
/// </summary>
public interface ISessionDataManager
{
    // ------------------------------------------------------------------
    // [기록 API] — 다른 팀이 게임 중 호출하는 함수들
    // ------------------------------------------------------------------

    /// <summary>플레이어가 선택한 감정을 기록합니다.</summary>
    /// <param name="sessionId">현재 회기 번호 (1~8)</param>
    /// <param name="type">선택된 감정 (EmotionType Enum 사용)</param>
    /// <param name="detailText">추가 설명 텍스트 (선택 사항)</param>
    void RecordEmotion(int sessionId, EmotionType type, string detailText = "");

    /// <summary>특정 지점에서 플레이어가 머문 시간(초)을 기록합니다.</summary>
    /// <param name="sessionId">현재 회기 번호</param>
    /// <param name="seconds">체류 시간 (초 단위)</param>
    void RecordDwellTime(int sessionId, float seconds);

    /// <summary>플레이어의 선택지 결과를 기록합니다.</summary>
    /// <param name="sessionId">현재 회기 번호</param>
    /// <param name="choiceKey">선택지 식별 키 (예: "ForestPath")</param>
    /// <param name="choiceValue">선택된 값 (예: "Left")</param>
    void RecordChoice(int sessionId, string choiceKey, string choiceValue);

    /// <summary>float 형태의 범용 값을 기록합니다.</summary>
    /// <param name="sessionId">현재 회기 번호</param>
    /// <param name="key">저장할 키</param>
    /// <param name="value">저장할 float 값</param>
    void RecordGenericValue(int sessionId, string key, float value);

    /// <summary>string 형태의 범용 값을 기록합니다.</summary>
    /// <param name="sessionId">현재 회기 번호</param>
    /// <param name="key">저장할 키</param>
    /// <param name="value">저장할 string 값</param>
    void RecordGenericString(int sessionId, string key, string value);

    // ------------------------------------------------------------------
    // [조회 API] — 다음 회기 AI 프롬프트, 조건 분기 등에서 사용
    // ------------------------------------------------------------------

    /// <summary>특정 회기에서 특정 key가 기록된 적 있는지 확인합니다.</summary>
    /// <param name="sessionId">조회할 회기 번호</param>
    /// <param name="key">조회할 키</param>
    /// <returns>기록이 존재하면 true, 없으면 false</returns>
    bool HasRecord(int sessionId, string key);

    /// <summary>
    /// 특정 회기에서 특정 key의 가장 최근 값을 반환합니다.
    /// 기록이 없으면 defaultValue를 반환합니다.
    /// </summary>
    /// <param name="sessionId">조회할 회기 번호</param>
    /// <param name="key">조회할 키</param>
    /// <param name="defaultValue">기록이 없을 때 반환할 기본값</param>
    string GetLatestValue(int sessionId, string key, string defaultValue = "");

    /// <summary>
    /// 특정 회기의 전체 기록 목록을 반환합니다.
    /// C팀이 AI 프롬프트에 이전 회기 기록 전체를 반영할 때 활용합니다.
    /// </summary>
    /// <param name="sessionId">조회할 회기 번호</param>
    /// <returns>해당 회기의 모든 기록 목록</returns>
    List<SessionDataEntry> GetAllSessionRecords(int sessionId);

    // ------------------------------------------------------------------
    // [파일 저장 / 로드] — A팀 내부 및 게임 시작/종료 시점에 사용
    // ------------------------------------------------------------------

    /// <summary>현재까지의 모든 데이터를 JSON 파일로 저장합니다.</summary>
    void SaveToFile();

    /// <summary>저장 파일이 존재하면 데이터를 불러옵니다.</summary>
    void LoadFromFile();

    /// <summary>현재 데이터를 JSON 문자열로 반환합니다. (디버깅/로그 출력용)</summary>
    string ExportToJson();

    /// <summary>메모리에 저장된 모든 데이터를 초기화합니다. (새 게임 시작 시 사용)</summary>
    void ClearAllData();
}

// ======================================================================
// [6] IDialoguePresenter — AI 응답 → UI 전달 인터페이스
// ======================================================================

/// <summary>
/// [B팀(UI) + C팀(LLM) 협업용] AI/NPC 응답을 대화창 UI에 전달하는 규칙입니다.
/// <para>[역할 분담]</para>
/// <para>- C팀: AI 응답 텍스트를 받아 이 인터페이스의 함수를 호출합니다.</para>
/// <para>- B팀: 실제 대화창 Prefab에서 이 인터페이스를 구현합니다. (Canvas_UI 등)</para>
/// <para>[구현체]</para>
/// <para>  → B팀 담당 대화창 Prefab 스크립트 (팀원)</para>
/// <para>[사용 예시 — C팀 코드 내부]</para>
/// <para>  IDialoguePresenter presenter = FindObjectOfType&lt;DialogueUI&gt;();</para>
/// <para>  presenter.SetLoadingState(true);                       // AI 응답 대기 중 표시</para>
/// <para>  presenter.ShowDialogue("다람쥐", responseText);        // 응답 텍스트 출력</para>
/// <para>  presenter.SetLoadingState(false);</para>
/// </summary>
public interface IDialoguePresenter
{
    /// <summary>NPC 이름과 대사 내용을 대화창에 표시합니다.</summary>
    /// <param name="npcName">NPC 이름 (예: "다람쥐")</param>
    /// <param name="content">표시할 대사 내용</param>
    void ShowDialogue(string npcName, string content);

    /// <summary>AI 응답 대기 중 로딩 UI를 표시하거나 숨깁니다.</summary>
    /// <param name="isLoading">true면 로딩 표시, false면 로딩 숨김</param>
    void SetLoadingState(bool isLoading);

    /// <summary>감정 선택지 목록을 화면에 표시합니다. (확장용)</summary>
    /// <param name="choices">표시할 선택지 문자열 목록</param>
    void ShowChoices(List<string> choices);

    /// <summary>대화창 전체를 숨깁니다.</summary>
    void HideDialogue();
}