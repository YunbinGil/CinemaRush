using System;
using System.Collections.Generic;

namespace CinemaRush.Core
{
    /// <summary>
    /// 저장 파일 하나의 내용. JsonUtility로 직렬화하므로 필드만 둔다. 영업 중 상태(손님, 음식, 상영)는 담지 않는다.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>형식이 바뀌면 올린다. 다른 버전의 파일은 읽지 않는다.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        /// <summary>불러오면 이 일차의 영업 준비부터다.</summary>
        public int day = 1;
        /// <summary>저장한 실제 시각. 슬롯 화면에 보여 준다.</summary>
        public string savedAt;
        /// <summary>슬롯마다 다른 게임일 수 있어 캐릭터와 닉네임도 담는다. 정하기 전이면 닉네임이 비어 있다.</summary>
        public int character;
        public string nickname;

        public EconomyState economy = new EconomyState();
        public float stars;
        /// <summary>정산 화면의 평판 변화를 세는 기준값.</summary>
        public float starsBefore;
        /// <summary>폐점 기준보다 낮게 끝난 날이 이어진 평점.</summary>
        public List<float> lowStars = new List<float>();

        public List<int> unlockedTiers = new List<int>();
        public List<string> ownedShopIds = new List<string>();
        public List<string> ownedMovieIds = new List<string>();
        public List<ShowState> shows = new List<ShowState>();
        public List<StockState> stock = new List<StockState>();

        public bool profileLocked;
        public bool nameTagWorn;
        public bool nameTagTrainee;
        public bool staffTagDue;
        public bool experienced;
        public bool staffTagReceived;

        [Serializable]
        public class EconomyState
        {
            public int balance;
            public int openingBalance;
            public int negativeDays;
            /// <summary>아직 닫지 않은 장부의 거래. 영업 준비 때 산 것이 그날 정산에 들어간다.</summary>
            public List<TransactionState> today = new List<TransactionState>();
        }

        [Serializable]
        public struct TransactionState
        {
            public MoneySource source;
            public int amount;
        }

        [Serializable]
        public struct ShowState
        {
            public int room;
            public string movieId;
            public int startMinute;
        }

        [Serializable]
        public struct StockState
        {
            public string itemId;
            public int count;
        }
    }
}
