namespace Game.Common
{
    // 난이도 (적 CPU의 행동에만 영향을 줌. 적 AI가 생기면 사용)
    public enum GameDifficulty
    {
        Easy,   // 쉬움
        Normal, // 보통
        Hard    // 어려움
    }

    // 지금 플레이 중인 게임의 정보 (새로운 게임에서 정하고, 씬이 바뀌어도 이어짐)
    // - 난이도: 새로운 게임에서 한 번 고르면 바꿀 수 없음
    // - 튜토리얼: 새로운 게임을 시작하면 의뢰 씬이 튜토리얼 전투로 열리고, 끝나면 거점으로 감
    // 저장 기능이 없어서 게임을 끄면 사라짐 (불러오기는 항상 꺼져 있음)
    public static class GameSession
    {
        public static GameDifficulty Difficulty { get; private set; } = GameDifficulty.Normal;

        /// <summary>새로운 게임을 시작하고 아직 튜토리얼 전투를 끝내지 않았는지</summary>
        public static bool IsTutorialPending { get; private set; }

        /// <summary>불러올 저장 데이터가 있는지 (저장 기능이 생기기 전까지 항상 false)</summary>
        public static bool HasSaveData => false;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Difficulty = GameDifficulty.Normal;
            IsTutorialPending = false;
        }

        public static void StartNewGame(GameDifficulty difficulty, PlayerStartData startData)
        {
            Difficulty = difficulty;
            IsTutorialPending = true;
            PlayerProgress.StartNewGame(startData);
        }

        public static void FinishTutorial()
        {
            IsTutorialPending = false;
        }

        public static string GetDifficultyName(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Easy: return "쉬움";
                case GameDifficulty.Hard: return "어려움";
                default: return "보통";
            }
        }
    }
}
