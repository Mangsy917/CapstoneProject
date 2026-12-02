using Game.Common;
using UnityEngine;

namespace Game.UI.Setting
{
    // 옵션의 게임 설정 페이지에 붙여서 사용 (OptionPage와 같은 오브젝트)
    // 줄의 스테퍼를 GameSettings 값에 연결함. 값을 바꾸면 바로 적용됨
    // - 화면 흔들림: OFF, ON 스테퍼 (ON이 1번). 끄면 맞았을 때 카메라가 흔들리지 않음
    // - 레벨 (프로토타입 전용): 1~30 스테퍼. 바꾸면 거점·연습장·의뢰가 같이 쓰는 레벨(PlayerProgress)이 바로 바뀜
    //   확인용 기능이라 기획서에는 없고, 정식 게임에서는 이 줄을 지움. 기본값으로 되돌리기에는 포함하지 않음
    // - 기본값으로 되돌리기: 모든 값을 처음 값으로 (ResetToDefault)
    public class GameSettingPage : MonoBehaviour
    {
        [SerializeField] private SettingStepper _screenShakeStepper;

        [Header("프로토타입 전용")]
        [Tooltip("레벨을 바로 바꾸는 줄 (정식 게임에서는 지움)")]
        [SerializeField] private SettingStepper _levelStepper;
        [Tooltip("거점을 거치지 않고 옵션을 열었을 때 쓸 처음 값 (타이틀 등)")]
        [SerializeField] private PlayerStartData GSP_startData;
        [Min(1)]
        [SerializeField] private int _maxLevel = 30;

        // 스테퍼 선택지에서 ON이 몇 번째인지 (OFF, ON 순서면 1)
        private const int ScreenShakeOnIndex = 1;

        // 처음 열 때는 줄들의 Awake(처음 값 설정)가 끝난 뒤인 Start에서, 그 뒤로는 열 때마다 OnEnable에서 저장된 값을 보여줌
        private bool _isPageStarted;

        private void Awake()
        {
            if (_screenShakeStepper != null) _screenShakeStepper.onValueChanged.AddListener(index => GameSettings.IsScreenShakeOn = index == ScreenShakeOnIndex);
            // 선택지 번호 0이 레벨 1, 경험치는 새 레벨의 경험치통 안으로 맞춰짐
            if (_levelStepper != null) _levelStepper.onValueChanged.AddListener(index => PlayerProgress.SetLevel(index + 1, PlayerProgress.PP_Experience));
        }

        private void Start()
        {
            _isPageStarted = true;
            ShowSavedValues();
        }

        private void OnEnable()
        {
            if (_isPageStarted) ShowSavedValues();
        }

        // 기본값으로 되돌리기 줄의 OnClick에 연결
        public void ResetToDefault()
        {
            GameSettings.ResetToDefault();
            ShowSavedValues();
        }

        private void ShowSavedValues()
        {
            if (_screenShakeStepper != null)
            {
                _screenShakeStepper.SetOptions(_screenShakeStepper.options, GameSettings.IsScreenShakeOn ? ScreenShakeOnIndex : 0);
            }

            if (_levelStepper != null)
            {
                // 타이틀에서 먼저 열어도 이후 거점의 처음 값이 레벨을 덮어쓰지 않도록 여기서 준비함
                PlayerProgress.Prepare(GSP_startData);

                // 이미 최대 레벨을 넘었으면 그 레벨까지 선택지를 늘림
                int optionCount = Mathf.Max(_maxLevel, PlayerProgress.PP_Level);
                string[] levelOptions = new string[optionCount];
                for (int i = 0; i < optionCount; i++) levelOptions[i] = (i + 1).ToString();
                _levelStepper.SetOptions(levelOptions, PlayerProgress.PP_Level - 1);
            }
        }
    }
}
