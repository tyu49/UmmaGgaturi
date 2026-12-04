# UI Stretch 앵커 인계

KKaturiTalk, MailUI, Popup UI 및 RetroDesktopKit UI 프리팹을 모든 자식까지 `anchorMin=(0,0)`, `anchorMax=(1,1)`로 변환했습니다. 원래 피벗, 회전, 스케일, 위치와 실제 Rect 크기를 보존하도록 오프셋을 보정했습니다. 기준은 프로젝트에서 사용 중인 1920×1080 Canvas입니다. 부모 크기가 달라지면 Stretch 특성에 따라 자식 크기도 변합니다.

## 결과와 검증

- 29개 UI 프리팹, 중첩 인스턴스를 포함한 RectTransform 2,404개.
- LHS_Test, UI_Test, RetroMail_Demo, Scene_DesktopUI_Preview, Scene_Effects_Preview의 기존 인스턴스 배치도 보존.
- 저장 후 재로드하여 위치, 실제 Rect 크기, 피벗, 회전, 스케일, 앵커를 비교.
- 대표 화면 9종을 변경 전후 렌더링하여 비교. 최대 위치/크기 오차 0.000087 Unity UI 단위 미만. NobloxDownload는 614,400픽셀 중 6픽셀에서만 경미한 색 차이가 있었고 나머지 8종은 동일.
- Slider 0%, 37%, 100% 및 Scrollbar 값 변경 검증.
- 상세 결과와 변경 전 파일: `C:/Users/USER/Desktop/Frontier_New/Exports/UIStretchMigration/Validation.txt`, `SavedAudit.txt`, `BeforeStretch_20261204_150443`.

## 함께 유지해야 하는 컴포넌트

Unity 기본 LayoutGroup, Slider, Scrollbar, ScrollRect는 자식 앵커를 계산 중에 덮어씁니다. 해당 컴포넌트만 상속형 Stretch 버전으로 교체했습니다. 같은 컴포넌트 파일 ID와 기존 참조를 유지하므로 `GetComponent<Slider>()`, `GetComponent<ScrollRect>()`, 기존 Button 이벤트 등으로 계속 접근할 수 있습니다. 새 앱 기능은 추가하지 않았습니다.

`Runtime` 폴더를 프리팹과 함께 유지하세요. Slider/Scrollbar의 숨겨진 원래 오프셋 필드도 유지해야 합니다. 이 값으로 진행률과 핸들 위치를 계산한 뒤 Stretch 오프셋으로 환산합니다. ScrollRect의 자동 숨김/뷰포트 확장과 LayoutGroup의 정렬 설정도 유지합니다.

## 프로그래머 확인 사항

Stretch에서 `sizeDelta`는 실제 크기가 아니라 부모 크기에 대한 차이입니다. 실제 창 크기와 메시지 높이를 읽을 때는 `rect.width`, `rect.height`, `rect.size`를 사용해야 합니다.

- `Assets/SUNFISHH/Scripts/Window/AbstractWindow.cs`: Awake의 시작 크기 저장, 창 열기/닫기 및 최대화 코드가 `sizeDelta`를 실제 크기로 사용합니다. 특히 OpenWindow의 318~319행은 앵커를 `(0.5,0.5)`로 강제 변경합니다. 실행 중에도 전체 Stretch를 유지하려면 담당 프로그래머가 이 부분을 조정해야 합니다.
- `Assets/TYU/Script/Virtual OS/GgaturiTok/Message/TokMessage.cs`: `GetHeight()`의 `myTrm.sizeDelta.y`는 `myTrm.rect.height`로 전환할 대상입니다.

앱 기능 코드는 기존 담당 영역이므로 이번 아트 앵커 작업에서는 수정하지 않았습니다. 위 사항은 실행 시 창 애니메이션/메시지 높이 계산을 연결할 때 참고하세요.

## 재생성 시 주의

기존 UI 생성기에서 프리팹을 다시 생성하면 이전 앵커로 돌아갈 수 있습니다. 현재 프리팹을 편집 기준으로 사용하세요. 다시 변환할 필요가 있으면 `Tools > Latte Lover > UI Anchors > Stretch all target UI and preserve geometry`를 사용할 수 있습니다. 변경 전 백업을 자동으로 생성하고 배치 차이가 발견되면 대상 파일을 복구합니다. 이미 변환된 상태에서 무조건 반복 실행하기보다는 새로 생성된 UI의 범위와 기존 실행 코드부터 확인하세요.
