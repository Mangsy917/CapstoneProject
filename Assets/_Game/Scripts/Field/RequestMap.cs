using System.Collections.Generic;
using UnityEngine;

namespace Game.Field
{
    // 의뢰 하나의 갈림길 맵 (레퍼런스: 림버스 컴퍼니, 페글린. 5. UI/UX '정비구역 화면')
    // - 줄 하나 = 스테이지 하나 (의뢰 길이 그대로). 정비구역에서 지금 칸과 이어진 다음 줄의 칸 하나를 고름
    // - 첫 줄은 시작 칸 1개(일반), 마지막 줄은 중간보스 칸 1개 (메인 의뢰는 일반 → 보스)
    // - 가운데 줄은 칸 2–3개이고 칸마다 스테이지 종류만 다름
    //   중간(5)·긴(7) 의뢰는 가운데 줄 중 하나가 모두 중간보스 칸 (중간보스 1개 더, 피할 수 없음)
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

        private const int MinBranchCount = 2;
        private const int MaxBranchCount = 3;
        private const int ExtraMidBossMinStageCount = 5;

        public List<List<Node>> NodeRows { get; } = new List<List<Node>>();

        public Node StartNode => NodeRows[0][0];

        public static RequestMap Build(bool isMainRequest, int stageCount)
        {
            var map = new RequestMap();
            stageCount = isMainRequest ? 2 : Mathf.Max(1, stageCount);

            // 앞의 가운데 줄 중 하나 (첫 줄은 시작 칸이라 제외)
            int extraMidBossRow = !isMainRequest && stageCount >= ExtraMidBossMinStageCount ? Random.Range(1, stageCount - 1) : -1;

            for (int rowIndex = 0; rowIndex < stageCount; rowIndex++)
            {
                bool isFirst = rowIndex == 0;
                bool isLast = rowIndex == stageCount - 1;
                int nodeCount = isFirst || isLast ? 1 : Random.Range(MinBranchCount, MaxBranchCount + 1);

                StageType stageType = StageType.Normal;
                if (isLast) stageType = isMainRequest ? StageType.Boss : StageType.MidBoss;
                else if (rowIndex == extraMidBossRow) stageType = StageType.MidBoss;

                var nodes = new List<Node>();
                for (int nodeIndex = 0; nodeIndex < nodeCount; nodeIndex++) nodes.Add(new Node(rowIndex, stageType));

                if (!isFirst) Connect(map.NodeRows[rowIndex - 1], nodes);
                map.NodeRows.Add(nodes);
            }

            return map;
        }

        // 두 줄을 위 칸부터 같이 내려가며 이음: 매번 한쪽 또는 양쪽 줄에서 한 칸씩 내려감
        private static void Connect(List<Node> fromNodes, List<Node> toNodes)
        {
            int fromIndex = 0;
            int toIndex = 0;
            fromNodes[0].NextNodes.Add(toNodes[0]);

            while (fromIndex < fromNodes.Count - 1 || toIndex < toNodes.Count - 1)
            {
                bool canMoveFrom = fromIndex < fromNodes.Count - 1;
                bool canMoveTo = toIndex < toNodes.Count - 1;
                // 0: 위 줄만, 1: 아래 줄만, 2: 둘 다
                int step = canMoveFrom && canMoveTo ? Random.Range(0, 3) : (canMoveFrom ? 0 : 1);

                if (step != 1) fromIndex++;
                if (step != 0) toIndex++;
                fromNodes[fromIndex].NextNodes.Add(toNodes[toIndex]);
            }
        }
    }
}
