using System.Collections.Generic;

static class I
{
    public static bool en;
    public static string T(string ko, string eng)
    {
        return en ? eng : ko;
    }

    static Dictionary<string, string> labels = new Dictionary<string, string>
    {
        {"범위 보기","Range"},
        {
            "연결 확인 중",
            "Checking connection"
        },
        {
            "실시간 입력",
            "Live input"
        },
        {
            "화면 보정",
            "Calibrate"
        },
        {
            "중앙 맞춤",
            "Recenter"
        },
        {
            "좌우 반전",
            "Flip X"
        },
        {
            "상하 반전",
            "Flip Y"
        },
        {
            "방향키 모드",
            "D-pad mode"
        },
        {
            "포인터 초기화",
            "Reset pointer"
        },
        {
            "Wii 전용 커서",
            "Wii cursor"
        },
        {
            "자동 · 조준 / 스틱",
            "Auto · aim / stick"
        },
        {
            "센서바 조준 고정",
            "Sensor bar"
        },
        {
            "눈차크 스틱 고정",
            "Nunchuk stick"
        },
        {
            "마우스 시작",
            "Start mouse"
        },
        {
            "작업표시줄로",
            "Minimize"
        },
        {
            "사용법",
            "Help"
        },
        {
            "WiiDesk 열기",
            "Open WiiDesk"
        },
        {
            "마우스 시작 / 정지",
            "Start / pause"
        },
        {
            "완전 종료",
            "Quit WiiDesk"
        },
        {
            "주 화면",
            "Main"
        },
        {
            "왼쪽 화면",
            "Left"
        },
        {
            "위쪽 화면",
            "Upper"
        },
        {
            "보조 화면",
            "Other"
        },
        {
            "WiiDesk   ·   Wii 리모컨 마우스",
            "WiiDesk 2.0"
        },
        {
            "   ·   맨 앞 고정",
            "   ·   Pinned"
        },
        {
            "눈차크 감도   ",
            "Stick speed   "
        },
        {
            "센서바 감도   ",
            "IR sensitivity   "
        },
        {
            "손떨림 보정    ",
            "Smoothing    "
        },
        {
            "포인터 설정",
            "Pointer"
        },
        {
            "키 할당",
            "Buttons"
        },
        {
            "포인터",
            "Pointer"
        },
        {
            "리모컨으로 화면 중앙을 가리킨 채 적외선 두 점이 잡히면 다시 누르세요.",
            "Aim at the center with both lights in view and try again."
        },
        {
            "확인 중",
            "checking"
        },
        {
            "% (추정)",
            "% (est.)"
        },
        {
            "눈차크 사용 중",
            "Stick active"
        },
        {
            "방향키 사용 중",
            "D-pad active"
        },
        {
            "마우스 사용 중",
            "Mouse active"
        },
        {
            "조준 대기",
            "Waiting for aim"
        },
        {
            "일시 정지",
            "Paused"
        },
        {
            "멈춤 · 시작 버튼 사용",
            "Preview only"
        },
        {
            "전용 커서 작동 중",
            "Wii cursor active"
        },
        {
            "Windows 마우스 작동 중",
            "Windows mouse active"
        },
        {
            "눈차크 연결 대기",
            "Connect a Nunchuk"
        },
        {
            "센서바 신호 대기",
            "Aim at the bar"
        },
        {
            "정지    ",
            "Pause    "
        },
        {
            "시작    ",
            "Start    "
        },
        {
            "다시 보정",
            "Recalibrate"
        },
        {
            "눈차크 스틱 이동\nZ·C 설정은 키 할당에서",
            "Nunchuk stick\nEdit Z and C in Buttons"
        },
        {
            "십자키로 포인터 이동\n2를 누르고 스크롤 / 탐색",
            "D-pad to move\nHold 2 to scroll or navigate"
        },
        {
            "연결되면 자동으로 인식합니다",
            "Waiting for input"
        },
        {
            "적외선  ",
            "IR dots   "
        },
        {
            "점    ",
            "    "
        },
        {
            "추적 중",
            "Tracking"
        },
        {
            "바 양쪽을 함께 비춰 주세요",
            "Aim at both lights"
        },
        {
            "눈차크   ",
            "Nunchuk   "
        },
        {
            "버튼   ",
            "Buttons   "
        },
        {
            "십자키로 이동   ·   2 + 십자키로 스크롤 / 탐색   ·   2 단독은 모드 전환",
            "Move with D-pad   ·   Hold 2 to scroll or navigate"
        },
        {
            "설정 저장 실패 · 폴더 권한을 확인하세요",
            "Save failed. Check folder permissions."
        },
        {
            "Windows가 입력을 제한했습니다. 일반 권한 창에서 확인하세요.",
            "Input blocked. Try a non-elevated window."
        },
        {
            "긴급 정지   Ctrl + Alt + F8",
            "Emergency stop   Ctrl + Alt + F8"
        },
        {
            "정지   ",
            "Stop   "
        },
        {
            "화면 보정 적용됨",
            "Calibrated"
        },
        {
            "첫 사용 시 화면 보정을 권장합니다.",
            "Calibrate for IR pointing."
        },
        {
            " 키 지정",
            " shortcut"
        },
        {
            " 버튼에 지정할 키를 누르세요",
            "  ·  Press a key"
        },
        {
            "단일 키 또는 Ctrl, Alt, Shift 조합을 입력할 수 있습니다.",
            "Use a key alone or with Ctrl, Alt or Shift."
        },
        {
            "현재   ",
            "Current   "
        },
        {
            "취소",
            "Cancel"
        },
        {
            "적용",
            "Apply"
        },
        {
            " 기능",
            " action"
        },
        {
            "키 지정",
            "Set key"
        },
        {
            " 키보드 단축키 지정",
            " keyboard shortcut"
        },
        {
            "Z·C는 눈차크 버튼입니다. HOME은 Windows 시작 메뉴를 엽니다.",
            "Z and C are Nunchuk buttons. HOME opens the Windows Start menu."
        },
        {
            "되돌리기",
            "Undo"
        },
        {
            "기본값",
            "Defaults"
        },
        {
            "저장 실패 · 폴더 권한 확인",
            "Save failed"
        },
        {
            "저장 중…",
            "Saving…"
        },
        {
            "입력    ",
            "Input    "
        },
        {
            "목록에서 선택하거나 ‘키 지정’  ·  자동 저장",
            "Select an action or set a key  ·  Auto-save"
        },
        {
            "센서바 양쪽 불빛이 보이도록 조준하세요",
            "Aim so both ends of the bar are visible"
        },
        {
            "적외선 두 점이 필요합니다. 조금 뒤로 물러나세요.",
            "Two IR lights needed. Step back a little."
        },
        {
            "움직임이 작거나 순서가 달라요. 중앙부터 다시 시작하세요.",
            "Try again from the center, following the targets in order."
        },
        {
            "다음 표적으로 이동하세요",
            "Move to the next target"
        },
        {
            "표적을 가리킨 채 A를 한 번 누르세요",
            "Point at the target and press A once"
        },
        {
            "잠시 멈춰 주세요",
            "Hold still"
        },
        {
            "WiiDesk    /    화면 보정     ",
            "WiiDesk    /    Calibration     "
        },
        {
            "B  ·  HOME  ·  Esc  ·  마우스 오른쪽 버튼으로 취소",
            "Cancel with B, HOME, Esc or right-click"
        },
        {
            "리모컨 연결 대기",
            "Waiting for remote"
        },
        {
            "센서바를 향해 주세요",
            "Aim at the sensor bar"
        },
        {
            "리모컨 대기 중 · A를 눌러 깨우세요",
            "Waiting for remote · Press A to wake"
        },
        {
            "응답 대기 중",
            "Waiting for a response"
        },
        {
            "연결 끊김",
            "Disconnected"
        },
        {
            "초기화 실패 ",
            "Initialization failed "
        },
        {
            "적외선 카메라 다시 연결 중",
            "Reconnecting IR camera"
        }
    };
    public static string Tr(string input)
    {
        string output;
        return en && labels.TryGetValue(input, out output) ? output : input;
    }
}
