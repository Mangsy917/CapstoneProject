using System.Collections.Generic;
using UnityEngine;

namespace Game.Field
{
    public enum StageType
    {
        Normal,  // 일반 스테이지
        MidBoss, // 중간보스 스테이지
        Boss     // 보스 스테이지 (메인 의뢰 전용)
    }

    public enum EnemyRank
    {
        Grunt,    // 기본 몹
        MidBoss,  // 중간보스
        FinalBoss // 최종보스
    }

    // 의뢰 하나의 스테이지 순서와 스테이지마다 나오는 적을 정함 (4. 콘텐츠 '스테이지 테마')
    // - 일반 의뢰: 일반 스테이지들 → 마지막은 항상 중간보스 스테이지
    //   중간(5)·긴(7) 의뢰는 앞의 스테이지 중 무작위 위치에 중간보스 스테이지가 1개 더 나옴
    // - 메인 의뢰: 일반 스테이지 → 보스 스테이지 (2스테이지 고정)
    // - 일반 스테이지: 기본 몹 3명
    // - 중간보스 스테이지: 기본 몹 2명 + 중간보스 1명, 또는 기본 몹 5명 (둘 중 무작위)
    // - 보스 스테이지: 최종보스 1명 단독
    public static class RequestStagePlan
    {
        private const int NormalGruntCount = 3;
        private const int MidBossGruntCount = 2;
        private const int GruntOnlyCount = 5;
        private const int ExtraMidBossMinStageCount = 5;

        public static List<StageType> BuildStages(bool isMainRequest, int stageCount)
        {
            var stages = new List<StageType>();

            if (isMainRequest)
            {
                stages.Add(StageType.Normal);
                stages.Add(StageType.Boss);
                return stages;
            }

            stageCount = Mathf.Max(1, stageCount);
            for (int i = 0; i < stageCount - 1; i++) stages.Add(StageType.Normal);
            stages.Add(StageType.MidBoss);

            if (stageCount >= ExtraMidBossMinStageCount)
            {
                stages[Random.Range(0, stageCount - 1)] = StageType.MidBoss;
            }

            return stages;
        }

        // 나오는 순서대로 (중간보스는 기본 몹 뒤에 나옴)
        public static List<EnemyRank> BuildEnemies(StageType stageType)
        {
            var enemies = new List<EnemyRank>();

            switch (stageType)
            {
                case StageType.Boss:
                    enemies.Add(EnemyRank.FinalBoss);
                    break;

                case StageType.MidBoss:
                    bool hasMidBoss = Random.value < 0.5f;
                    int gruntCount = hasMidBoss ? MidBossGruntCount : GruntOnlyCount;
                    for (int i = 0; i < gruntCount; i++) enemies.Add(EnemyRank.Grunt);
                    if (hasMidBoss) enemies.Add(EnemyRank.MidBoss);
                    break;

                default:
                    for (int i = 0; i < NormalGruntCount; i++) enemies.Add(EnemyRank.Grunt);
                    break;
            }

            return enemies;
        }

        public static string GetStageName(StageType stageType)
        {
            switch (stageType)
            {
                case StageType.MidBoss: return "중간보스";
                case StageType.Boss: return "보스";
                default: return "일반";
            }
        }
    }
}
