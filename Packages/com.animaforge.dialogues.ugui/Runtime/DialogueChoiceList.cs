using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// Fills itself with one <see cref="DialogueChoiceItem"/> per choice.
    /// </summary>
    public class DialogueChoiceList : MonoBehaviour
    {
        [SerializeField] private DialogueChoiceItem _itemPrefab;

        private readonly List<DialogueChoiceItem> _items = new List<DialogueChoiceItem>();

        public IReadOnlyList<DialogueChoiceItem> Items => _items;

        public virtual void Show(IReadOnlyList<string> choices, Action<int> onSelected)
        {
            Clear();
            gameObject.SetActive(true);

            for (int i = 0; i < choices.Count; i++)
            {
                DialogueChoiceItem item = Instantiate(_itemPrefab, transform);
                item.Bind(i, choices[i], onSelected);
                _items.Add(item);
            }
        }

        public virtual void Clear()
        {
            foreach (DialogueChoiceItem item in _items)
            {
                if (item == null)
                    continue;

                // Destroy waits for the end of the frame; inactive items leave the layout at once.
                item.gameObject.SetActive(false);

                if (Application.isPlaying)
                    Destroy(item.gameObject);
                else
                    DestroyImmediate(item.gameObject);
            }

            _items.Clear();
            gameObject.SetActive(false);
        }
    }
}
