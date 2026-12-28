# WiiDesk 2.0.7 beta

**[Windows x64 실행 파일 다운로드 · v2.0.7 beta](https://github.com/honatine/WiiDesk/raw/refs/heads/downloads/WiiDesk-2.0.7-Windows.zip)**  |  [English](#english)  |  [MIT](LICENSE)

압축을 풀고 **WiiDesk.exe**를 실행하세요. 별도 빌드는 필요 없습니다. 기존 버전이 실행 중이면 작업표시줄에서 완전 종료한 뒤 실행하세요. 이 빌드에는 디지털 서명이 없습니다.

**AI 사용 안내**  WiiDesk의 설계, 코드 작성, 테스트 및 문서화에 OpenAI Codex를 사용했습니다.

Windows 11 x64에서 Wii 리모컨으로 마우스를 움직이는 비공식 유틸리티입니다. 현재 실기 확인 모델은 Nintendo RVL-CNT-01-TR입니다. 구형 01, 호환 리모컨, 전용 수신기가 있는 바는 확인하지 않았습니다. Nintendo와 관련 없는 독립 프로젝트입니다.

**직접 빌드하기**  GitHub에서 Code → Download ZIP을 누르고 압축을 푼 뒤 build.cmd를 실행하세요. 생성된 WiiDesk.exe를 실행하고 [시작하기](#시작하기)를 따라 하세요.

## 화면 편집과 회전

포인터 → 범위 보기에서 왼쪽 파란 영역 안쪽을 마우스로 끌면 이동합니다. 모서리나 테두리를 끌면 크기가 바뀝니다. 노란 강조 표시를 확인하세요. 편집 중에는 리모컨 마우스가 멈춥니다. 적용을 누르면 해당 모니터의 보정값이 바뀝니다. 취소 또는 Esc로 변경을 버릴 수 있습니다. 끝나면 시작 버튼으로 재개하세요.

포인터 왼쪽 아래 목록에서 Windows, Wii 전용 커서, 내 커서를 선택할 수 있습니다. Windows 모드는 화살표와 링크, 텍스트 커서를 회전합니다. 내 커서는 화살표와 링크에 선택한 그림을 씁니다. 앱이 직접 그리는 커서와 크기 조절 핸들은 제외됩니다. 센서바의 두 점과 가속도계로 회전을 계산합니다.

작동 중 Windows 표준 커서가 시스템 전체에서 변경됩니다. 1번으로 멈추거나 종료하면 저장된 커서 테마를 다시 불러옵니다. 저장하지 않은 커서 변경은 초기화될 수 있습니다. 복구용 프로세스는 비정상 종료 시 복원을 시도합니다. Wii 전용 커서는 별도 표시로 동작합니다.

### 원하는 커서 사용하기

1. **포인터 → 왼쪽 아래 목록 → 파일 선택…** 에서 PNG(최대 2048×2048) 또는 정적 CUR 파일을 여세요. 파일 크기 제한은 16 MiB입니다.
2. 그림에서 클릭 기준점(손가락 끝 등)을 찍고 **적용**을 누르세요. CUR은 저장된 기준점으로 시작합니다. 원래 모양으로 돌아가려면 Windows를 고르세요.
3. 그림과 기준점은 `%LOCALAPPDATA%\WiiDesk\custom-cursor.dat`에만 저장되며 설정 내보내기에는 포함되지 않습니다.

손 모양 커서의 출처는 [PrimmR의 Wii Pointer Cursors](https://primmr.dev/projects/wii-pointer-cursors/)입니다. 원작자 페이지의 **HD Pointer Images**를 직접 받아 압축을 풀고 **Pointer/512px/PointerP1-512.png**를 선택하세요. **Windows Cursors**의 **Pointer.cur**도 사용할 수 있습니다. 그림은 배포본에 포함되지 않습니다. 사용 전에 출처 페이지의 이용 조건을 확인하세요.

## 휘두르기

기본 상태는 미할당입니다. 키 할당에서 원하는 버튼의 기능을 액션 버튼으로 지정하고 위쪽 휘두르기 버튼으로 방향별 동작을 선택하세요. 1개 버튼만 지정할 수 있고 다른 버튼으로 옮기면 이전 액션 버튼은 사용 안 함으로 바뀝니다. 액션 버튼을 다른 기능으로 바꾸면 꺼집니다. 설정 창에서 직접 테스트할 수 있습니다. 설정 창에서는 단축키가 실행되지 않습니다.

키 할당 → 휘두르기에서 새 조합을 누르세요. 화살표로 순서를 만들고 목록의 기능이나 키 지정을 선택한 후 저장하세요. 채워진 칸을 누르면 해당 동작만 빠집니다. 기존 조합은 왼쪽에서 선택해 수정하거나 삭제할 수 있습니다. 연습한 순서를 편집기로 옮기려면 연습 불러오기를 누르세요.

마우스를 시작한 뒤 액션 버튼을 누른 채 6초 안에 최대 6동작을 하고 버튼을 놓으세요. 화면 아래에 인식된 순서가 표시됩니다. 버튼을 놓을 때 완전히 일치하는 조합 한 개만 실행됩니다. 같은 방향을 두 번 입력하려면 사이에 약 0.2초 멈추세요. 좌·우는 뒤로·앞으로, 상·하는 볼륨, ↑↓는 바탕 화면 전환(Win+D), ←→←→와 →←→←는 음소거입니다. 두 적외선 점을 계속 비추면 방향 전환을 잡기 쉽습니다. 처음부터 센서바가 보이지 않으면 가속도계를 사용하므로 동작 사이에 잠깐 쉬세요.

## 포인터 → 범위 보기

왼쪽의 파란 상자는 화면에 대응하는 조준 영역입니다. 회색 외곽선은 기울기를 반영한 센서 경계이며 노란 점선은 마지막 유효한 두 점의 간격과 각도로 계산한 추정 한계입니다. 원본 IR 좌표는 X 0~1023, Y 0~767이고 회전 보정 후 좌표는 이 범위를 벗어날 수 있습니다. 화면 크기 비율은 보정된 화면의 각 축 길이를 원본 센서 축 길이로 나눈 값입니다.

측정 초기화 후 네 모서리를 겨누세요. 오른쪽은 선택한 화면의 비율을 반영한 조준 위치이며 손떨림 보정 전 값입니다. 민트 점선은 축별 최솟값과 최댓값입니다. 점선 내부 전체에 도달했다는 뜻은 아닙니다. 모서리에 양 축 모두 3% 이내로 닿으면 해당 점이 초록색으로 변합니다. 최근 600개 표본을 그리며 최대 범위는 재설정 전까지 유지됩니다. 마우스를 멈춘 상태에서도 측정할 수 있습니다.

손떨림 보정은 0~200입니다. 96 이상에서는 작은 움직임을 더 강하게 걸러냅니다. 155부터 사용해 보고 느리면 낮추세요. 센서바 조작 중 십자는 보정 전 조준점이고 분홍 점은 보정 후 앱이 내보낸 위치입니다. 눈차크 스틱에는 적용되지 않습니다.

스틱 데드존은 눈차크의 중앙에서 작은 움직임을 무시할 반경입니다. 커서가 흐르면 올리고 반응이 늦으면 내리세요.

## 시작하기

1. 압축을 풀고 WiiDesk.exe를 실행하세요. 다른 버전이 실행 중이면 먼저 작업표시줄 메뉴에서 완전 종료하세요. 오른쪽 위에서 언어를 바꿀 수 있습니다.
2. 이미 연결했다면 연결 → 현재 입력 확인을 누르세요. 새 리모컨은 Windows PIN 창을 닫고, 어댑터를 선택한 뒤 배터리 덮개 안쪽의 빨간 SYNC를 한 번 누르세요. 불빛이 깜빡일 때 검색하고 해당 기기를 선택해 연결하세요. 앱은 기존 등록을 자동으로 삭제하지 않습니다. 취소해도 Windows에서 이미 시작한 인증이 끝날 수 있습니다.
3. 1번 LED를 직접 확인하고 A를 한 번 누르세요. 신호가 없으면 다른 리모컨 앱을 종료하고 다시 열기를 누르세요. 대기 중인 기기는 A로 깨우세요.
4. 조작할 화면을 선택하세요. 센서바를 위나 아래 중앙에 놓고 두 점이 잡히면 5개 표적에 차례대로 A를 누르세요. B 또는 Esc로 취소할 수 있습니다. 눈차크는 스틱을 놓고 가운데에서 기다리세요. 십자키는 추가 장치가 필요 없습니다.
5. 파란 점을 움직이며 A로 클릭과 드래그, 위아래로 스크롤을 연습하세요. 연습은 기본 동작을 보여 주며 Windows에 입력을 보내지 않습니다. 마우스 시작을 누르면 실제 Windows 포인터가 움직입니다. 포인터에서 전용 커서를 켜면 별도 표시가 움직이고 클릭 등에 Windows 커서를 사용합니다.

| 기본 버튼 | 동작 |
|---|---|
| A / Z | 왼쪽 클릭, 길게 눌러 드래그 |
| B / C | 우클릭 / 누르는 동안 정밀 이동 |
| 1 / 2 | 시작·일시 정지 / 눈차크·센서바 전환 |
| HOME | Windows 시작 메뉴 |
| ↑ ↓ / ← → | 스크롤 / 뒤로·앞으로 |
| + / − | 볼륨 증가·감소 |

- 십자키 모드에서는 방향키로 움직이고 2를 누른 채 방향키로 스크롤하거나 탐색합니다. 자동 모드에서는 스틱을 움직이면 눈차크로 전환됩니다.
- 키 할당에서 조합키, 모드 전환이나 창 맨 앞 고정을 지정할 수 있습니다. 변경은 자동 저장됩니다. HOME은 고정입니다.
- 설정과 등록 화면은 입력을 멈춥니다. 홈으로 돌아가 시작하세요. 연결이 끊기면 버튼을 놓고 재연결 후 다시 시작하세요.
- **긴급 정지 Ctrl + Alt + F8**. ×는 최소화합니다. 작업표시줄이나 알림 영역 아이콘을 오른쪽 클릭하면 완전 종료할 수 있습니다.
- 기존 settings.xml을 유지하고 %LOCALAPPDATA%\WiiDesk\settings-v2.xml에 별도 저장합니다. 이전 버전 사용자는 실행 시 자동 시작이 기본이며 설정에서 끌 수 있습니다. 신규 사용자는 처음에 꺼져 있습니다.
- 기기를 선택하면 로컬 설정에 블루투스 주소가 저장됩니다. 앱의 설정 내보내기와 진단 복사에는 전체 주소가 포함되지 않습니다. 신뢰하는 설정 파일만 가져오세요.
- 별도 하드웨어 드라이버 설치 과정은 없습니다. 일반 권한으로 실행하세요. 관리자 권한 창은 입력이 제한될 수 있습니다.

## English

**[Download WiiDesk 2.0.7 beta for Windows x64](https://github.com/honatine/WiiDesk/raw/refs/heads/downloads/WiiDesk-2.0.7-Windows.zip)**  |  [MIT](LICENSE)

Extract the ZIP and run **WiiDesk.exe**. No build is required. This build is unsigned.

**AI disclosure**  OpenAI Codex assisted with design, implementation, testing and documentation.

WiiDesk is an independent Windows 11 x64 mouse utility tested with a Nintendo RVL-CNT-01-TR. It is not affiliated with Nintendo. Older models, clones and bars with integrated receivers remain unverified.

1. Download the Windows build above and extract it. To build from source instead, choose Code → Download ZIP, extract it and run build.cmd. Quit any older instance from the taskbar menu, then run WiiDesk.exe. Switch language at the top right.
2. In Connection, use **Test current input** for an active remote. To pair, close the Windows PIN prompt, choose your adapter, press the red SYNC under the battery cover, scan while the LEDs flash and connect the selected remote. Existing pairings are preserved. Cancelling cannot undo a Windows authentication already underway.
3. Check LED 1 and press A. If there are no reports, wake the remote with A, close competing apps and retry input.
4. Choose the display. Center the bar above or below it, point at both lights and press A on five targets. B or Esc cancels. For Nunchuk control, let the stick rest at center. D-pad mode needs no accessory.
5. Practice with A and the directional buttons. Practice uses fixed controls and sends no desktop clicks. Start the mouse when ready. The optional Wii cursor moves separately and uses the system pointer for actions such as clicking.

A or Z clicks and drags. B right-clicks. Hold C for precision. Press 1 to start or pause, 2 to switch between stick and sensor, and HOME to open Start. Up/down scroll, left/right navigate and +/− change volume. In D-pad mode, hold 2 for navigation or scrolling. Buttons supports shortcuts and window pinning. HOME is fixed.

**Ctrl + Alt + F8** stops output. Return home from setup or settings to start. Release all buttons before resuming after a disconnect. X minimizes. Right-click the taskbar or tray icon to quit.

The app keeps v1 settings intact. It stores preferences and the selected remote address locally in %LOCALAPPDATA%\WiiDesk\settings-v2.xml. Use Export settings to omit the address. Import only trusted files. Automatic mouse activation on launch is off for new users and on for migrated users. No additional driver installer is included. Elevated windows may block input.

Smoothing ranges from 0 to 200. Above 95, adaptive damping reduces small motions. Try 155 and lower it if the pointer lags. For active IR control, the cross shows aim before smoothing and the pink dot shows the filtered output. Stick movement is unaffected.

### Editing, rotation and gestures

In Pointer → Range, drag inside the blue rectangle to move it, or drag any highlighted edge or corner to resize it. Editing pauses the remote. Apply saves the calibration for the selected display. Cancel or Esc discards the preview. Start the mouse again after editing.

Windows mode rotates standard arrows, links and text cursors using IR and gravity. Custom replaces the arrow and link with your image. The Wii overlay moves separately. App-drawn cursors and resize handles are excluded. Changes to standard pointers apply system-wide while active. Pausing or quitting restores the saved Windows theme, which may discard unsaved changes. A helper attempts recovery on unexpected exit.

### Use your own cursor

1. Open **Pointer → lower-left list → Choose file…** and select a PNG (up to 2048×2048) or static CUR. Maximum file size is 16 MiB.
2. Click the tip in the preview and select **Apply**. CUR files start with their embedded hotspot. Select **Windows** to switch back.
3. The image and hotspot stay in `%LOCALAPPDATA%\WiiDesk\custom-cursor.dat` and are excluded from settings exports.

The optional hand comes from [PrimmR’s Wii Pointer Cursors](https://primmr.dev/projects/wii-pointer-cursors/). Download **HD Pointer Images** from the creator’s page, extract it and select **Pointer/512px/PointerP1-512.png**. You can also use **Pointer.cur** from **Windows Cursors**. No artwork is bundled or downloaded by WiiDesk. Check the creator’s terms before use.

Gestures are off by default. Assign Action button in Buttons, then use Gestures to configure or test the four directions. Reassigning the trigger disables its previous binding. Remove the trigger to disable gestures. Testing suppresses output. Build a sequence with the arrows, choose an action or keyboard shortcut, then save. Click any filled slot to remove a step. Use test copies a practice sequence. Hold the trigger for up to six motions in six seconds and release for one exact match. The bottom overlay shows recognized steps. Pause about 0.2 seconds between repeated strokes in the same direction. Singles control history or volume. Up then down toggles the desktop (Win+D). Alternating left and right four times toggles mute. For best results keep both IR lights visible. Without IR the accelerometer needs a brief rest between strokes.

### Pointer → Range

The blue rectangle maps to the display. Gray outlines the rotated IR sensor. Gold estimates the limit for seeing both dots at their last valid separation and angle. Raw IR ranges are X 0–1023 and Y 0–767. Corrected aim may fall outside them. Display / sensor compares calibrated axis lengths with the raw sensor spans.

Reset readings and sweep the four corners. The right pane shows projected aim before smoothing. Dashed mint lines are independent axis extrema. Green corners indicate samples within 3% on both axes. The trail retains 600 samples. Extrema persist until reset or mapping changes. Measurement works while paused. The Nunchuk dead zone ignores small displacements around center.

## Build and checks

On Windows 11 x64, run **build.cmd** from the extracted source folder. The build uses the .NET Framework 4.x compiler and WPF assemblies installed with Windows. Run **build.cmd test** for input and WinForms checks. Test output is written under work/. The UI tests use simulated mouse output and read the local Bluetooth inventory without pairing devices. Do not publish the work folder.

Optional switches include --show, --keys, --toggle, --paused and --exit. For local troubleshooting only, --diagnostic writes WiiDesk.status.txt in the working directory for up to 20 minutes. It includes input and pointer data. Do not upload this file. Use the in-app diagnostic preview instead.

This is an unsigned beta. Fresh pairing on another PC, multiple adapters, mixed DPI layouts and extended real-world drag sessions still need validation. WiiDesk is licensed under the [MIT License](LICENSE). Third-party cursors are subject to their own terms.
