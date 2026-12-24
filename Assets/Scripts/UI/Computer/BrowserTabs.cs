using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 창 안의 인터넷 브라우저 모양. 탭으로 페이지를 바꾸고 [←][→]로 방문한 순서를 오간다. 주소는 보여 주기만 한다.
    /// </summary>
    public class BrowserTabs : MonoBehaviour
    {
        [Serializable]
        private struct Page
        {
            public Button tab;
            public GameObject selectedMark;
            public GameObject content;
            public string address;
        }

        [SerializeField] private Page[] pages;
        [SerializeField] private Button backButton;
        [SerializeField] private Button forwardButton;
        [SerializeField] private TMP_Text addressText;

        private readonly List<int> history = new List<int> { 0 };
        private int cursor;

        private void Awake()
        {
            for (int i = 0; i < pages.Length; i++)
            {
                int page = i;
                pages[i].tab.onClick.AddListener(() => Visit(page));
            }
            backButton.onClick.AddListener(() => Step(-1));
            forwardButton.onClick.AddListener(() => Step(1));
            Apply();
        }

        private void Visit(int page)
        {
            if (history[cursor] == page) return;
            // 뒤로 간 상태에서 새 페이지를 열면 앞으로 갈 기록은 버린다.
            history.RemoveRange(cursor + 1, history.Count - cursor - 1);
            history.Add(page);
            cursor++;
            Apply();
        }

        private void Step(int direction)
        {
            cursor = Mathf.Clamp(cursor + direction, 0, history.Count - 1);
            Apply();
        }

        private void Apply()
        {
            int shown = history[cursor];
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].content.SetActive(i == shown);
                pages[i].selectedMark.SetActive(i == shown);
            }
            addressText.text = pages[shown].address;
            backButton.interactable = cursor > 0;
            forwardButton.interactable = cursor < history.Count - 1;
        }
    }
}
