using System.Collections;
using System.Collections.Generic;
using Game.Character;
using Game.Common;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Field
{
    // 의뢰 씬의 진행 (GameManager에 붙여서 사용, 맵은 연습장 맵을 그대로 씀)
    // - 거점에서 고른 의뢰(RequestSession)로 갈림길 맵(RequestMap)을 만들고, 스테이지의 적은 RequestStagePlan으로 정함
    // - 일반 의뢰는 바로 전투하지 않고 맵에서 첫 줄의 칸을 고름 (메인 의뢰는 바로 일반 스테이지)
    // - 스테이지: 적이 한 명씩 차례로 나오고, 모두 쓰러뜨리면 클리어
    //   적은 AI 없는 더미(흰 사각형 P_EnemyDummy)이고, 등급별 색과 최대 체력으로만 구분함
    // - 스테이지 사이: 정비구역. 같은 맵에서 비전투 상태(냉각수 회복 ×3)가 됨
    //   L 버튼이나 '다음 스테이지로' 버튼을 누르면 ESC 메뉴(RequestPauseMenu)의 맵 탭이 열리고, 거기서 고른 칸이 다음 스테이지
    // - ESC(옵션 여는 키)는 정비구역에서만 받음. 전투 중에는 입력을 받지 않음 (튜토리얼은 언제든 건너뛰기 창)
    // - 보급 칸은 전투 없이 정비구역으로 지나감 (임시 상점은 아직 없음)
    // - 마지막 칸(의뢰 타겟, 메인 의뢰는 보스)을 클리어하면 '의뢰 성공', 플레이어 목숨을 모두 잃으면 '의뢰 실패' 글을 띄운 뒤 거점으로 돌아감
    //   체력이 0이 되면 목숨 하나를 잃고 그 자리에서 체력이 가득 참 (결과 화면·보상·내면과의 대결은 아직 없음)
    // - 플레이어 목숨과 스테이지의 남은 적은 체력바 위 칸(LifeIcons)으로, 의뢰 진행은 ESC 메뉴의 개요·맵 탭에서 보여 줌
    // - 체력은 스테이지 사이에도 그대로 이어짐
    // - ESC 메뉴의 '탈출'(GiveUp): 지금 스테이지에서 의뢰 실패로 처리하고 거점으로 돌아감
    // - 새로운 게임을 시작한 직후(GameSession.IsTutorialPending)에는 의뢰 대신 튜토리얼 전투(TutorialStage)를 진행함
    public class RequestStage : MonoBehaviour
    {
        // 등급별 더미의 모습
        [System.Serializable]
        private class RankLook
        {
            [Tooltip("의뢰에 적 이름이 없을 때 보일 이름")]
            [SerializeField] private string _rankName;
            [Tooltip("흰 사각형 더미에 곱할 색")]
            [SerializeField] private Color _tintColor = Color.white;
            [Tooltip("최대 체력 (일반 7,000 / 엘리트 10,000 / 보스 13,000 / 네임드 12,000은 임시 값)")]
            [Min(1)]
            [SerializeField] private int RS_maxHealth = 7000;

            public string RankName => _rankName;
            public Color TintColor => _tintColor;
            public int RS_MaxHealth => RS_maxHealth;
        }

        [Header("적")]
        [Tooltip("적으로 쓸 더미 프리팹 (흰 사각형)")]
        [SerializeField] private GameObject RS_enemyPrefab;
        [Tooltip("일반, 엘리트, 보스, 네임드 순서 (EnemyRank)")]
        [SerializeField] private RankLook[] _rankLooks;
        [Tooltip("새 적이 나타날 때 플레이어와의 거리")]
        [SerializeField] private float _spawnDistance = 3f;
        [Tooltip("적이 나타날 수 있는 x 범위 (가운데에서 양쪽으로)")]
        [SerializeField] private float _spawnHalfWidth = 4.5f;
        [Tooltip("적을 쓰러뜨린 뒤 다음 적이 나올 때까지의 시간(초)")]
        [SerializeField] private float _nextEnemyDelay = 1.2f;

        [Header("태그")]
        [SerializeField] private string RS_playerTag = "Player";
        [SerializeField] private string RS_enemyTag = "Enemy";

        [Header("플레이어")]
        [Tooltip("의뢰 시작 때의 목숨 수")]
        [Min(1)]
        [SerializeField] private int _playerLives = 2;

        [Header("화면")]
        [Tooltip("플레이어 체력바 위: 남은 목숨 (파란 네모)")]
        [SerializeField] private LifeIcons _playerLifeIcons;
        [Tooltip("적 체력바 위: 스테이지의 남은 적 (빨간 네모)")]
        [SerializeField] private LifeIcons _enemyLifeIcons;
        [Tooltip("ESC로 여는 전체 화면 메뉴 (개요·맵 탭)")]
        [SerializeField] private RequestPauseMenu _pauseMenu;
        [Tooltip("정비구역 창 (평소에는 꺼둠)")]
        [SerializeField] private GameObject _maintenancePanel;
        [SerializeField] private TMP_Text _maintenanceText;
        [SerializeField] private Button _nextStageButton;
        [Tooltip("가운데에 크게 띄울 결과 글 (평소에는 꺼둠)")]
        [SerializeField] private TMP_Text _resultText;
        [Tooltip("결과 글을 보여 주는 시간(초, 실제 시간)")]
        [SerializeField] private float _resultTime = 2.5f;
        [SerializeField] private string RS_hubSceneName = "Hub";

        [Header("확인용")]
        [Tooltip("거점을 거치지 않고 이 씬을 바로 플레이했을 때의 스테이지 수")]
        [Min(1)]
        [SerializeField] private int _testStageCount = 3;

        [Header("튜토리얼")]
        [Tooltip("새로운 게임 직후에 진행할 튜토리얼 전투 (같은 오브젝트에 붙여 둠)")]
        [SerializeField] private TutorialStage _tutorialStage;

        // 비워두면 씬에서 찾음
        [SerializeField] private InputReader RS_inputReader;

        private RequestMap _map;
        private RequestMap.Node _currentNode;
        private RequestMap.Node _nextNode;
        private readonly List<RequestMap.Node> _visitedNodes = new List<RequestMap.Node>();
        private CharacterHealth _playerHealth;
        private CharacterGauge _playerGauge;
        private bool _isNextRequested;
        private bool _isMaintenance;
        private bool _isFinished;
        private int _currentStageNumber = 1;
        private int _remainingLives;

        public RequestMap Map => _map;
        /// <summary>지금(또는 방금 클리어한) 스테이지의 칸</summary>
        public RequestMap.Node CurrentNode => _currentNode;
        /// <summary>지나온 칸 (지금 칸 포함, 순서대로)</summary>
        public IReadOnlyList<RequestMap.Node> VisitedNodes => _visitedNodes;
        /// <summary>지금 맵에서 고를 수 있는 칸인지 (시작할 때는 첫 줄, 정비구역에서는 지금 칸과 이어진 칸)</summary>
        public bool CanChooseNode(RequestMap.Node node)
        {
            if (!_isMaintenance) return false;
            return _currentNode == null ? node.RowIndex == 0 : _currentNode.NextNodes.Contains(node);
        }

        public bool IsTutorial => _tutorialStage != null && _tutorialStage.TS_IsRunning;
        public int PlayerLives => _playerLives;
        public int RemainingLives => _remainingLives;
        public CharacterHealth PlayerHealth => _playerHealth;

        void Awake()
        {
            if (RS_inputReader == null) RS_inputReader = FindAnyObjectByType<InputReader>(FindObjectsInactive.Include);
            if (_nextStageButton != null) _nextStageButton.onClick.AddListener(RequestNextStage);
            if (_maintenancePanel != null) _maintenancePanel.SetActive(false);
            if (_resultText != null) _resultText.gameObject.SetActive(false);
        }

        void Start()
        {
            GameObject player = GameObject.FindGameObjectWithTag(RS_playerTag);
            if (player != null)
            {
                _playerHealth = player.GetComponent<CharacterHealth>();
                _playerGauge = player.GetComponent<CharacterGauge>();
            }

            // 연습장의 더미가 씬에 남아 있으면 지움 (적은 이 스크립트가 만듦)
            foreach (GameObject enemy in GameObject.FindGameObjectsWithTag(RS_enemyTag))
            {
                enemy.tag = "Untagged";
                Destroy(enemy);
            }

            if (GameSession.IsTutorialPending && _tutorialStage != null)
            {
                if (_playerLifeIcons != null) _playerLifeIcons.gameObject.SetActive(false);
                if (_enemyLifeIcons != null) _enemyLifeIcons.gameObject.SetActive(false);
                _tutorialStage.Begin(this, _playerHealth, _playerGauge);
                SetCanOpenMenu(true);
                return;
            }

            SetCanOpenMenu(false);
            int stageCount = RequestSession.HasRequest ? RequestSession.StageCount : _testStageCount;
            _map = RequestMap.Build(RequestSession.HasRequest && RequestSession.IsMainRequest, stageCount);

            StartCoroutine(RequestRoutine());
        }

        void Update()
        {
            if (!_isMaintenance || RS_inputReader == null || !RS_inputReader.isActiveAndEnabled) return;
            if (RS_inputReader.buttonLDown) RequestNextStage();
        }

        // 일시정지 창 > 탈출 > 예: 지금 스테이지에서 의뢰 실패로 처리
        public void GiveUp()
        {
            if (_isFinished) return;

            if (_tutorialStage != null && _tutorialStage.TS_IsRunning)
            {
                _isFinished = true;
                _tutorialStage.Skip();
                return;
            }

            StopAllCoroutines();
            StartCoroutine(FinishRoutine(isSucceeded: false, stageNumber: _currentStageNumber));
        }

        // 정비구역 > 다음 스테이지로: ESC 메뉴의 맵 탭을 열어 다음 칸을 고르게 함
        public void RequestNextStage()
        {
            if (_isMaintenance && _pauseMenu != null) _pauseMenu.OpenMap();
        }

        // 맵 탭에서 갈 수 있는 칸을 고름
        public void ChooseNextNode(RequestMap.Node node)
        {
            if (!CanChooseNode(node)) return;

            _nextNode = node;
            _isNextRequested = true;
        }

        private IEnumerator RequestRoutine()
        {
            // 캐릭터의 Start(연습장 설정 적용)가 끝난 뒤 의뢰용 체력 방식으로 바꿈
            // (태그별로 기억되는 설정을 바꾸지 않도록 캐릭터에 바로 적용함)
            yield return null;
            if (_playerHealth != null) _playerHealth.ApplySetting(CharacterHealth.HealthMode.Normal, 100f);
            _remainingLives = _playerLives;
            ShowLives();

            bool isMainRequest = RequestSession.HasRequest && RequestSession.IsMainRequest;
            if (isMainRequest) _nextNode = _map.NodeRows[0][0];
            else yield return ChooseNodeRoutine("의뢰 시작\n\n맵에서 첫 칸을 고르세요", isMapOpened: true);
            _currentNode = _nextNode;

            while (true)
            {
                _visitedNodes.Add(_currentNode);
                int stageIndex = _currentNode.RowIndex;
                _currentStageNumber = stageIndex + 1;
                SetPeaceful(false);
                List<EnemyRank> enemyRanks = RequestStagePlan.BuildEnemies(_currentNode.StageType, isMainRequest);
                if (enemyRanks.Count == 0) ShowEnemies(defeatedCount: 0, totalCount: 0);

                for (int enemyIndex = 0; enemyIndex < enemyRanks.Count; enemyIndex++)
                {
                    EnemyRank rank = enemyRanks[enemyIndex];
                    ShowEnemies(defeatedCount: enemyIndex, totalCount: enemyRanks.Count);

                    GameObject enemy = SpawnEnemy(rank);
                    CharacterHealth enemyHealth = enemy != null ? enemy.GetComponent<CharacterHealth>() : null;

                    // 더미의 Start(연습장 설정 적용)가 끝난 뒤 등급별 최대 체력으로 바꿈
                    yield return null;
                    if (enemyHealth != null) enemyHealth.SetMaxHealth(GetMaxHealth(rank), CharacterHealth.HealthMode.Normal);

                    while (enemyHealth != null && enemyHealth.CurrentHealth > 0)
                    {
                        if (IsPlayerDown())
                        {
                            _remainingLives--;
                            ShowLives();
                            // 목숨을 모두 잃으면 내면과의 대결 (아직 없어서 의뢰 실패로 처리)
                            if (_remainingLives <= 0)
                            {
                                yield return FinishRoutine(isSucceeded: false, stageNumber: stageIndex + 1);
                                yield break;
                            }
                            _playerHealth.ResetHealth();
                        }
                        yield return null;
                    }

                    ShowEnemies(defeatedCount: enemyIndex + 1, totalCount: enemyRanks.Count);
                    yield return new WaitForSeconds(_nextEnemyDelay);
                    if (enemy != null)
                    {
                        enemy.tag = "Untagged";
                        Destroy(enemy);
                    }
                }

                if (_currentNode.NextNodes.Count == 0) break;

                string maintenanceMessage = _currentNode.StageType == StageType.Supply
                    ? "보급\n\n임시 상점 준비 중"
                    : "정비구역\n\n냉각수 빠르게 회복 중";
                yield return ChooseNodeRoutine(maintenanceMessage, isMapOpened: false);
                _currentNode = _nextNode;
            }

            yield return FinishRoutine(isSucceeded: true, stageNumber: _map.NodeRows.Count);
        }

        // 정비구역: 맵에서 다음 칸을 고를 때까지 비전투 상태 (ESC 메뉴는 여기서만 열림)
        private IEnumerator ChooseNodeRoutine(string message, bool isMapOpened)
        {
            SetPeaceful(true);
            _isNextRequested = false;
            _isMaintenance = true;
            SetCanOpenMenu(true);

            if (_maintenanceText != null) _maintenanceText.text = message;
            if (_maintenancePanel != null) _maintenancePanel.SetActive(true);

            if (isMapOpened) RequestNextStage();
            while (!_isNextRequested) yield return null;

            _isMaintenance = false;
            SetCanOpenMenu(false);
            if (_maintenancePanel != null) _maintenancePanel.SetActive(false);
        }

        private IEnumerator FinishRoutine(bool isSucceeded, int stageNumber)
        {
            _isFinished = true;
            _isMaintenance = false;
            SetCanOpenMenu(false);
            if (_maintenancePanel != null) _maintenancePanel.SetActive(false);

            if (_resultText != null)
            {
                _resultText.text = isSucceeded ? "의뢰 성공" : $"의뢰 실패\n<size=50%>{stageNumber}번째 스테이지</size>";
                _resultText.gameObject.SetActive(true);
            }

            RequestSession.Finish(isSucceeded, stageNumber);
            yield return new WaitForSecondsRealtime(_resultTime);

            Time.timeScale = 1f;
            LoadingScene.LoadScene(RS_hubSceneName);
        }

        /// <summary>등급에 맞는 색의 더미를 플레이어 옆에 만듦 (체력은 다음 프레임에 SetMaxHealth로 정함)</summary>
        public GameObject SpawnEnemy(EnemyRank rank)
        {
            if (RS_enemyPrefab == null)
            {
                Debug.LogWarning("[RequestStage] 적 프리팹이 비어 있습니다.", this);
                return null;
            }

            // 플레이어 기준으로 공간이 더 넓은 쪽에 나타남
            float playerX = _playerHealth != null ? _playerHealth.transform.position.x : 0f;
            float side = playerX <= 0f ? 1f : -1f;
            Vector3 position = RS_enemyPrefab.transform.position;
            position.x = Mathf.Clamp(playerX + side * _spawnDistance, -_spawnHalfWidth, _spawnHalfWidth);

            GameObject enemy = Instantiate(RS_enemyPrefab, position, RS_enemyPrefab.transform.rotation);
            enemy.tag = RS_enemyTag;

            RankLook look = GetLook(rank);
            enemy.name = $"{GetEnemyName(rank)} (더미)";
            if (enemy.TryGetComponent(out SpriteRenderer spriteRenderer)) spriteRenderer.color = look.TintColor;

            CharStageBoundary.SyncAfterTeleport();
            return enemy;
        }

        public int GetMaxHealth(EnemyRank rank)
        {
            return GetLook(rank).RS_MaxHealth;
        }

        private bool IsPlayerDown()
        {
            return _playerHealth != null && _playerHealth.CurrentHealth <= 0;
        }

        // 옵션을 여는 키(ESC·Start) 입력을 받을지
        private void SetCanOpenMenu(bool canOpen)
        {
            if (RS_inputReader != null) RS_inputReader.canOpenUI = canOpen;
        }

        private void SetPeaceful(bool isPeaceful)
        {
            if (_playerGauge != null) _playerGauge.IsPeaceful = isPeaceful;
        }

        private void ShowEnemies(int defeatedCount, int totalCount)
        {
            if (_enemyLifeIcons != null) _enemyLifeIcons.SetCount(total: totalCount, remaining: totalCount - defeatedCount);
        }

        private void ShowLives()
        {
            if (_playerLifeIcons != null) _playerLifeIcons.SetCount(total: _playerLives, remaining: Mathf.Max(0, _remainingLives));
        }

        private RankLook GetLook(EnemyRank rank)
        {
            int index = (int)rank;
            return _rankLooks != null && index < _rankLooks.Length ? _rankLooks[index] : new RankLook();
        }

        private string GetEnemyName(EnemyRank rank)
        {
            return RequestSession.GetEnemyName((int)rank, GetLook(rank).RankName);
        }
    }
}
