using System.Collections.Generic;
using UnityEngine;

namespace Game.Field
{
    // 의뢰 하나의 갈림길 맵 (4. 콘텐츠 '갈림길 맵 (일반 의뢰)', 레퍼런스: 림버스 컴퍼니 거울 던전)
    // - 일반 의뢰: 전투 줄(의뢰 길이만큼) → 보급 줄(1칸) → 의뢰 타겟 줄(1칸)
    //   전투 줄마다 칸 1–3개. 첫 줄과 보급 바로 앞 줄은 항상 2–3개라 시작할 때와 보급 직전에 길이 갈림
    // - 칸은 위·가운데·아래 세 높이에 놓임: 1개면 가운데, 2개면 위와 아래, 3개면 모두
    // - 메인 의뢰: 일반 → 보스 (칸 1개씩, 갈림길 없음)
    // - 전투 칸은 일반 : 랜덤 : 중간보스 = 4 : 1 : 1. 랜덤 칸은 아직 없어서 그 자리는 일반 칸으로 만듦
    //   중간보스 칸은 첫 줄에 나오지 않고 한 줄에 1개까지
    // - 이웃한 두 줄은 높이 차이가 1 이하인 칸끼리 이어서 선이 엇갈리지 않고, 모든 칸에 들어오고 나가는 길이 있음
    public class RequestMap
    {
        public class Node
        {
            public Node(int rowIndex, int laneIndex, StageType stageType)
            {
                RowIndex = rowIndex;
                LaneIndex = laneIndex;
                StageType = stageType;
            }

            public int RowIndex { get; }
            /// <summary>칸의 높이 (0: 위, 1: 가운데, 2: 아래)</summary>
            public int LaneIndex { get; }
            public StageType StageType { get; }
            public List<Node> NextNodes { get; } = new List<Node>();
        }

        public const int LaneCount = 3;
        private const int ForkMinNodeCount = 2;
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
            for (int rowIndex = 0; rowIndex < map.BattleRowCount; rowIndex++)
            {
                bool isFirst = rowIndex == 0;
                bool isBeforeSupply = rowIndex == map.BattleRowCount - 1;
                map.AddRow(PickBattleTypes(isFirst, hasFork: isFirst || isBeforeSupply));
            }
            map.AddRow(StageType.Supply);
            map.AddRow(StageType.Target);
            return map;
        }

        private static StageType[] PickBattleTypes(bool isFirst, bool hasFork)
        {
            var stageTypes = new StageType[Random.Range(hasFork ? ForkMinNodeCount : 1, LaneCount + 1)];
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
            for (int nodeIndex = 0; nodeIndex < stageTypes.Length; nodeIndex++)
            {
                // 1개: 가운데 / 2개: 위, 아래 / 3개: 위, 가운데, 아래
                int laneIndex = stageTypes.Length == 1 ? 1 : nodeIndex * (LaneCount - 1) / (stageTypes.Length - 1);
                nodes.Add(new Node(NodeRows.Count, laneIndex, stageTypes[nodeIndex]));
            }

            if (NodeRows.Count > 0) Connect(NodeRows[NodeRows.Count - 1], nodes);
            NodeRows.Add(nodes);
        }

        // 같은 높이의 칸끼리 잇고, 한 높이 차이 나는 칸은 대각선으로 이음 (두 높이 이상 차이 나면 잇지 않음)
        // 엇갈리는 두 대각선을 모두 그을 수 있는 자리(3칸 → 3칸)에서는 없음 / 내려감 / 올라감 중 하나만 무작위로 고름
        private static void Connect(List<Node> fromNodes, List<Node> toNodes)
        {
            for (int lane = 0; lane < LaneCount; lane++)
            {
                AddPath(FindNode(fromNodes, lane), FindNode(toNodes, lane));
                if (lane == LaneCount - 1) break;

                Node upperFrom = FindNode(fromNodes, lane);
                Node lowerFrom = FindNode(fromNodes, lane + 1);
                Node upperTo = FindNode(toNodes, lane);
                Node lowerTo = FindNode(toNodes, lane + 1);
                bool canCross = upperFrom != null && lowerFrom != null && upperTo != null && lowerTo != null;

                // 0: 없음, 1: 내려가는 길, 2: 올라가는 길
                int diagonal = canCross ? Random.Range(0, 3) : -1;
                if (!canCross || diagonal == 1) AddPath(upperFrom, lowerTo);
                if (!canCross || diagonal == 2) AddPath(lowerFrom, upperTo);
            }
        }

        private static void AddPath(Node from, Node to)
        {
            if (from != null && to != null) from.NextNodes.Add(to);
        }

        private static Node FindNode(List<Node> nodes, int laneIndex)
        {
            return nodes.Find(node => node.LaneIndex == laneIndex);
        }
    }
}
