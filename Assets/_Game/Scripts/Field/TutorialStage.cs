using System.Collections;
using Game.Character;
using Game.Common;
using TMPro;
using UnityEngine;

namespace Game.Field
{
    // 새로운 게임을 시작한 직후의 튜토리얼 전투 (의뢰 씬의 GameManager에 RequestStage와 같이 붙여서 사용)
    // RequestStage가 GameSession.IsTutorialPending일 때 의뢰 대신 Begin을 부름
    // - 단계별 과제: 이동 → 가드 → 기본기 → 필살기 → 게이지(OD) → 마지막 전투
    //   과제 동안 상대(기본 몹 더미)는 체력이 자동으로 회복되어 쓰러지지 않음
    // - 마지막 전투: 상대 체력이 줄어드는 일반 방식으로 바꾸고, 쓰러뜨리면 튜토리얼 완료
    // - 끝나거나 일시정지 창에서 건너뛰면 거점으로 감
    public class TutorialStage : MonoBehaviour
    {
        [Header("화면")]
        [Tooltip("튜토리얼 안내 창 (평소에는 꺼둠)")]
        [SerializeField] private GameObject _guidePanel;
        [Tooltip("단계 이름 (예: 튜토리얼 3 / 6 · 기본기)")]
        [SerializeField] private TMP_Text _stepTitleText;
        [Tooltip("할 일 설명")]
        [SerializeField] private TMP_Text _stepGuideText;
        [Tooltip("과제 진행 (예: ■ L 맞히기)")]
        [SerializeField] private TMP_Text _stepProgressText;
        [Tooltip("가운데에 크게 띄울 글 (RequestStage의 결과 글과 같은 것)")]
        [SerializeField] private TMP_Text TS_resultText;

        [Header("일시정지 창의 '탈출'을 '건너뛰기'로 바꿀 글자")]
        [SerializeField] private TMP_Text _giveUpButtonText;
        [SerializeField] private TMP_Text _giveUpMessageText;

        [Header("진행")]
        [Tooltip("과제를 마친 뒤 다음 단계로 넘어갈 때까지의 시간(초)")]
        [SerializeField] private float _stepClearTime = 1f;
        [Tooltip("이동 과제: 왼쪽, 오른쪽으로 각각 걸어야 하는 프레임 수")]
        [SerializeField] private int _walkFrames = 30;
        [Tooltip("가드 과제: 서서 가드, 앉아 가드를 각각 유지해야 하는 프레임 수")]
        [SerializeField] private int _guardFrames = 30;
        [Tooltip("끝난 글을 보여 주는 시간(초, 실제 시간)")]
        [SerializeField] private float _finishTime = 2.5f;
        [SerializeField] private string TS_hubSceneName = "Hub";

        private const int StepCount = 6;

        private RequestStage _requestStage;
        private CharacterHealth TS_playerHealth;
        private CharacterGauge TS_playerGauge;
        private CharacterMove _playerMove;
        private CharacterCommand _playerCommand;
        private InputReader TS_inputReader;
        private GameObject _dummy;
        private CharacterHealth _dummyHealth;

        // 마지막으로 나간 기술 (맞았을 때 어떤 기술이었는지 확인)
        private CharacterCommand.CommandData _lastCommand;
        private CharacterCommand.AttackButtonType _lastButton;

        // 이번 단계에서 상대에게 맞힌 기술
        private bool _hasHitLight;
        private bool _hasHitHeavy;
        private bool _hasHitSpecial;
        private bool _hasHitOverdrive;

        public bool TS_IsRunning { get; private set; }

        public void Begin(RequestStage requestStage, CharacterHealth playerHealth, CharacterGauge playerGauge)
        {
            _requestStage = requestStage;
            TS_playerHealth = playerHealth;
            TS_playerGauge = playerGauge;
            if (playerHealth != null)
            {
                _playerMove = playerHealth.GetComponent<CharacterMove>();
                _playerCommand = playerHealth.GetComponent<CharacterCommand>();
            }
            TS_inputReader = FindAnyObjectByType<InputReader>(FindObjectsInactive.Include);

            if (_playerCommand != null) _playerCommand.OnCommandTriggered += RememberCommand;
            CharacterHitReaction.TargetHit += CheckHit;

            if (_giveUpButtonText != null) _giveUpButtonText.text = "튜토리얼 건너뛰기";
            if (_giveUpMessageText != null) _giveUpMessageText.text = "튜토리얼을 건너뛰시겠습니까?\n<size=70%>바로 거점으로 이동합니다</size>";

            TS_IsRunning = true;
            StartCoroutine(TutorialRoutine());
        }

