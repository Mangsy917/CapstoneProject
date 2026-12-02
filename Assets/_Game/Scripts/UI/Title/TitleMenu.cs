using Game.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 타이틀 화면의 UIManager에 붙여서 사용
// 메뉴는 세 단계이고 한 번에 한 단계만 보임 (버튼의 OnClick에 아래 Press 함수를 연결)
// - 처음: 게임 시작 / 설정 / 더보기 / 게임 종료 (설정은 옵션 창(P_OptionWindow)의 Open에 바로 연결)
// - 게임 시작: 새로운 게임 / 불러오기 / 뒤로 (저장 데이터가 없으면 불러오기는 회색이고 고를 수 없음)
// - 난이도 선택: 쉬움 / 보통 / 어려움 / 뒤로. 고르면 새로운 게임을 시작하고 튜토리얼 전투(의뢰 씬)로 감
//   난이도는 나중에 바꿀 수 없음
// 키보드/컨트롤러(UIControl)와 마우스가 같은 선택 상태를 공유함
// - 위/아래(W/S): 선택 이동 (끝에서 누르면 반대쪽 끝으로)
// - 마우스 올리기: 그 버튼이 선택됨
// - 선택 키(J) / 마우스 클릭: 선택된 버튼의 OnClick 실행
// - 취소 키: 한 단계 뒤로
// 옵션 창이 열려 있는 동안에는 입력을 받지 않음 (취소 키로 닫는 것은 옵션 창이 처리)
public class TitleMenu : MonoBehaviour
{
    private enum MenuStep
    {
        Main,
        Start,
        Difficulty
    }

    [SerializeField] private UIControl uiControl;
    [Tooltip("난이도를 고른 뒤 이동할 씬 이름 (튜토리얼 전투를 하는 의뢰 씬)")]
    [SerializeField] private string sceneName = "Request";
    [Tooltip("새로운 게임의 처음 값 (레벨, 크레딧)")]
    [SerializeField] private PlayerStartData TM_startData;

    [Header("처음 메뉴 (게임 시작, 설정, 더보기, 게임 종료)")]
    [SerializeField] private GameObject _mainPanel;
    [SerializeField] private Button[] mainButtons;

    [Header("게임 시작 메뉴 (새로운 게임, 불러오기, 뒤로)")]
    [SerializeField] private GameObject _startPanel;
    [SerializeField] private Button[] _startButtons;
    [SerializeField] private Button _loadButton;

    [Header("난이도 선택 메뉴 (쉬움, 보통, 어려움, 뒤로)")]
    [SerializeField] private GameObject _difficultyPanel;
    [SerializeField] private Button[] _difficultyButtons;
    [Tooltip("고르고 있는 난이도의 설명")]
    [SerializeField] private TMP_Text _difficultyText;

    [Tooltip("안내 글 (미완성 메뉴 등)")]
    [SerializeField] private TMP_Text TM_noticeText;

    private MenuStep _menuStep = MenuStep.Main;

    // 단계마다 선택된 버튼 번호 (뒤로 오면 원래 고르던 버튼으로 돌아감)
    private readonly int[] _selectedIndexes = new int[3];

    // 누르고 있는 동안 계속 넘어가지 않도록 이전 프레임 입력을 기억
    private bool prevSelect;

    private static readonly string[] _difficultyDescriptions =
    {
        "적의 공격이 뜸하고 반응이 느립니다.\n격투 게임이 처음이라면 추천합니다.",
        "기본 난이도입니다.",
        "적이 자주 공격하고 게이지를 적극적으로 씁니다.\n보스가 패링을 자주 합니다."
    };

    void Awake()
    {
        AddHovers(mainButtons, MenuStep.Main);
        AddHovers(_startButtons, MenuStep.Start);
        AddHovers(_difficultyButtons, MenuStep.Difficulty);

        // 저장 기능이 생기기 전까지 불러오기는 항상 꺼짐
        if (_loadButton != null) _loadButton.interactable = GameSession.HasSaveData;

        // 처음 난이도 커서는 보통
        _selectedIndexes[(int)MenuStep.Difficulty] = (int)GameDifficulty.Normal;
    }

    void Start()
    {
        ShowStep(MenuStep.Main);
    }

    void Update()
    {
        if (uiControl == null) return;

        bool select = uiControl.uiSelect;

        // 옵션 창(공격 버튼 설정 창 포함)이 열려 있으면 입력만 기억하고 메뉴는 움직이지 않음
        if (IsWindowOpen())
        {
            prevSelect = select;
            return;
        }

        // 길게 눌러 연속 이동 중이면 맨 위/맨 아래에서 멈춤
        if (uiControl.uiUpStep) Move(-1, canWrap: !uiControl.isRepeating);
        else if (uiControl.uiDownStep) Move(1, canWrap: !uiControl.isRepeating);

        if (uiControl.uiCancelDown)
        {
            uiControl.uiCancelDown = false;
            PressBackBT();
        }
        else if (select && !prevSelect)
        {
            Submit();
        }

        prevSelect = select;
    }

