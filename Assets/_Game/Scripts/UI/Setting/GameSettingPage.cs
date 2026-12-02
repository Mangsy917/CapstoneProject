using Game.Common;
using UnityEngine;

namespace Game.UI.Setting
{
    // 옵션의 게임 설정 페이지에 붙여서 사용 (OptionPage와 같은 오브젝트)
    // - 레벨 (프로토타입 전용): 1~30 스테퍼. 바꾸면 거점·연습장·의뢰가 같이 쓰는 레벨(PlayerProgress)이 바로 바뀜
    //   확인용 기능이라 기획서에는 없고, 정식 게임에서는 이 줄을 지움
    // (화면 흔들림은 기획서(3-7)대로 게임에서 뺐으므로 설정 줄도 없음)
    public class GameSettingPage : MonoBehaviour
    {
        [Header("프로토타입 전용")]
        [Tooltip("레벨을 바로 바꾸는 줄 (정식 게임에서는 지움)")]
        [SerializeField] private SettingStepper _levelStepper;
        [Tooltip("거점을 거치지 않고 옵션을 열었을 때 쓸 처음 값 (타이틀 등)")]
        [SerializeField] private PlayerStartData GSP_startData;
        [Min(1)]
        [SerializeField] private int _maxLevel = 30;

        // 처음 열 때는 줄들의 Awake(처음 값 설정)가 끝난 뒤인 Start에서, 그 뒤로는 열 때마다 OnEnable에서 지금 값을 보여줌
        private bool _isPageStarted;

        private void Awake()
        {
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

        private void ShowSavedValues()
        {
            if (_levelStepper == null) return;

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