        // 일시정지 창 > 튜토리얼 건너뛰기 > 예
        public void Skip()
        {
            if (!TS_IsRunning) return;

            StopAllCoroutines();
            StartCoroutine(FinishRoutine("튜토리얼을 건너뜁니다"));
        }

        void OnDestroy()
        {
            if (_playerCommand != null) _playerCommand.OnCommandTriggered -= RememberCommand;
            CharacterHitReaction.TargetHit -= CheckHit;
        }

        private IEnumerator TutorialRoutine()
        {
            if (_guidePanel != null) _guidePanel.SetActive(true);

            // 캐릭터와 더미의 Start(연습장 설정 적용)가 끝난 뒤 튜토리얼용 체력으로 바꿈
            _dummy = _requestStage.SpawnEnemy(EnemyRank.Grunt);
            _dummyHealth = _dummy != null ? _dummy.GetComponent<CharacterHealth>() : null;
            yield return null;
            if (TS_playerHealth != null) TS_playerHealth.ApplySetting(CharacterHealth.HealthMode.Normal, 100f);
            if (_dummyHealth != null) _dummyHealth.SetMaxHealth(_requestStage.GetMaxHealth(EnemyRank.Grunt), CharacterHealth.HealthMode.AutoRecover);

            yield return MoveStep();
            yield return GuardStep();
            yield return NormalAttackStep();
            yield return SpecialStep();
            yield return OverdriveStep();
            yield return FinalBattleStep();

            yield return FinishRoutine("튜토리얼 완료");
        }

        // 1. 이동: 왼쪽, 오른쪽으로 걷기
        private IEnumerator MoveStep()
        {
            ShowStep(1, "이동", "A / D (레버 왼쪽 / 오른쪽)로 왼쪽과 오른쪽으로 걸어 보세요.\n상대 쪽을 두 번 누르면 달리고, 반대쪽을 두 번 누르면 뒤로 물러납니다.");

            int leftFrames = 0;
            int rightFrames = 0;
            while (leftFrames < _walkFrames || rightFrames < _walkFrames)
            {
                int direction = TS_inputReader != null ? TS_inputReader.Direction : 5;
                if (direction == 4) leftFrames++;
                if (direction == 6) rightFrames++;
                ShowProgress($"{Check(leftFrames >= _walkFrames)} 왼쪽   {Check(rightFrames >= _walkFrames)} 오른쪽");
                yield return null;
            }

            yield return ClearStep();
        }

        // 2. 가드: 서서 가드, 앉아 가드
        private IEnumerator GuardStep()
        {
            ShowStep(2, "가드", "상대 반대쪽을 누르고 있으면 서서 가드,\n반대쪽 아래 대각선을 누르고 있으면 앉아 가드합니다.\n가드는 냉각수가 남아 있는 동안 공격을 막아 줍니다.");

            int standFrames = 0;
            int crouchFrames = 0;
            while (standFrames < _guardFrames || crouchFrames < _guardFrames)
            {
                if (_playerMove != null && _playerMove.IsGuarding)
                {
                    if (_playerMove.IsCrouching) crouchFrames++;
                    else standFrames++;
                }
                ShowProgress($"{Check(standFrames >= _guardFrames)} 서서 가드   {Check(crouchFrames >= _guardFrames)} 앉아 가드");
                yield return null;
            }

            yield return ClearStep();
        }

        // 3. 기본기: L, H를 맞히기
        private IEnumerator NormalAttackStep()
        {
            ShowStep(3, "기본기", "L (U)은 빠르고 약한 공격, H (I)는 느리고 강한 공격입니다.\n두 기술을 상대에게 맞혀 보세요.\n아래나 점프와 함께 누르면 다른 기본기가 나갑니다.");
            ResetHits();

            while (!_hasHitLight || !_hasHitHeavy)
            {
                ShowProgress($"{Check(_hasHitLight)} L 맞히기   {Check(_hasHitHeavy)} H 맞히기");
                yield return null;
            }

            yield return ClearStep();
        }

