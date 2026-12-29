using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Screening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CinemaRush.UI
{
    /// <summary>
    /// 상영 시간표 편성. 보유한 영화 카드를 관 줄에 끌어다 놓고, 놓인 블록은 옮기거나 줄 밖으로 끌어 지운다.
    /// 영업 준비 때만 바꿀 수 있다. 블록은 씬에 미리 둔 것을 돌려쓴다.
    /// </summary>
    public class TimetablePanel : MonoBehaviour
    {
        [Serializable]
        private struct Track
        {
            public RectTransform area;
            public TimetableBlock[] blocks;
            [Tooltip("열지 않은 관에 덮는 가림막")]
            public GameObject locked;
        }

        [SerializeField] private CinemaShop shop;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private ScreeningSchedule schedule;
        [SerializeField] private GameManager game;
        [Tooltip("관 번호 순서")]
        [SerializeField] private Track[] tracks;
        [SerializeField] private TimetableBlock[] movieCards;
        [Tooltip("끄는 동안 놓일 자리를 미리 보여 준다. 끌기 입력은 받지 않는다")]
        [SerializeField] private TimetableBlock ghost;
        [SerializeField] private TMP_Text bannerText;
        [SerializeField] private Color invalidColor = new Color(0.82f, 0.25f, 0.25f, 0.85f);
        [Tooltip("놓을 때 맞추는 분 단위")]
        [SerializeField, Min(1)] private int snapMinutes = 10;

        private readonly List<MovieData> ownedMovies = new List<MovieData>();
        // 각 블록이 지금 보여 주는 회차.
        private readonly Dictionary<TimetableBlock, ScreeningSchedule.Show> shown = new Dictionary<TimetableBlock, ScreeningSchedule.Show>();

        private bool dragging;
        private bool fromTimetable;
        private ScreeningSchedule.Show source;
        private TimetableBlock sourceBlock;
        private MovieData draggedMovie;
        private float grabMinutes;

        private int OpenMinute => game.Config.OpenHour * 60;
        private int CloseMinute => game.Config.CloseHour * 60;

        private void Awake()
        {
            foreach (var card in movieCards) Listen(card);
            foreach (var track in tracks)
                foreach (var block in track.blocks) Listen(block);
        }

        private void Listen(TimetableBlock block)
        {
            block.DragStarted += Begin;
            block.Dragged += Move;
            block.DragEnded += End;
        }

        private void OnEnable()
        {
            shop.Changed += Refresh;
            screening.Timetable.Changed += Refresh;
            ghost.Hide();
            Refresh();
        }

        private void OnDisable()
        {
            // 끄는 중에 창이 닫히면 집었던 회차를 돌려놓는다.
            if (dragging && fromTimetable) screening.Timetable.TryAdd(source);
            dragging = false;
            shop.Changed -= Refresh;
            screening.Timetable.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (dragging) return;
            bannerText.text = shop.IsShoppingTime ? "영화를 관 줄로 끌어서 편성 · 블록을 줄 밖으로 끌면 삭제"
                : "영업 준비 때만 편성 가능";

            ownedMovies.Clear();
            foreach (var movie in shop.Movies)
                if (shop.Owns(movie)) ownedMovies.Add(movie);
            for (int i = 0; i < movieCards.Length; i++)
            {
                if (i >= ownedMovies.Count) movieCards[i].Hide();
                else movieCards[i].Show(Name(ownedMovies[i]), ownedMovies[i].PosterColor);
            }

            shown.Clear();
            for (int room = 0; room < tracks.Length; room++)
            {
                var track = tracks[room];
                bool open = shop.IsRoomOpen(room);
                track.locked.SetActive(!open);
                float scale = track.area.rect.width / (CloseMinute - OpenMinute);
                int used = 0;
                foreach (var show in screening.Timetable.Shows)
                {
                    if (show.room != room || used >= track.blocks.Length) continue;
                    var block = track.blocks[used++];
                    shown[block] = show;
                    block.Show($"{show.movie.Title}\n{Clock(show.startMinute)}", show.movie.PosterColor);
                    block.Place((show.startMinute - OpenMinute) * scale, show.movie.RunMinutes * scale,
                        Mathf.Min(schedule.MinIntervalMinutes, CloseMinute - show.EndMinute) * scale);
                }
                for (; used < track.blocks.Length; used++) track.blocks[used].Hide();
            }
        }

        private void Begin(TimetableBlock block, PointerEventData eventData)
        {
            if (dragging || !shop.IsShoppingTime) return;
            fromTimetable = shown.TryGetValue(block, out source);
            if (fromTimetable)
            {
                draggedMovie = source.movie;
                grabMinutes = MinuteAt(tracks[source.room].area, eventData, eventData.pressPosition) - source.startMinute;
            }
            else
            {
                int index = Array.IndexOf(movieCards, block);
                if (index < 0 || index >= ownedMovies.Count) return;
                draggedMovie = ownedMovies[index];
                grabMinutes = draggedMovie.RunMinutes * 0.5f;
            }

            dragging = true;
            sourceBlock = block;
            // 끄는 블록은 켜 둬야 끝났다는 알림이 온다.
            block.SetDimmed(true);
            if (fromTimetable) screening.Timetable.Remove(source);
            Move(eventData);
        }

        private void Move(PointerEventData eventData)
        {
            if (!dragging) return;
            if (!TryTarget(eventData, out var show))
            {
                ghost.Hide();
                return;
            }

            var area = tracks[show.room].area;
            float scale = area.rect.width / (CloseMinute - OpenMinute);
            ghost.Rect.SetParent(area, false);
            ghost.Show($"{show.movie.Title}\n{Clock(show.startMinute)}",
                screening.Timetable.CanPlace(show) ? show.movie.PosterColor : invalidColor);
            ghost.Place((show.startMinute - OpenMinute) * scale, show.movie.RunMinutes * scale, 0f);
        }

        private void End(PointerEventData eventData)
        {
            if (!dragging) return;
            bool overTrack = TryTarget(eventData, out var show);
            dragging = false;
            ghost.Hide();
            sourceBlock.SetDimmed(false);
            // 줄 밖에 놓으면 지우고, 줄 위의 안 되는 자리에 놓으면 원래대로 돌린다.
            if (overTrack && !screening.Timetable.TryAdd(show) && fromTimetable) screening.Timetable.TryAdd(source);
            Refresh();
        }

        // 지금 가리키는 열린 관의 줄과 시작 시각.
        private bool TryTarget(PointerEventData eventData, out ScreeningSchedule.Show show)
        {
            show = default;
            for (int room = 0; room < tracks.Length; room++)
            {
                var area = tracks[room].area;
                if (!shop.IsRoomOpen(room)
                    || !RectTransformUtility.RectangleContainsScreenPoint(area, eventData.position, eventData.pressEventCamera)) continue;

                float minute = MinuteAt(area, eventData, eventData.position) - grabMinutes;
                int snapped = Mathf.RoundToInt(minute / snapMinutes) * snapMinutes;
                show.room = room;
                show.movie = draggedMovie;
                show.startMinute = Mathf.Clamp(snapped, OpenMinute, CloseMinute - draggedMovie.RunMinutes);
                return true;
            }
            return false;
        }

        private float MinuteAt(RectTransform area, PointerEventData eventData, Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, eventData.pressEventCamera, out var local);
            return OpenMinute + (local.x - area.rect.xMin) / area.rect.width * (CloseMinute - OpenMinute);
        }

        private static string Name(MovieData movie) =>
            movie.Rating == MovieRating.Adult ? $"{movie.Title} (청불)" : movie.Title;

        private static string Clock(int minute) => $"{minute / 60:00}:{minute % 60:00}";
    }
}
