using System.Collections.Generic;
using Game.Common;
using Game.Field;
using Game.UI.Hub;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // 의뢰 씬에서 ESC로 여는 전체 화면 메뉴 (PauseUI에 붙여서 사용, 5. UI/UX '의뢰 일시정지 창')
    // - 위쪽 탭 2개: 개요(플레이어 레벨·체력·목숨·장비·의뢰 진행) / 맵(의뢰의 갈림길 맵)
    //   탭은 LB·RB(키보드 Q·E)나 클릭으로 바꿈
    // - 오른쪽 아래 버튼: 계속하기 / 옵션 / 탈출 (버튼 동작은 씬에서 연결)
    // - 맵 탭: 지금 칸과 이어진 다음 칸을 고르면 그 칸이 다음 스테이지가 되고 메뉴가 닫힘
    //   맵 모양은 림버스 컴퍼니 거울 던전을 참고함: 왼쪽 시작 지점에서 팔각형 칸들이 세 높이로 이어짐
    //   칸 버튼은 SettingMenu의 메뉴 줄(_nodeParent 바로 아래)로 만들어서 위/아래·마우스·선택 키로 고름
    // - 튜토리얼 중에는 메뉴 대신 '튜토리얼을 건너뛰시겠습니까?' 창만 보여 주고, 창이 닫히면 메뉴도 닫음
    public class RequestPauseMenu : MonoBehaviour
    {
        [SerializeField] private RequestStage RPM_requestStage;
        [SerializeField] private ControlReaderSwitch _controlReaderSwitch;
        [SerializeField] private UIControl RPM_uiControl;
        [SerializeField] private SettingMenu RPM_settingMenu;

        [Header("화면")]
        [Tooltip("탭·내용·아래 버튼이 있는 창 (튜토리얼 중에는 숨김)")]
        [SerializeField] private GameObject RPM_menuWindow;
        [Tooltip("탈출(튜토리얼에서는 건너뛰기) 확인 창")]
        [SerializeField] private GameObject _giveUpPopup;

        [Header("탭")]
        [SerializeField] private Button _overviewTabButton;
        [SerializeField] private Button _mapTabButton;
        [SerializeField] private GameObject _overviewPanel;
        [SerializeField] private TMP_Text _overviewText;
        [Tooltip("맵 탭에서만 보이는 안내 글")]
        [SerializeField] private TMP_Text _mapGuideText;

        [Header("맵")]
        [Tooltip("칸 버튼을 넣을 곳 (SettingMenu가 고르는 메뉴 줄 패널)")]
        [SerializeField] private RectTransform _nodeParent;
        [Tooltip("칸 사이 선을 넣을 곳 (칸 버튼보다 뒤에 그려지도록 _nodeParent의 첫 자식)")]
        [SerializeField] private RectTransform _lineParent;
        [Tooltip("복제해서 쓸 칸 버튼 (꺼둔 채로 둠. 자식: IMG_Node, IMG_Ring, IMG_Icon, TXT_Node)")]
        [SerializeField] private Button _nodeTemplate;
        [Tooltip("맵 뒤의 배경 그림 (맵 탭에서만 보임)")]
        [SerializeField] private GameObject _mapBackground;
        [Tooltip("칸 종류별 아이콘 (일반, 중간보스, 보스, 보급, 의뢰 타겟 순서)")]
        [SerializeField] private Sprite[] _nodeIcons;
        [Tooltip("맨 왼쪽 시작 지점의 아이콘")]
        [SerializeField] private Sprite _startIcon;
        [Tooltip("고를 수 있는 길에 놓는 화살표")]
        [SerializeField] private Sprite _chevronSprite;
        [SerializeField] private Vector2 _chevronSize = new Vector2(44f, 36f);
        [Tooltip("맵 가운데 위치 (_nodeParent 기준)")]
        [SerializeField] private Vector2 _mapCenter = new Vector2(0f, 40f);
        [Tooltip("시작 지점과 마지막 줄 사이의 가로 거리")]
        [SerializeField] private float _mapWidth = 1400f;
        [Tooltip("한 줄 안의 칸 사이 세로 거리")]
        [SerializeField] private float _nodeSpacing = 190f;
        [Tooltip("아래 칸일수록 가운데에서 바깥으로 벌어지는 비율 (비스듬히 내려다보는 느낌)")]
        [SerializeField] private float _lanePerspective = 0.06f;
        [SerializeField] private float _lineThickness = 6f;
        [SerializeField] private Color RPM_normalColor = new Color(0.85f, 0.85f, 0.85f);
        [SerializeField] private Color _midBossColor = new Color(1f, 0.55f, 0.15f);
        [SerializeField] private Color _bossColor = new Color(0.9f, 0.15f, 0.15f);
        [SerializeField] private Color _supplyColor = new Color(0.35f, 0.8f, 0.45f);
        [SerializeField] private Color _targetColor = new Color(1f, 0.4f, 0.6f);
        [Tooltip("지나온 칸")]
        [SerializeField] private Color _visitedColor = new Color(0.3f, 0.3f, 0.3f);
        [Tooltip("지금은 갈 수 없는 칸에 섞을 어두운 색 (뒤의 선이 비치지 않도록 투명하게 하지 않음)")]
        [SerializeField] private Color _unreachableColor = new Color(0.12f, 0.14f, 0.16f);
        [Tooltip("지금은 갈 수 없는 칸에 남길 원래 색의 비율")]
        [Range(0f, 1f)]
        [SerializeField] private float _unreachableAlpha = 0.45f;
        [SerializeField] private Color _lineColor = new Color(1f, 1f, 1f, 0.25f);
        [Tooltip("지금 고를 수 있는 길의 선")]
        [SerializeField] private Color _openLineColor = new Color(1f, 0.8f, 0.5f);
        [Tooltip("지금 있는 칸의 테두리")]
        [SerializeField] private Color _currentRingColor = new Color(1f, 0.82f, 0.2f);
        [Tooltip("지나온 길의 선")]
        [SerializeField] private Color _pathLineColor = MenuColors.Highlight;

        private readonly List<GameObject> _mapObjects = new List<GameObject>();
        private bool _isMapShown;
        private bool _isMapRequested;

        // 정비구역의 '다음 스테이지로': 메뉴를 맵 탭으로 엶
        public void OpenMap()
        {
            _isMapRequested = true;
            _controlReaderSwitch.OpenSettingUI();
        }

        void Awake()
        {
            _overviewTabButton.onClick.AddListener(() => ShowTab(isMap: false));
            _mapTabButton.onClick.AddListener(() => ShowTab(isMap: true));
        }

        void OnEnable()
        {
            bool isTutorial = RPM_requestStage.IsTutorial;
            RPM_menuWindow.SetActive(!isTutorial);
            _giveUpPopup.SetActive(isTutorial);
            if (isTutorial) return;

            _overviewText.text = GetOverviewText();
            BuildMap();
            ShowTab(isMap: _isMapRequested);
            _isMapRequested = false;
        }

        void Update()
        {
            if (RPM_requestStage.IsTutorial)
            {
                // 건너뛰기 창에서 '아니오'나 취소 키로 창이 닫히면 게임으로 돌아감
                if (!_giveUpPopup.activeSelf) _controlReaderSwitch.CloseSettingUI();
                return;
            }

            if (SettingPopup.IsAnyOpen) return;
            if (RPM_uiControl.uiLeftPG || RPM_uiControl.uiRightPG) ShowTab(isMap: !_isMapShown);
        }

        private void ShowTab(bool isMap)
        {
            _isMapShown = isMap;
            _overviewPanel.SetActive(!isMap);
            if (_mapGuideText != null) _mapGuideText.gameObject.SetActive(isMap);
            if (_mapBackground != null) _mapBackground.SetActive(isMap);
            foreach (GameObject mapObject in _mapObjects) mapObject.SetActive(isMap);

            SetTabColor(_overviewTabButton, isSelected: !isMap);
            SetTabColor(_mapTabButton, isSelected: isMap);
            RPM_settingMenu.RefreshRows();
        }

        private static void SetTabColor(Button tabButton, bool isSelected)
        {
            if (tabButton.image != null) tabButton.image.color = isSelected ? MenuColors.Highlight : MenuColors.Unselected;
            SelectedFontSize.Apply(tabButton, isSelected);
        }

        private string GetOverviewText()
        {
            var health = RPM_requestStage.PlayerHealth;
            string healthText = health != null ? $"체력 {health.CurrentHealth:N0} / {health.MaxHealth:N0}" : "체력 -";
            // 보급과 의뢰 타겟 칸은 스테이지 수에 넣지 않음
            int stageCount = RPM_requestStage.Map != null ? RPM_requestStage.Map.BattleRowCount : 0;
            int clearedCount = RPM_requestStage.CurrentNode != null ? Mathf.Min(stageCount, RPM_requestStage.CurrentNode.RowIndex + 1) : 0;
            string place = RequestSession.HasRequest ? $"{RequestSession.RS_FactionName} · {RequestSession.RS_PlaceName}" : "의뢰 확인용";

            return "<size=120%><color=#2FF2D9>플레이어</color></size>\n" +
                   $"Lv. {PlayerProgress.GetLevelText()}    경험치 {PlayerProgress.PP_Experience} / {PlayerProgress.GetMaxExperience(PlayerProgress.PP_Level)}\n" +
                   $"크레딧 {PlayerProgress.PP_Credit:N0}\n" +
                   $"{healthText}\n" +
                   $"목숨 {RPM_requestStage.RemainingLives} / {RPM_requestStage.PlayerLives}\n\n" +
                   "<size=120%><color=#2FF2D9>장비</color></size>\n" +
                   "무기: 양손검\n" +
                   $"의수 최대 전력: {DeparturePrep.GetMaxPower(PlayerProgress.PP_Level)}\n" +
                   "장착한 모듈: 없음\n\n" +
                   "<size=120%><color=#2FF2D9>의뢰</color></size>\n" +
                   $"{place}\n" +
                   $"스테이지 {clearedCount} / {stageCount} 클리어 · 남은 스테이지 {stageCount - clearedCount}";
        }

        // 맵을 지금 상태로 새로 그림 (열 때마다)
        private void BuildMap()
        {
            // 같은 프레임에 SettingMenu가 지운 칸을 줄로 세지 않도록 먼저 끔
            foreach (GameObject mapObject in _mapObjects)
            {
                mapObject.SetActive(false);
                Destroy(mapObject);
            }
            _mapObjects.Clear();

            RequestMap map = RPM_requestStage.Map;
            if (map == null) return;

            var positions = new Dictionary<RequestMap.Node, Vector2>();
            int rowCount = map.NodeRows.Count;
            for (int rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                List<RequestMap.Node> nodes = map.NodeRows[rowIndex];
                // 시작 지점이 맨 왼쪽 한 줄을 차지함
                float x = -_mapWidth / 2f + _mapWidth * (rowIndex + 1) / rowCount;
                foreach (RequestMap.Node node in nodes)
                {
                    int laneOffset = node.LaneIndex - RequestMap.LaneCount / 2;
                    positions[node] = _mapCenter + new Vector2(x * (1f + _lanePerspective * laneOffset), -laneOffset * _nodeSpacing);
                }
            }

            IReadOnlyList<RequestMap.Node> visitedNodes = RPM_requestStage.VisitedNodes;
            Vector2 startPosition = _mapCenter + Vector2.left * (_mapWidth / 2f);
            foreach (RequestMap.Node firstNode in map.NodeRows[0])
                CreatePath(startPosition, positions[firstNode], isPath: IsVisited(firstNode, visitedNodes), isOpen: RPM_requestStage.CanChooseNode(firstNode));

            foreach (var pair in positions)
            foreach (RequestMap.Node nextNode in pair.Key.NextNodes)
            {
                bool isPath = IsVisited(pair.Key, visitedNodes) && IsVisited(nextNode, visitedNodes);
                bool isOpen = pair.Key == RPM_requestStage.CurrentNode && RPM_requestStage.CanChooseNode(nextNode);
                CreatePath(pair.Value, positions[nextNode], isPath, isOpen);
            }

            // 위 칸부터 메뉴 줄이 되도록 선(_lineParent) 바로 뒤에 순서대로 둠 (아래 버튼인 계속하기 등보다 앞)
            int siblingIndex = _lineParent.GetSiblingIndex() + 1;
            CreateStart(startPosition, siblingIndex++);
            foreach (var pair in positions) CreateNode(pair.Key, pair.Value, visitedNodes, siblingIndex++);
        }

        private static bool IsVisited(RequestMap.Node node, IReadOnlyList<RequestMap.Node> visitedNodes)
        {
            for (int index = 0; index < visitedNodes.Count; index++)
                if (visitedNodes[index] == node) return true;
            return false;
        }

        // 두 칸을 잇는 길. 지금 고를 수 있는 길은 밝게 하고 가운데에 화살표를 놓음
        private void CreatePath(Vector2 from, Vector2 to, bool isPath, bool isOpen)
        {
            CreateLine(from, to, isPath ? _pathLineColor : isOpen ? _openLineColor : _lineColor);
            if (!isOpen || _chevronSprite == null) return;

            Vector2 offset = to - from;
            Image chevron = CreateMapImage("IMG_MapChevron", (from + to) / 2f, _chevronSize, _openLineColor);
            chevron.sprite = _chevronSprite;
            chevron.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
        }

        private void CreateLine(Vector2 from, Vector2 to, Color color)
        {
            Vector2 offset = to - from;
            Image line = CreateMapImage("IMG_MapLine", (from + to) / 2f, new Vector2(offset.magnitude, _lineThickness), color);
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
        }

        private Image CreateMapImage(string objectName, Vector2 position, Vector2 size, Color color)
        {
            var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            var rectTransform = (RectTransform)imageObject.transform;
            rectTransform.SetParent(_lineParent, false);
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;

            var image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            _mapObjects.Add(imageObject);
            return image;
        }

        private Button CreateNodeButton(Vector2 position, int siblingIndex, Sprite icon, Color iconColor, Color ringColor, string label)
        {
            Button button = Instantiate(_nodeTemplate, _nodeParent);
            button.gameObject.SetActive(true);
            button.transform.SetSiblingIndex(siblingIndex);
            ((RectTransform)button.transform).anchoredPosition = position;

            button.transform.Find("IMG_Ring").GetComponent<Image>().color = ringColor;
            Image iconImage = button.transform.Find("IMG_Icon").GetComponent<Image>();
            iconImage.sprite = icon;
            iconImage.color = iconColor;
            TMP_Text nodeText = button.GetComponentInChildren<TMP_Text>();
            nodeText.text = label;
            nodeText.color = iconColor;

            _mapObjects.Add(button.gameObject);
            return button;
        }

        // 맨 왼쪽 시작 지점 (고를 수 없음). 첫 칸을 고르기 전에는 여기가 지금 위치
        private void CreateStart(Vector2 position, int siblingIndex)
        {
            bool isCurrent = RPM_requestStage.CurrentNode == null;
            Color color = isCurrent ? _currentRingColor : _visitedColor;
            Button button = CreateNodeButton(position, siblingIndex, _startIcon, color, color, isCurrent ? "지금 위치" : "시작");
            button.interactable = false;
        }

        private void CreateNode(RequestMap.Node node, Vector2 position, IReadOnlyList<RequestMap.Node> visitedNodes, int siblingIndex)
        {
            RequestMap.Node currentNode = RPM_requestStage.CurrentNode;
            bool isCurrent = node == currentNode;
            bool canChoose = RPM_requestStage.CanChooseNode(node);
            Color color = GetStageColor(node.StageType);
            if (IsVisited(node, visitedNodes) && !isCurrent) color = _visitedColor;
            else if (!isCurrent && !canChoose) color = Color.Lerp(_unreachableColor, color, _unreachableAlpha);
            string stageName = RequestStagePlan.GetStageName(node.StageType);
            int iconIndex = (int)node.StageType;
            Sprite icon = iconIndex < _nodeIcons.Length ? _nodeIcons[iconIndex] : null;
            Button button = CreateNodeButton(position, siblingIndex, icon, color, isCurrent ? _currentRingColor : color, isCurrent ? "지금 위치" : stageName);
            button.interactable = canChoose;

            if (canChoose)
            {
                button.onClick.AddListener(() =>
                {
                    RPM_requestStage.ChooseNextNode(node);
                    _controlReaderSwitch.CloseSettingUI();
                });
                RPM_settingMenu.ConnectHover(button);
            }
        }

        private Color GetStageColor(StageType stageType)
        {
            switch (stageType)
            {
                case StageType.MidBoss: return _midBossColor;
                case StageType.Boss: return _bossColor;
                case StageType.Supply: return _supplyColor;
                case StageType.Target: return _targetColor;
                default: return RPM_normalColor;
            }
        }
    }
}
