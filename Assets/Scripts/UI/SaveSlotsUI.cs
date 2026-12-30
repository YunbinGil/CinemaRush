using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 설정 창 위에 여는 출근 카드 꽂이. 카드 한 장이 저장 슬롯 하나다.
    /// 덮어쓰기와 불러오기는 두 번 눌러야 한다.
    /// </summary>
    public class SaveSlotsUI : MonoBehaviour
    {
        [SerializeField] private SettingsMenuUI menu;
        [SerializeField] private SaveSystem saveSystem;
        [SerializeField] private PlayerCharacterSet characters;
        [SerializeField] private SaveCardUI[] cards;
        [SerializeField] private Button closeButton;
        [Tooltip("저장할 수 없는 때에만 보인다")]
        [SerializeField] private GameObject cannotSaveHint;
        [SerializeField, Min(0f)] private float introStagger = 0.06f;

        private int armedSave = -1;
        private int armedLoad = -1;

        private void Awake()
        {
            closeButton.onClick.AddListener(Back);
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i;
                cards[i].SaveButton.onClick.AddListener(() => Save(slot));
                cards[i].LoadButton.onClick.AddListener(() => Load(slot));
            }
        }

        private void OnEnable()
        {
            Disarm();
            cannotSaveHint.SetActive(!saveSystem.CanSave);
            for (int i = 0; i < cards.Length; i++)
            {
                Refresh(i);
                cards[i].PlayIntro(i * introStagger);
            }
        }

        private void Back()
        {
            if (menu.SlotsOnly) menu.Close();
            else gameObject.SetActive(false);
        }

        private void Refresh(int slot)
        {
            SaveSystem.TryRead(slot, out var data);
            cards[slot].Show(data, characters, slot == SaveSystem.ActiveSlot, saveSystem.CanSave);
        }

        private void Disarm()
        {
            armedSave = armedLoad = -1;
            foreach (var card in cards) card.Disarm();
        }

        private void Save(int slot)
        {
            if (SaveSystem.HasSave(slot) && armedSave != slot)
            {
                Disarm();
                armedSave = slot;
                cards[slot].ArmSave();
                return;
            }
            Disarm();
            if (!saveSystem.SaveTo(slot)) return;
            Refresh(slot);
            cards[slot].Punch();
        }

        private void Load(int slot)
        {
            if (armedLoad != slot)
            {
                Disarm();
                armedLoad = slot;
                cards[slot].ArmLoad();
                return;
            }
            // 읽을 수 없는 파일이면 창을 그대로 둔다.
            if (!SaveSystem.TryRead(slot, out _)) return;
            menu.Close();
            Time.timeScale = 1f;
            saveSystem.LoadFrom(slot);
        }
    }
}
