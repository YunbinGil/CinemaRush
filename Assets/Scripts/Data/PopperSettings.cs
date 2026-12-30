using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 팝퍼기 수치. 조리·유예·청소 시간과 팝콘 알갱이 스폰 연출, 조리 중 솥 흔들림 값을
    /// 에셋에서 조정한다(코드에 하드코딩 금지).
    /// </summary>
    [CreateAssetMenu(fileName = "PopperSettings", menuName = "CinemaRush/Popper Settings")]
    public class PopperSettings : ScriptableObject
    {
        [Header("조리")]
        [Tooltip("조리 시작부터 완료까지(초)")]
        [SerializeField, Min(1f)] private float cookSeconds = 18f;
        [Tooltip("조리 완료 후 이 시간(초) 안에 전원을 끄지 않으면 팝콘이 탄다")]
        [SerializeField, Min(1f)] private float burnGraceSeconds = 15f;
        [Tooltip("탄 팝콘 내부 청소에 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float cleanSeconds = 3f;

        [Serializable]
        public struct CapacityLevel
        {
            [Tooltip("ShopCatalog의 업그레이드 id")]
            public string upgradeId;
            [Min(1)] public int capacityLarge;
        }

        [Header("용량")]
        [Tooltip("한 번 튀긴 팝콘으로 채울 수 있는 라지 통 수. 레귤러는 퍼담기 설정의 알갱이 비율만큼 덜 쓴다")]
        [SerializeField, Min(1)] private int capacityLarge = 8;
        [Tooltip("용량 업그레이드 단계. 낮은 단계부터 적고, 산 것 중 가장 뒤의 것을 쓴다")]
        [SerializeField] private CapacityLevel[] capacityUpgrades =
        {
            new CapacityLevel { upgradeId = "popper_size", capacityLarge = 10 },
        };

        [Header("타이머 링 그림")]
        [Tooltip("조리 중·완성일 때 링 가운데에 띄울 그림")]
        [SerializeField] private Sprite popcornIcon;
        [Tooltip("탔을 때 띄울 그림")]
        [SerializeField] private Sprite burntIcon;

        [Header("조리 중 솥 흔들림")]
        [Tooltip("시소처럼 좌우로 기우는 최대 각도(도). 0이면 흔들지 않는다")]
        [SerializeField, Min(0f)] private float potRockAngle = 6f;
        [Tooltip("1초에 몇 번 왕복하는지")]
        [SerializeField, Min(0.1f)] private float potRockCyclesPerSecond = 1.5f;
        [Tooltip("조리가 시작·종료될 때 흔들림이 켜지고 멈추는 데 걸리는 시간(초). 갑자기 튀지 않게 한다")]
        [SerializeField, Min(0.01f)] private float potRockBlendSeconds = 0.4f;

        [Header("팝콘 알갱이 연출")]
        [Tooltip("완성된 팝콘으로 스폰할 알갱이 수")]
        [SerializeField, Min(1)] private int popcornPieceCount = 120;
        [Tooltip("탄 팝콘으로 스폰할 알갱이 수")]
        [SerializeField, Min(1)] private int burntPieceCount = 120;
        [Tooltip("알갱이를 모두 스폰하는 데 걸리는 시간(초). 이 시간 동안 나눠서 솥에서 쏟아져 나온다")]
        [SerializeField, Min(0.05f)] private float spawnSeconds = 2f;
        [Tooltip("알갱이 하나의 크기(m) 범위")]
        [SerializeField] private Vector2 pieceSize = new Vector2(0.04f, 0.06f);
        [Tooltip("솥에서 튀어 나와 떨어질 때까지 걸리는 시간(초) 범위")]
        [SerializeField] private Vector2 flightSeconds = new Vector2(0.45f, 0.8f);
        [Tooltip("튀어 오르는 높이(m) 범위. 솥에서 떨어질 자리까지의 직선 경로 위로 이만큼 솟는다")]
        [SerializeField] private Vector2 peakHeight = new Vector2(0.1f, 0.25f);
        [Tooltip("팝콘이 쌓이는 격자 한 칸의 크기(m). 알갱이는 칸마다 하나씩이라 서로 겹치지 않는다. 알갱이 수가 많아 영역에 다 안 들어가면 자동으로 줄어든다")]
        [SerializeField, Min(0.01f)] private float packSpacing = 0.06f;
        [Tooltip("쌓인 팝콘 윗면의 울퉁불퉁한 정도. 0이면 평평하고, 클수록 자리마다 쌓이는 높이 차가 커진다")]
        [SerializeField, Range(0f, 0.9f)] private float surfaceUnevenness = 0.15f;
        [Tooltip("보관 영역 오른쪽 안쪽 모서리(가장 높은 곳)에 쌓이는 높이(m)")]
        [SerializeField, Min(0.01f)] private float backRightHeight = 0.52f;
        [Tooltip("보관 영역 오른쪽 바깥 모서리에 쌓이는 높이(m)")]
        [SerializeField, Min(0.01f)] private float frontRightHeight = 0.42f;
        [Tooltip("왼쪽 끝에 보장하는 최소 높이(m)")]
        [SerializeField, Min(0.01f)] private float lowHeight = 0.2f;
        [Tooltip("알갱이가 나타나며 커지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float popDuration = 0.15f;

        public float CookSeconds => cookSeconds;
        public float BurnGraceSeconds => burnGraceSeconds;
        public float CleanSeconds => cleanSeconds;
        public int CapacityLarge => capacityLarge;
        public CapacityLevel[] CapacityUpgrades => capacityUpgrades;
        public Sprite PopcornIcon => popcornIcon;
        public Sprite BurntIcon => burntIcon;
        public float PotRockAngle => potRockAngle;
        public float PotRockCyclesPerSecond => potRockCyclesPerSecond;
        public float PotRockBlendSeconds => potRockBlendSeconds;
        public int PopcornPieceCount => popcornPieceCount;
        public int BurntPieceCount => burntPieceCount;
        public float SpawnSeconds => spawnSeconds;
        public Vector2 PieceSize => pieceSize;
        public Vector2 FlightSeconds => flightSeconds;
        public Vector2 PeakHeight => peakHeight;
        public float PackSpacing => packSpacing;
        public float SurfaceUnevenness => surfaceUnevenness;
        public float BackRightHeight => backRightHeight;
        public float FrontRightHeight => frontRightHeight;
        public float LowHeight => lowHeight;
        public float PopDuration => popDuration;
    }
}
