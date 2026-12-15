using Game.Common;
using UnityEngine;

namespace Game.Character
{
    // 플레이어 레벨로 받은 스탯을 HP·냉각수·오버클럭 최대치에 넣음 (Player에 붙여서 사용, 3-1. 레벨 시스템)
    // - 스탯은 1레벨에 1개, 레벨업마다 1개 (30레벨까지 30개), 항목마다 최대 10개
    // - 의수 스탯 투자 화면(튜닝)이 생기기 전까지 HP → 냉각수 → 오버클럭 순서로 하나씩 고르게 나눔
    public class PlayerLevelStats : MonoBehaviour
    {
        private const int MaxStatCount = 30;
        private const int StatKindCount = 3;
        private const int HealthPerStat = 300;

        private CharacterHealth PLS_health;
        private CharacterGauge PLS_gauge;
        private int _baseHealth;

        void Awake()
        {
            PLS_health = GetComponent<CharacterHealth>();
            PLS_gauge = GetComponent<CharacterGauge>();
            _baseHealth = PLS_health.MaxHealth;
        }

        // 처음 레벨은 다른 스크립트의 OnEnable(LevelDisplay)에서 정해지므로 Start에서 적용
        void Start()
        {
            PlayerProgress.ProgressChanged += ApplyStats;
            ApplyStats();
        }

        void OnDestroy()
        {
            PlayerProgress.ProgressChanged -= ApplyStats;
        }

        private void ApplyStats()
        {
            PLS_health.ChangeMaxHealth(_baseHealth + GetStatCount(statIndex: 0) * HealthPerStat);
            PLS_gauge.SetStatCounts(coolantCount: GetStatCount(statIndex: 1), overclockCount: GetStatCount(statIndex: 2));
        }

        private static int GetStatCount(int statIndex)
        {
            int totalCount = Mathf.Min(PlayerProgress.PP_Level, MaxStatCount);
            return (totalCount + StatKindCount - 1 - statIndex) / StatKindCount;
        }
    }
}
