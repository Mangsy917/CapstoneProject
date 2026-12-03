using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 키보드 / 컨트롤러 입력을 읽어서 방향과 버튼 상태로 정리합니다.
/// 커맨드(기술) 판정은 CharacterCommand에서 처리합니다.
///
/// 다른 스크립트보다 먼저 실행되도록 실행 순서를 앞당겨 두었습니다.
/// (CharacterMove, CharacterCommand가 같은 프레임의 최신 입력을 읽을 수 있도록)
/// </summary>
[DefaultExecutionOrder(-100)]
public class InputReader : MonoBehaviour
{
    [Header("사용할 Input Actions 에셋")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Char";

    private InputAction moveUp, moveDown, moveLeft, moveRight;
    private InputAction attackL, attackH, attackD, attackOD, openUI, restart;

    [Header("컨트롤러 방향 상태")]
    public bool controllerDL = false;
    public bool controllerD = false;
    public bool controllerDR = false;
    public bool controllerL = false;
    public bool controllerN = false;
    public bool controllerR = false;
    public bool controllerUL = false;
    public bool controllerU = false;
    public bool controllerUR = false;

    [Header("컨트롤러 공격 버튼 상태 (누르고 있는 동안 true)")]
    public bool buttonL = false;
    public bool buttonH = false;
    public bool buttonD = false;
    public bool buttonOD = false;

    [Header("이번 프레임에 새로 눌린 버튼 (누른 순간 1프레임만 true)")]
    public bool buttonLDown = false;
    public bool buttonHDown = false;
    public bool buttonDDown = false;
    public bool buttonODDown = false;

    public bool uiOpen = false;
    [Tooltip("끄면 옵션을 여는 키(ESC·Start) 입력을 받지 않음 (의뢰의 전투 중)")]
    public bool canOpenUI = true;

    [Header("재시작 키 (누른 순간 1프레임만 true)")]
    public bool restartDown = false;

    /// <summary>현재 방향을 넘버패드 숫자(1~9)로 표현한 값. 5 = 중립</summary>
    public int Direction { get; private set; } = 5;

    // 이 시각(실제 시간 기준)까지는 모든 입력을 누르지 않은 것으로 처리 (재시작 직후 등)
    private float blockedUntilTime;

    /// <summary>seconds(초) 동안 모든 입력을 누르지 않은 것으로 처리합니다. (방향은 중립)</summary>
    public void BlockInput(float seconds)
    {
        blockedUntilTime = Mathf.Max(blockedUntilTime, Time.unscaledTime + seconds);
    }

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError("[InputReader] InputActionAsset이 할당되지 않았습니다.");
            enabled = false;
            return;
        }

        // 컨트롤러 설정에서 바꾼 키를 적용 (씬을 넘어가도, 빌드에서는 껐다 켜도 유지)
        Game.Controller.KeyBindingStore.Apply(inputActions);

        var map = inputActions.FindActionMap(actionMapName, throwIfNotFound: true);

        moveUp = map.FindAction("Up");
        moveDown = map.FindAction("Down");
        moveLeft = map.FindAction("Left");
        moveRight = map.FindAction("Right");

        attackL = map.FindAction("AttackL");
        attackH = map.FindAction("AttackH");
        attackD = map.FindAction("AttackD");
        attackOD = map.FindAction("AttackOD");

        openUI = map.FindAction("OpenUI");
        restart = map.FindAction("Restart");
    }

    private void OnEnable()
    {
        inputActions?.FindActionMap(actionMapName)?.Enable();
    }

    private void OnDisable()
    {
        inputActions?.FindActionMap(actionMapName)?.Disable();
    }

    private void Update()
    {
        ReadAndApply();
    }

    private void ReadAndApply()
    {
        if (Time.unscaledTime < blockedUntilTime)
        {
            UpdateDirectionState(false, false, false, false);
            UpdateAttackButtonStates(false, false, false, false, false, false, false, false, false);
            restartDown = false;
            return;
        }

        bool up = moveUp != null && moveUp.IsPressed();
        bool down = moveDown != null && moveDown.IsPressed();
        bool left = moveLeft != null && moveLeft.IsPressed();
        bool right = moveRight != null && moveRight.IsPressed();

        bool l = attackL != null && attackL.IsPressed();
        bool h = attackH != null && attackH.IsPressed();
        bool d = attackD != null && attackD.IsPressed();
        bool od = attackOD != null && attackOD.IsPressed();

        bool lDown = attackL != null && attackL.WasPressedThisFrame();
        bool hDown = attackH != null && attackH.WasPressedThisFrame();
        bool dDown = attackD != null && attackD.WasPressedThisFrame();
        bool odDown = attackOD != null && attackOD.WasPressedThisFrame();

        bool open = canOpenUI && openUI != null && openUI.WasPressedThisFrame();

        UpdateDirectionState(up, down, left, right);
        UpdateAttackButtonStates(l, h, d, od, lDown, hDown, dDown, odDown, open);

        // 플레이스테이션 패드는 터치패드로만 재시작 (Share 버튼은 무시)
        restartDown = restart != null && restart.WasPressedThisFrame() &&
                      !ControllerTypeDetector.IsPlayStationShareButton(restart.activeControl);
    }

    private void UpdateDirectionState(bool up, bool down, bool left, bool right)
    {
        if (up && down)
        {
            up = false;
            down = false;
        }
        if (left && right)
        {
            left = false;
            right = false;
        }

        controllerDL = false;
        controllerD = false;
        controllerDR = false;
        controllerL = false;
        controllerN = false;
        controllerR = false;
        controllerUL = false;
        controllerU = false;
        controllerUR = false;

        if (up && right) { controllerUR = true; Direction = 9; }
        else if (up && left) { controllerUL = true; Direction = 7; }
        else if (down && right) { controllerDR = true; Direction = 3; }
        else if (down && left) { controllerDL = true; Direction = 1; }
        else if (up) { controllerU = true; Direction = 8; }
        else if (down) { controllerD = true; Direction = 2; }
        else if (left) { controllerL = true; Direction = 4; }
        else if (right) { controllerR = true; Direction = 6; }
        else { controllerN = true; Direction = 5; }
    }

    private void UpdateAttackButtonStates(bool l, bool h, bool d, bool od,
                                          bool lDown, bool hDown, bool dDown, bool odDown,
                                          bool opne)
    {
        buttonL = l;
        buttonH = h;
        buttonD = d;
        buttonOD = od;

        buttonLDown = lDown;
        buttonHDown = hDown;
        buttonDDown = dDown;
        buttonODDown = odDown;

        uiOpen = opne;
    }
}