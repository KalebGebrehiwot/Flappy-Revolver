using System.Collections.Generic;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Keeps the <see cref="FriendRow"/>s of one scroll view. Rows are created only when the list grows past
    /// its largest size so far; extra rows are hidden, never destroyed.
    /// </summary>
    public sealed class FriendRowList
    {
        private readonly FriendRow _prefab;
        private readonly Transform _content;
        private readonly List<FriendRow> _rows = new List<FriendRow>();
        private int _count;

        public FriendRowList(FriendRow prefab, Transform content)
        {
            _prefab = prefab;
            _content = content;
        }

        /// <summary>Starts a redraw: every row is hidden until <see cref="Next"/> hands it out again.</summary>
        public void Begin()
        {
            _count = 0;
        }

        /// <summary>The next row, shown and in list order.</summary>
        public FriendRow Next()
        {
            if (_count == _rows.Count)
            {
                _rows.Add(Object.Instantiate(_prefab, _content));
            }

            FriendRow row = _rows[_count];
            row.transform.SetSiblingIndex(_count);
            row.gameObject.SetActive(true);
            _count++;
            return row;
        }

        /// <summary>Ends a redraw: hides the rows that weren't used. Returns how many are shown.</summary>
        public int End()
        {
            for (int i = _count; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(false);
            }

            return _count;
        }

        public void SetInteractable(bool interactable)
        {
            for (int i = 0; i < _count; i++)
            {
                _rows[i].SetInteractable(interactable);
            }
        }
    }
}
