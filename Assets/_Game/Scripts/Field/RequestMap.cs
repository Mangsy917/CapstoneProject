using System.Collections.Generic;
using UnityEngine;

namespace Game.Field
{
    // 의뢰 하나의 갈림길 맵 (4. 콘텐츠 '갈림길 맵 (일반 의뢰)', 레퍼런스: 림버스 컴퍼니 거울 던전)
    // - 일반 의뢰: 전투 줄(의뢰 길이만큼) → 보급 줄(1칸) → 의뢰 타겟 줄(1칸)
    //   전투 줄마다 칸 1–3개, 첫 줄은 2–3개라 시작부터 길을 고름
    // - 메인 의뢰: 일반 → 보스 (칸 1개씩, 갈림길 없음)
    // - 전투 칸은 일반 : 랜덤 : 중간보스 = 4 : 1 : 1. 랜덤 칸은 아직 없어서 그 자리는 일반 칸으로 만듦
    //   중간보스 칸은 첫 줄에 나오지 않고 한 줄에 1개까지
    // - 이웃한 두 줄은 위 칸부터 차례로 이어서 선이 엇갈리지 않고, 모든 칸에 들어오고 나가는 길이 있음
    public class RequestMap
    {
        public class Node
        {
            public Node(int rowIndex, StageType stageType)
            {
                RowIndex = rowIndex;
                StageType = stageType;
            }

            public int RowIndex { get; }
            public StageType StageType { get; }
            public List<Node> NextNodes { get; } = new List<Node>();
        }

        private const int MaxNodeCount = 3;
        private const int FirstRowMinNodeCount = 2;
        private const float MidBossChance = 1f / 6f;

        public List<List<Node>> NodeRows { get; } = new List<List<Node>>();

        /// <summary>전투 스테이지 수 (보급과 의뢰 타겟은 세지 않음)</summary>
        public int BattleRowCount { get; private set; }

        public static RequestMap Build(bool isMainRequest, int stageCount)
        {
            var map = new RequestMap();

            if (isMainRequest)
            {
                map.BattleRowCount = 2;
                map.AddRow(StageType.Normal);
                map.AddRow(StageType.Boss);
                return map;
            }

            map.BattleRowCount = Mathf.Max(1, stageCount);
            for (int rowIndex = 0; rowIndex < map.BattleRowCount; rowIndex++) map.AddRow(PickBattleTypes(isFirst: rowIndex == 0));
            map.AddRow(StageType.Supply);
            map.AddRow(StageType.Target);
            return map;
        }

        private static StageType[] PickBattleTypes(bool isFirst)
        {
            var stageTypes = new StageType[Random.Range(isFirst ? FirstRowMinNodeCount : 1, MaxNodeCount + 1)];
            if (isFirst) return stageTypes;

            for (int nodeIndex = 0; nodeIndex < stageTypes.Length; nodeIndex++)
            {
                if (Random.value >= MidBossChance) continue;
                stageTypes[nodeIndex] = StageType.MidBoss;
                break;
            }
            return stageTypes;
        }

        private void AddRow(params StageType[] stageTypes)
        {
            var nodes = new List<Node>();
            foreach (StageType stageType in stageTypes) nodes.Add(new Node(NodeRows.Count, stageType));

            if (NodeRows.Count > 0) Connect(NodeRows[NodeRows.Count - 1], nodes);
            NodeRows.Add(nodes);
        }

        // 두 줄을 위 칸부터 같이 내려가며 이음: 매번 한쪽 또는 양쪽 줄에서 한 칸씩 내려감
        // 한 칸 높이보다 멀리 떨어진 칸끼리는 잇지 않음 (맵에서 줄은 세로 가운데로 맞춰짐)
        private static void Connect(List<Node> fromNodes, List<Node> toNodes)
        {
            int fromIndex = 0;
            int toIndex = 0;
            fromNodes[0].NextNodes.Add(toNodes[0]);

            while (fromIndex < fromNodes.Count - 1 || toIndex < toNodes.Count - 1)
            {
                bool canMoveFrom = fromIndex < fromNodes.Count - 1;
                bool canMoveTo = toIndex < toNodes.Count - 1;
                // 앞 줄 칸이 뒤 줄 칸보다 몇 칸 위에 있는지
                float heightGap = (fromNodes.Count - toNodes.Count) / 2f - fromIndex + toIndex;

                // 0: 앞 줄만, 1: 뒤 줄만, 2: 둘 다
                int step = canMoveFrom && canMoveTo ? Random.Range(0, 3) : (canMoveFrom ? 0 : 1);
                if (canMoveFrom && canMoveTo && (step == 0 && heightGap < 0f || step == 1 && heightGap > 0f)) step = 2;

                if (step != 1) fromIndex++;
                if (step != 0) toIndex++;
                fromNodes[fromIndex].NextNodes.Add(toNodes[toIndex]);
            }
        }
    }
}
