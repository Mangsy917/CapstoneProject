using System.Text;
using Game.Common;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI.Hub
{
    // 의뢰 정보창의 출발을 누르면 열리는 출발 준비 화면 (의뢰 화면의 정보창 위에 두고 꺼 둔 상태로 둠)
    // - 왼쪽 위 세로 메뉴: 무기 → 모듈 → 소모품 → 출발. 고른 항목의 내용이 오른쪽에 나옴
    //   (지금은 화면 틀만 있음: 무기는 양손검 고정, 모듈은 확인만, 소모품은 가진 것 목록만)
    // - 출발: 고른 의뢰로 의뢰 씬에 들어감 (RequestBoard.StartRequest)
    // - 취소 키, 마우스 우클릭: 의뢰 정보창으로 돌아감
    // - ESC / Start: 시스템 설정을 엶
    public class DeparturePrep : MonoBehaviour
    {
        // 닫힌 다음 프레임까지 열린 것으로 봄 (닫은 키로 정보창까지 닫히는 것을 막음)
        public static bool DP_IsOpen => DP_openCount > 0 || Time.frameCount - DP_closedFrame <= 1;
        private static int DP_openCount;
        private static int DP_closedFrame = int.MinValue / 2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOpenState()
        {
            DP_openCount = 0;
            DP_closedFrame = int.MinValue / 2;
        }

        // 비워두면 씬에서 찾음
        [SerializeField] private UIControl DP_uiControl;
        [SerializeField] private HubMenu DP_hubMenu;
        [SerializeField] private RequestBoard DP_requestBoard;
        [SerializeField] private HubInventory DP_inventory;

        [Tooltip("왼쪽 위 세로 메뉴 (무기, 모듈, 소모품, 출발 순서)")]
        [SerializeField] private Button[] DP_menuButtons;

        [Header("오른쪽 내용")]
        [SerializeField] private TMP_Text _contentTitleText;
        [SerializeField] private TMP_Text _contentBodyText;
        [Tooltip("위쪽에 보일 의뢰 이름")]
        [SerializeField] private TMP_Text _requestNameText;

        [Tooltip("소모품 목록에 보일 아이템 (상점의 소모품)")]
        [SerializeField] private ShopItemData[] _consumableItems;

        private const int WeaponIndex = 0;
        private const int ModuleIndex = 1;
        private const int ConsumableIndex = 2;
        private const int DepartIndex = 3;

        private RequestNote _departingNote;
        private int DP_selectedIndex;
        private bool DP_lastSelect;

        void Awake()
        {
            if (DP_uiControl == null) DP_uiControl = FindAnyObjectByType<UIControl>(FindObjectsInactive.Include);
            if (DP_hubMenu == null) DP_hubMenu = FindAnyObjectByType<HubMenu>(FindObjectsInactive.Include);
            if (DP_requestBoard == null) DP_requestBoard = FindAnyObjectByType<RequestBoard>(FindObjectsInactive.Include);
            if (DP_inventory == null) DP_inventory = FindAnyObjectByType<HubInventory>(FindObjectsInactive.Include);

            for (int i = 0; i < DP_menuButtons.Length; i++)
            {
                int index = i;
                AddHover(DP_menuButtons[i], () => Select(index));
                DP_menuButtons[i].onClick.AddListener(() => Submit(index));
            }
        }

        void OnEnable()
        {
            DP_openCount++;
            if (DP_uiControl != null) DP_lastSelect = DP_uiControl.uiSelect;
        }

        void OnDisable()
        {
            DP_openCount--;
            DP_closedFrame = Time.frameCount;
            _departingNote = null;
        }

        void Update()
        {
            if (DP_uiControl == null) return;

            bool select = DP_uiControl.uiSelect;
            bool isSelectPressed = select && !DP_lastSelect;
            DP_lastSelect = select;

            if (SettingPopup.IsAnyOpen) return;

            if (DP_uiControl.uiClose)
            {
                DP_uiControl.uiClose = false;
                DP_hubMenu.OpenSetting();
            }
            else if (DP_uiControl.uiCancelDown || IsBackClicked())
            {
                DP_uiControl.uiCancelDown = false;
                gameObject.SetActive(false);
            }
            else if (DP_uiControl.uiUpStep)
            {
                Select((DP_selectedIndex - 1 + DP_menuButtons.Length) % DP_menuButtons.Length);
            }
            else if (DP_uiControl.uiDownStep)
            {
                Select((DP_selectedIndex + 1) % DP_menuButtons.Length);
            }
            else if (isSelectPressed)
            {
                Submit(DP_selectedIndex);
            }
        }

        public void Open(RequestNote note)
        {
            if (note == null) return;

            _departingNote = note;
            gameObject.SetActive(true);

            if (_requestNameText != null) _requestNameText.text = $"{note.NoteFaction} · {note.NotePlace}  <size=70%>{note.NoteLength}</size>";
            Select(WeaponIndex);
        }

        private void Submit(int index)
        {
            if (index == DepartIndex)
            {
                if (_departingNote != null) DP_requestBoard.StartRequest(_departingNote);
                return;
            }

            Select(index);
        }

        private void Select(int index)
        {
            DP_selectedIndex = index;
            for (int i = 0; i < DP_menuButtons.Length; i++)
            {
                bool isSelected = i == index;
                if (DP_menuButtons[i].image != null) DP_menuButtons[i].image.color = isSelected ? MenuColors.Highlight : MenuColors.Unselected;
                SelectedFontSize.Apply(DP_menuButtons[i], isSelected: isSelected);
            }

            ShowContent(index);
        }

        private void ShowContent(int index)
        {
            string title;
            string body;
            switch (index)
            {
                case WeaponIndex:
                    title = "무기";
                    body = "<color=#2FF2D9>양손검</color> (장착 중)\n\n" +
                           "다른 무기는 상점의 무기 탭에서 구매할 수 있습니다. (준비 중)";
                    break;
                case ModuleIndex:
                    title = "모듈";
                    body = $"의수 최대 전력: {GetMaxPower(PlayerProgress.PP_Level)}\n" +
                           "장착한 모듈: 없음\n\n" +
                           "모듈은 여기서 확인만 할 수 있습니다.\n바꾸려면 거점의 튜닝에서 장착하세요.";
                    break;
                case ConsumableIndex:
                    title = "소모품";
                    body = GetConsumableText();
                    break;
                default:
                    title = "출발";
                    body = "이 장비로 의뢰를 시작합니다.\n\n선택 키를 누르면 출발합니다.";
                    break;
            }

            if (_contentTitleText != null) _contentTitleText.text = title;
            if (_contentBodyText != null) _contentBodyText.text = body;
        }

        private string GetConsumableText()
        {
            StringBuilder builder = new StringBuilder("가진 소모품\n\n");
            bool hasItem = false;
            if (_consumableItems != null && DP_inventory != null)
            {
                foreach (ShopItemData item in _consumableItems)
                {
                    int count = DP_inventory.GetOwnedCount(item);
                    if (item == null || count <= 0) continue;
                    builder.AppendLine($"{item.ItemName}  x{count}");
                    hasItem = true;
                }
            }

            if (!hasItem) builder.AppendLine("<color=#808080>가진 소모품이 없습니다</color>");
            builder.Append("\n가져갈 소모품 고르기는 소지 한도가 정해진 뒤에 추가됩니다.");
            return builder.ToString();
        }

        // 기획서 3-1: 처음 5, 3레벨마다 +2 (30레벨에 25)
        private static int GetMaxPower(int level)
        {
            return 5 + 2 * (Mathf.Min(level, 30) / 3);
        }

        private static void AddHover(Button button, UnityEngine.Events.UnityAction onEnter)
        {
            EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
            if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ => onEnter());
            trigger.triggers.Add(entry);
        }

        private static bool IsBackClicked()
        {
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        }
    }
}
