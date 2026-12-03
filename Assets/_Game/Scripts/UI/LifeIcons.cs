using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // 체력바 위에 남은 수(플레이어 목숨, 스테이지의 남은 적)를 칸으로 보여 줌
    // - 남은 칸은 색 네모, 잃은 칸은 까만 점
    // - 칸 배치는 같은 오브젝트의 HorizontalLayoutGroup이 맡음 (잃은 칸이 먼저 놓임)
    public class LifeIcons : MonoBehaviour
    {
        [Tooltip("남은 칸의 색 (플레이어 파랑, 적 빨강)")]
        [SerializeField] private Color _aliveColor = Color.red;
        [Tooltip("잃은 칸의 색")]
        [SerializeField] private Color _lostColor = Color.black;
        [Tooltip("잃은 칸의 모양 (동그라미). 비워두면 네모")]
        [SerializeField] private Sprite _lostSprite;
        [SerializeField] private float _aliveSize = 22f;
        [SerializeField] private float _lostSize = 12f;

        private readonly List<Image> _icons = new List<Image>();

        public void SetCount(int total, int remaining)
        {
            while (_icons.Count < total)
            {
                var icon = new GameObject("IMG_Life", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                icon.transform.SetParent(transform, false);
                _icons.Add(icon.GetComponent<Image>());
            }

            int lostCount = total - remaining;
            for (int index = 0; index < _icons.Count; index++)
            {
                Image icon = _icons[index];
                icon.gameObject.SetActive(index < total);

                bool isLost = index < lostCount;
                icon.color = isLost ? _lostColor : _aliveColor;
                icon.sprite = isLost ? _lostSprite : null;
                float size = isLost ? _lostSize : _aliveSize;
                var layout = icon.GetComponent<LayoutElement>();
                layout.preferredWidth = size;
                layout.preferredHeight = size;
            }
        }
    }
}
