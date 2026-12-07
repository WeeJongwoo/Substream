# 에테르폴 GameManager 기반 v0.1

Unity 2022.3용 초기 구현안. 기존 ResourceManager와 DataBaseManager는 변경하지 않는다.

## 적용
1. Package Manager에서 `com.unity.nuget.newtonsoft-json` 설치 (이미 설치되어 있으면 생략).
2. 기존 동일 이름 클래스가 있는지 확인하고 4개 .cs 파일을 프로젝트에 추가/통합한다.
3. `GameManager.InitResourceManager()` 및 `InitDataBaseManager()`를 현재 Manager의 실제 생성자, Init 시그니처 및 ScriptableObject 참조에 맞게 연결한다. 제공 파일은 `new ...(); Init();`을 가정한다. 최신 두 클래스 소스가 제공되지 않아 이 연결부는 미검증이다. 기존 Manager가 MonoBehaviour라면 new 대신 Inspector 컴포넌트 참조를 사용해야 한다.
4. TitleScene 루트에 GameManager를 붙이고 Platform Mode를 LocalDevelopment로 설정한다. 독립 실행 테스트는 Development Build로 한다.
5. AudioMixer에 노출한 BGMVolume, SFXVolume, VoiceVolume 파라미터를 연결한다. 언어는 저장/로드만 하고 실제 로컬라이제이션은 후속 개발한다. 해상도 0은 현재 화면 설정 유지라는 초안이다.
6. 로딩 UI는 Progress/Stage/State를 읽고 OnInitializationProgress, OnInitialized, OnInitializationFailed를 구독한다. 이미 Ready 상태라면 바로 버튼을 활성화한다. UI는 IsReady가 true일 때만 게임 진입을 허용한다. 진행률은 작업 단계 기준이며 실제 시간의 비율이 아니다.

## Steam 연결
Steamworks.NET 설치 후 Scripting Define Symbols에 AETHERFALL_STEAM 추가, Platform Mode = Steam. 정식 AppID 및 Steamworks 설정은 별도로 필요하다. 기존 SteamManager가 있다면 Init, RunCallbacks, Shutdown 소유권을 한곳으로 통합한다. 초기화 실패 시 LocalDevelopment로 자동 전환하지 않는다. Offline은 Steam API가 초기화되어 계정이 식별되는 경우 동일 저장 경로로 진행한다. API 초기화 자체가 불가능한 상태는 오류로 처리한다. DLC는 콘텐츠 접근 직전 GetDlcAvailability로 조회한다. Offline의 부정 응답은 Unknown으로 분류하는 보수적 정책이다. Steam Cloud 활성화 여부는 동기화 성공 여부가 아니다.

## 저장 계약
- `Application.persistentDataPath/Saves/Steam/{SteamID64}/*.json` 을 Auto-Cloud 대상으로 설정. Windows Root는 WinAppDataLocalLow, 하위 경로는 실제 CompanyName/ProductName/Saves/Steam/{64BitSteamID}. Recursive=false. Local/TestUser 및 *.tmp/*.bak 제외.
- PlayData, StoryProgressData, RogueLikeRunData, StoryRoguelikeRunData 파일별 SaveVersion. EncyclopediaData는 추후 추가.
- 신규 Run 시작 / 노드의 모든 콘텐츠 및 보상 완료 시 CommitNormalRun 또는 CommitStoryRun. 중도 이탈 후 같은 실행 중 이어하기 시 ReloadNormalCheckpoint / ReloadStoryCheckpoint 호출. 저장 파일이 없으면 Run은 null. 노드 진입 및 중간 저장, 종료 시 일괄 저장 없음.
- StoryProgressData.MarkCleared 후 SaveStoryProgress. Run 완료 또는 명시적 포기 시 EndNormalRun / EndStoryRun. 스토리 완료의 다중 파일 원자성은 미구현. 후속 설계 필요.
- 파일 없을 때만 신규 생성. 손상/상위 버전/누락 Migration/IO 오류는 초기화 실패. 원본 보존 및 백업을 통한 복구 UI는 추후 구현. 마이그레이션은 JObject를 순차 변환하고 최종 검증 후 저장. SaveManager의 Register<T> 버전을 올리고 GameManager.RegisterMigrations에 각 변환을 추가한다. 기존 .bak은 직전 파일, .vN.GUID.bak은 마이그레이션 전 원본. 자동 복구하지 않는다.
- File.Replace와 Flush(true)는 대상 Windows Unity 런타임에서 검증할 것. 실패 시 삭제 후 이동하는 위험한 우회 없음. 다중 실행 동시 저장 및 외부 Cloud 변경 중 저장은 별도 정책 필요. Dynamic Cloud Sync는 아직 사용하지 않는 전제.

## 미확정 / 검증 필요
- 저장 DTO(노드 enum, 카드 강화/개별 인스턴스, 유닛 지속 스탯, 오파츠 누적값 등)는 가칭 초안. 정적 ID 참조 검증은 아직 구현하지 않았다.
- GameManager와 Manager 연결부, Newtonsoft 패키지, Steamworks.NET, AudioMixer 및 빌드 실행을 실제 Unity에서 컴파일/테스트하지 않았다.
- 사용자 확정 정책: 영구 통계/리플레이/도감 현재 제외, 두 Run 각각 1개, 스토리 Run 레벨/경험치 없음, 재접속 재시도 허용, PlayData 전체 Cloud 대상, DLC 권한 저장하지 않음.