    // 처음 메뉴 > 게임 시작
    public void PressStartBT()
    {
        ShowStep(MenuStep.Start);
    }

    // 처음 메뉴 > 더보기 (도감·갤러리는 아직 없음)
    public void PressMoreBT()
    {
        ShowNotice("미완성된 시스템입니다");
    }

    public void PressExitBT()
    {
        Application.Quit();
        // 에디터 전용 코드는 빌드에 들어가면 빌드가 실패하므로 에디터에서만 컴파일
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // 게임 시작 > 새로운 게임
    public void PressNewGameBT()
    {
        ShowStep(MenuStep.Difficulty);
    }

    // 게임 시작 > 불러오기 (저장 기능이 생기면 연결)
    public void PressLoadBT()
    {
        ShowNotice("저장된 게임이 없습니다");
    }

    // 난이도 선택 > 쉬움(0) / 보통(1) / 어려움(2)
    public void PressDifficultyBT(int difficultyIndex)
    {
        GameSession.StartNewGame((GameDifficulty)difficultyIndex, TM_startData);
        LoadingScene.LoadScene(sceneName);
    }

    // 뒤로 버튼, 취소 키: 한 단계 뒤로 (처음 메뉴에서는 아무것도 하지 않음)
    public void PressBackBT()
    {
        if (_menuStep == MenuStep.Difficulty) ShowStep(MenuStep.Start);
        else if (_menuStep == MenuStep.Start) ShowStep(MenuStep.Main);
    }

    private static bool IsWindowOpen()
    {
        return Game.UI.Setting.OptionWindow.OW_IsOpen || Game.UI.Setting.KeyBindingWindow.IsOpen;
    }

    private void ShowStep(MenuStep step)
    {
        _menuStep = step;
        if (_mainPanel != null) _mainPanel.SetActive(step == MenuStep.Main);
        if (_startPanel != null) _startPanel.SetActive(step == MenuStep.Start);
        if (_difficultyPanel != null) _difficultyPanel.SetActive(step == MenuStep.Difficulty);
        ShowNotice("");
        Refresh();
    }

    private Button[] GetButtons(MenuStep step)
    {
        switch (step)
        {
            case MenuStep.Start: return _startButtons;
            case MenuStep.Difficulty: return _difficultyButtons;
            default: return mainButtons;
        }
    }

    // dir -1: 위, 1: 아래
    // canWrap: 끝에서 반대쪽 끝으로 넘어갈 수 있는지 (false면 끝에서 멈춤)
    private void Move(int dir, bool canWrap = true)
    {
        Button[] buttons = GetButtons(_menuStep);
        if (buttons == null || buttons.Length == 0) return;

        int index = _selectedIndexes[(int)_menuStep];
        int next = index + dir;
        if (!canWrap && (next < 0 || next >= buttons.Length)) return;

        _selectedIndexes[(int)_menuStep] = (next + buttons.Length) % buttons.Length;
        Refresh();
    }

    // 선택된 버튼 실행
    private void Submit()
    {
        Button[] buttons = GetButtons(_menuStep);
        if (buttons == null || buttons.Length == 0) return;

        Button button = buttons[_selectedIndexes[(int)_menuStep]];
        if (button.interactable) button.onClick.Invoke();
        else ShowNotice("저장된 게임이 없습니다");
    }

    private void AddHovers(Button[] buttons, MenuStep step)
    {
        if (buttons == null) return;

        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            AddHover(buttons[i], () =>
            {
                if (IsWindowOpen() || _menuStep != step) return;
                _selectedIndexes[(int)step] = index;
                Refresh();
            });
        }
    }

    private void AddHover(Button button, UnityEngine.Events.UnityAction onEnter)
    {
        EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ => onEnter());
        trigger.triggers.Add(entry);
    }

    // 선택된 버튼만 거점과 같은 청록 배경에 글자를 키움, 고를 수 없는 버튼은 회색 글자
    private void Refresh()
    {
        Button[] buttons = GetButtons(_menuStep);
        if (buttons == null) return;

        int selectedIndex = _selectedIndexes[(int)_menuStep];
        for (int i = 0; i < buttons.Length; i++)
        {
            bool isSelected = i == selectedIndex;
            if (buttons[i].image != null) buttons[i].image.color = isSelected ? Game.UI.MenuColors.Highlight : Game.UI.MenuColors.Unselected;

            TMP_Text label = buttons[i].GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.color = buttons[i].interactable ? Game.UI.MenuColors.EnabledText : Game.UI.MenuColors.DisabledText;

            Game.UI.SelectedFontSize.Apply(buttons[i], isSelected: isSelected);
        }

        if (_menuStep == MenuStep.Difficulty && _difficultyText != null)
        {
            bool isDifficulty = selectedIndex < _difficultyDescriptions.Length;
            _difficultyText.text = isDifficulty
                ? $"{_difficultyDescriptions[selectedIndex]}\n\n<color=#FFD966>난이도는 시작한 뒤에 바꿀 수 없습니다.</color>"
                : "";
        }
    }

    private void ShowNotice(string message)
    {
        if (TM_noticeText != null) TM_noticeText.text = message;
    }
}
