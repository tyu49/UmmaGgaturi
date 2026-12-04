# Retro Mail UI — 프로그래머 인계

사진 1~6의 메일 → 파일 다운로드 → 설치 UI입니다. 사진 7~8과 현재 LHS_Test 씬의 고전 Windows UI를 스타일 기준으로 사용했습니다.

## 위치와 시작 방법

`Assets/Latte_Lover/LHS_PackageImport/01. Prefabs/RetroMailUI/`

- `Prefabs/01_Mail_Inbox.prefab` — 받은편지함 목록
- `Prefabs/02_Mail_Read.prefab` — 메일 본문 및 첨부파일
- `Prefabs/03_Download_Confirm.prefab` — 다운로드 확인
- `Prefabs/04_Download_Progress.prefab` — 다운로드 중 / 73% 초기 상태
- `Prefabs/05_Download_Complete.prefab` — 다운로드 완료 및 실행 선택
- `Prefabs/06_Viewer_Installer.prefab` — 설치 구성 요소 선택
- `Prefabs/00_RetroMail_DemoCanvas.prefab` — 6개 화면을 묶은 확인용 Canvas
- `RetroMail_Demo.unity` — EventSystem을 포함한 독립 확인용 씬
- `Preview/` — Unity가 실제 프리팹을 렌더링한 화면
- `Validation.txt` — 생성 및 참조/이벤트 검사 결과

개별 창은 기존 Canvas 아래에 배치합니다. Canvas는 Screen Space Overlay 또는 Screen Space Camera를 사용할 수 있습니다. 권장 설정은 Scale With Screen Size / 1920×1080 / Match 0.5입니다. 개별 창에는 중복 Canvas나 EventSystem이 없습니다. 기존 Canvas의 GraphicRaycaster와 씬의 EventSystem이 필요합니다.

`00_RetroMail_DemoCanvas`는 자체 Canvas를 포함하므로 씬 최상위에 넣습니다. 이미 EventSystem이 있으면 그대로 사용하고, 없으면 UI Input Module이 있는 EventSystem을 추가합니다. `RetroMail_Demo.unity`에는 프로젝트의 Input System에 맞는 EventSystem이 준비되어 있습니다. 데모 씬을 열기 전 현재 작업 씬의 변경 사항을 먼저 저장하세요.

## 글꼴 / 아트

현재 메모장과 Noblox 설치창에서 사용하는 **MaruMinyaHangul 1 SDF**를 그대로 참조합니다.

- Font GUID: `982ad9a99f0acfe428c4e6d37b229d08`
- Font: `Assets/TextMesh Pro/08.fonts/MaruMinyaHangul 1 SDF.asset`
- 기존 배경: `Assets/Latte_Lover/LHS_PackageImport/04. Textures/UI Resource/illastration/UI1.png`
- 기존 체크: 같은 경로의 `CheckMarkTintable.png`
- 새 테두리와 버튼: Point 필터 / 압축 없음 / 9-slice

텍스트를 스크린샷으로 구워 넣지 않았습니다. 모든 문구는 TMP 텍스트로 수정할 수 있고, 버튼/체크박스/진행률은 UGUI 컴포넌트입니다. 메일 본문은 마스킹된 ScrollRect이므로 내용이 길어져도 첨부파일 영역을 침범하지 않습니다. 제목 표시줄을 드래그하면 창을 이동할 수 있습니다.

## 게임 로직 연결

각 개별 프리팹 루트의 `RetroMailWindowView`에 버튼, 텍스트, Slider, Toggle 참조가 직렬화되어 있습니다. 버튼은 이미 해당 View의 UnityEvent로 연결되어 있습니다.

| 이벤트 | 연결할 게임 동작 |
| --- | --- |
| `onOpenMail` | 선택 메일 열기 |
| `onPrimary` | 해당 화면의 다운로드 / 실행 / 설치 |
| `onCancel` | 취소 또는 이전 화면 |
| `onClose`, `onMinimize` | 게임 창 관리 시스템 |
| `onInbox`, `onSent`, `onFavorites` | 메일함 필터 / 목록 교체 |
| `onToggleFavorite` | 메일 즐겨찾기 상태 변경 |

```csharp
using LatteLover.RetroMailUI;

// Inspector에 할당한 View를 사용합니다.
progressView.SetProgress(0.73f, "남은 시간 : 1분 12초 (1.42 GB / 1.94 GB)");
progressView.onCancel.AddListener(CancelGameDownload);
readView.onPrimary.AddListener(OpenDownloadConfirmation);
inboxView.SetUnreadCount(1);
// 표시 상태 제어
progressView.Show();
progressView.Hide();
// 설치 옵션
bool installPlugins = installerView.pluginsOption.isOn;
```

필수 설치 Toggle은 켜진 상태로 잠겨 있고, 나머지 3개는 켜짐/꺼짐을 변경할 수 있습니다. 진행률은 0~1로 전달하며 범위를 벗어나면 보정합니다.

닫기/취소/최소화 이벤트의 실제 화면 전환은 호스트 게임이 결정합니다. 독립 프리팹은 임의로 게임 화면이나 씬을 변경하지 않습니다.

## 데모와 실제 기능의 구분

`RetroMailDemo`는 확인용 Canvas에만 붙어 있습니다. 메일 열기 → 다운로드 확인 → 7초 모의 진행 → 완료 → 설치 화면을 확인할 수 있습니다. 설치 버튼은 완료 화면으로 돌아오며, 전원 버튼은 원본 문구를 유지한 이전 화면 동작입니다. 실제 게임에서는 View의 이벤트를 게임 로직에 연결하세요. 다운로드나 설치, 외부 파일 실행 기능은 아트 패키지에 포함되지 않습니다.

보낸편지함/즐겨찾기 버튼은 호스트 게임에 연결할 이벤트를 제공합니다. 현재 데모에는 원본 사진에 있는 받은 메일 1개만 들어 있습니다.

## 수정 및 전달

아티스트가 손으로 프리팹을 수정해도 됩니다. `Tools > Latte Lover > Retro Mail UI > Rebuild prefabs and previews`는 생성본을 다시 쓰므로 수동 편집 뒤에는 실행하지 마세요.

프로젝트 내부 인계는 이 폴더 경로와 각 View 참조를 전달하면 됩니다. 별도 프로젝트로 옮길 때는 Unity의 Export Package에서 **Include Dependencies**를 켜 기존 폰트, TMP 머티리얼, 아틀라스, 재사용 스프라이트를 함께 전달하세요. 기존 공유 폰트와 스프라이트는 이 폴더 밖에 있습니다.

준비된 전달 파일은 `Exports/RetroMail_UI/RetroMail_UnityPrefabs.unitypackage`입니다. 기존 폰트와 스프라이트 의존성을 포함하며 UGUI/TMP와 Input System 자체는 Unity Package Manager로 설치된 것을 사용합니다. 제작·검증 환경은 Unity 6000.6.8f1, UGUI 2.6.0, Input System 1.20.1입니다. `Tools > Latte Lover > Retro Mail UI > Export handoff package`로 프리팹을 다시 만들지 않고 현재 편집 상태를 패키지로 내보낼 수 있습니다.