        // 4. 필살기: 커맨드 + D를 맞히기
        private IEnumerator SpecialStep()
        {
            ShowStep(4, "필살기", "커맨드와 D (J)를 함께 입력하면 필살기가 나갑니다.\n예) 아래, 앞 아래, 앞 순서로 누른 뒤 D (236D)\nD 기술은 냉각수를 소모하며, 냉각수가 바닥나면 과부하에 걸립니다.");
            ResetHits();

            while (!_hasHitSpecial)
            {
                ShowProgress($"{Check(_hasHitSpecial)} 커맨드 + D 필살기 맞히기");
                yield return null;
            }

            yield return ClearStep();
        }

        // 5. 게이지: OD 기술을 맞히기 (오버클럭을 채워 줌)
        private IEnumerator OverdriveStep()
        {
            ShowStep(5, "오버클럭", "OD (K) 기술은 오버클럭 게이지를 소모하는 강화 기술입니다.\n오버클럭은 공격을 맞히면 차오릅니다. 지금은 가득 채워 두었습니다.\n커맨드와 OD를 함께 입력해 맞혀 보세요.");
            ResetHits();
            if (TS_playerGauge != null) TS_playerGauge.FillOverclock();

            while (!_hasHitOverdrive)
            {
                ShowProgress($"{Check(_hasHitOverdrive)} OD 기술 맞히기");
                yield return null;
            }

            yield return ClearStep();
        }

        // 6. 마지막 전투: 상대를 쓰러뜨리기
        private IEnumerator FinalBattleStep()
        {
            ShowStep(6, "실전", "배운 기술로 상대를 쓰러뜨리세요.\n의뢰에서는 적이 한 명씩 나오며, 모두 쓰러뜨리면 스테이지 클리어입니다.");
            if (_dummyHealth != null) _dummyHealth.SetMaxHealth(_requestStage.GetMaxHealth(EnemyRank.Grunt), CharacterHealth.HealthMode.Normal);

            while (_dummyHealth != null && _dummyHealth.CurrentHealth > 0)
            {
                ShowProgress($"상대 체력 {_dummyHealth.CurrentHealth:N0} / {_dummyHealth.MaxHealth:N0}");
                yield return null;
            }

            ShowProgress($"{Check(true)} 상대 쓰러뜨리기");
            yield return new WaitForSeconds(_stepClearTime);
        }

        private IEnumerator ClearStep()
        {
            if (_stepTitleText != null) _stepTitleText.text += "  <color=#2FF2D9>완료!</color>";
            yield return new WaitForSeconds(_stepClearTime);
        }

        private IEnumerator FinishRoutine(string message)
        {
            if (_guidePanel != null) _guidePanel.SetActive(false);
            if (TS_resultText != null)
            {
                TS_resultText.text = message;
                TS_resultText.gameObject.SetActive(true);
            }

            GameSession.FinishTutorial();
            yield return new WaitForSecondsRealtime(_finishTime);

            TS_IsRunning = false;
            Time.timeScale = 1f;
            LoadingScene.LoadScene(TS_hubSceneName);
        }

        private void RememberCommand(CharacterCommand.CommandData command, CharacterCommand.AttackButtonType button)
        {
            _lastCommand = command;
            _lastButton = button;
        }

        // 상대가 맞았을 때 마지막으로 나간 기술로 과제를 확인함
        private void CheckHit(GameObject target, HitType hitType, bool isKnockOut)
        {
            if (target == null || target != _dummy || _lastCommand == null) return;

            bool hasCommand = _lastCommand.directionSequence != null && _lastCommand.directionSequence.Length > 1;
            switch (_lastButton)
            {
                case CharacterCommand.AttackButtonType.L: _hasHitLight = true; break;
                case CharacterCommand.AttackButtonType.H: _hasHitHeavy = true; break;
                case CharacterCommand.AttackButtonType.D: if (hasCommand) _hasHitSpecial = true; break;
                case CharacterCommand.AttackButtonType.OD: _hasHitOverdrive = true; break;
            }
        }

        private void ResetHits()
        {
            _hasHitLight = false;
            _hasHitHeavy = false;
            _hasHitSpecial = false;
            _hasHitOverdrive = false;
        }

        private void ShowStep(int stepNumber, string stepName, string guide)
        {
            if (_stepTitleText != null) _stepTitleText.text = $"튜토리얼 {stepNumber} / {StepCount} · {stepName}";
            if (_stepGuideText != null) _stepGuideText.text = guide;
            ShowProgress("");
        }

        private void ShowProgress(string progress)
        {
            if (_stepProgressText != null) _stepProgressText.text = progress;
        }

        private static string Check(bool isDone)
        {
            return isDone ? "<color=#2FF2D9>■</color>" : "□";
        }
    }
}
