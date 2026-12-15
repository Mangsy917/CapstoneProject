using System.Collections.Generic;
using UnityEngine;

namespace Game.Field
{
    public enum StageType
    {
        Normal,  // 일반 칸
        MidBoss, // 중간보스 칸
        Boss,    // 보스 스테이지 (메인 의뢰 전용)
        Supply,  // 보급 칸 (비전투. 임시 상점은 아직 없음)
        Target   // 의뢰 타겟 칸
    }

    // 순서가 RequestStage의 등급별 모습, 세력의 적 이름 순서와 같음
    public enum EnemyRank
    {
        Grunt,     // 일반
        MidBoss,   // 엘리트
        FinalBoss, // 보스
        Named      // 네임드
    }

    // 칸마다 나오는 적을 정함 (4. 콘텐츠 '갈림길 맵 (일반 의뢰)', 칸 순서는 RequestMap)
    // - 일반 칸: 일반 2명 (메인 의뢰의 일반 스테이지는 3명)
    // - 중간보스 칸: 엘리트 1명, 또는 일반 4명 (둘 중 무작위)
    // - 보급 칸: 없음
    // - 의뢰 타겟 칸: 일반 1명 + 네임드 1명 (네임드가 마지막)
    // - 보스 스테이지: 보스 1명 단독
    public static class RequestStagePlan
    {
        private const int NormalGruntCount = 2;
        private const int MainNormalGruntCount = 3;
        private const int MidBossGruntCount = 4;

        // 나오는 순서대로
        public static List<EnemyRank> BuildEnemies(StageType stageType, bool isMainRequest)
        {
            var enemies = new List<EnemyRank>();

            switch (stageType)
            {
                case StageType.Supply:
                    break;

                case StageType.Boss:
                    enemies.Add(EnemyRank.FinalBoss);
                    break;

                case StageType.Target:
                    enemies.Add(EnemyRank.Grunt);
                    enemies.Add(EnemyRank.Named);
                    break;

                case StageType.MidBoss:
                    if (Random.value < 0.5f) enemies.Add(EnemyRank.MidBoss);
                    else AddGrunts(enemies, MidBossGruntCount);
                    break;

                default:
                    AddGrunts(enemies, isMainRequest ? MainNormalGruntCount : NormalGruntCount);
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
                case StageType.Supply: return "보급";
                case StageType.Target: return "의뢰 타겟";
                default: return "일반";
            }
        }

        private static void AddGrunts(List<EnemyRank> enemies, int count)
        {
            for (int i = 0; i < count; i++) enemies.Add(EnemyRank.Grunt);
        }
    }
}
