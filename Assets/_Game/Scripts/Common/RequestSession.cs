namespace Game.Common
{
    // 거점에서 고른 의뢰와 그 결과를 씬 사이에 넘겨줌
    // - 거점(의뢰 보드)에서 출발할 때 Begin으로 의뢰 내용을 넣고, 의뢰 씬(RequestStage)이 읽음
    // - 의뢰 씬이 끝날 때 Finish로 결과를 넣고, 거점(의뢰 보드)이 TakeResult로 한 번만 꺼내 씀
    // 저장 기능이 없어서 게임을 끄면 사라짐
    public static class RequestSession
    {
        // 의뢰 보드의 몇 번째 의뢰인지 (메인 의뢰는 -1)
        public static int NoteIndex { get; private set; } = -1;
        public static bool IsMainRequest { get; private set; }
        public static string RS_FactionName { get; private set; } = "";
        public static string RS_PlaceName { get; private set; } = "";
        public static int RS_PlaceIndex { get; private set; } = -1;
        public static int LengthIndex { get; private set; }
        public static int StageCount { get; private set; }

        // 기본 몹, 중간보스, 최종보스 이름 (EnemyRank 순서)
        public static string[] EnemyNames { get; private set; } = new string[0];

        public static bool HasRequest { get; private set; }

        // 결과
        public static bool HasResult { get; private set; }
        public static bool IsSucceeded { get; private set; }
        public static int FailedStageNumber { get; private set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            HasRequest = false;
            HasResult = false;
            NoteIndex = -1;
        }

        public static void Begin(int noteIndex, bool isMainRequest, string factionName, string placeName, int placeIndex, int lengthIndex, int stageCount, string[] enemyNames)
        {
            NoteIndex = noteIndex;
            IsMainRequest = isMainRequest;
            RS_FactionName = factionName ?? "";
            RS_PlaceName = placeName ?? "";
            RS_PlaceIndex = placeIndex;
            LengthIndex = lengthIndex;
            StageCount = stageCount;
            EnemyNames = enemyNames ?? new string[0];

            HasRequest = true;
            HasResult = false;
        }

        /// <summary>failedStageNumber: 실패한 스테이지 번호 (1부터, 성공이면 0)</summary>
        public static void Finish(bool isSucceeded, int failedStageNumber)
        {
            HasRequest = false;
            HasResult = true;
            IsSucceeded = isSucceeded;
            FailedStageNumber = isSucceeded ? 0 : failedStageNumber;
        }

        /// <summary>결과가 있으면 true를 돌려주고 결과를 비움 (거점에서 한 번만 처리)</summary>
        public static bool TakeResult()
        {
            if (!HasResult) return false;
            HasResult = false;
            return true;
        }

        public static string GetEnemyName(int rankIndex, string fallback)
        {
            return rankIndex >= 0 && rankIndex < EnemyNames.Length && !string.IsNullOrEmpty(EnemyNames[rankIndex])
                ? EnemyNames[rankIndex]
                : fallback;
        }
    }
}
