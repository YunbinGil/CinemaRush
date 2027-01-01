using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using CinemaRush.UI;
using UnityEngine;
using UnityEngine.Serialization;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 팝퍼기. 옥수수 컵을 솥에 넣고(F) 스위치로 조리를 시작하면(좌클릭) 솥이 시소처럼 흔들리며 18초 뒤 완료되고,
    /// 그 뒤 15초 안에 전원을 끄면(좌클릭) 팝콘이, 못 끄면 탄 팝콘이 솥에서 쏟아져 기계 안에 쌓인다.
    /// 탄 팝콘은 [E]로 청소한다. 시간·알갱이 수·흔들림은 <see cref="PopperSettings"/>에서 읽는다.
    /// 솥·스위치·내부는 각각 <see cref="PopperPart"/>가 대신 조준을 받고 이 클래스로 전달한다.
    /// </summary>
    public class Popper : Equipment
    {
        [SerializeField] private PopperSettings settings;
        [Tooltip("전원·예열 상태. 꺼진 채로 옥수수를 넣으려 하면 예열부터 한다")]
        [SerializeField] private MachineReadyState ready;
        [SerializeField] private PopcornPool pool;
        [SerializeField] private Material popcornMaterial;
        [SerializeField] private Material burntMaterial;

        [Header("솥")]
        [Tooltip("조리 중 흔들릴 솥. 메시 중심을 축으로 좌우로 기운다")]
        [SerializeField] private Transform pot;
        [Tooltip("솥 입구 영역. 알갱이는 이 영역 윗면 중앙 근처에서 튀어 나온다(Transform의 로컬 스케일이 영역 크기)")]
        [SerializeField] private Transform moundArea;

        [Tooltip("옥수수를 솥에 부을 때 컵을 왼쪽으로 기울이는 각도(도)")]
        [SerializeField, Range(0f, 150f)] private float pourTiltDegrees = 110f;

        [Header("팝콘 퍼담기")]
        [SerializeField] private PopcornScoopSettings scoopSettings;
        [Tooltip("팝콘 퍼담기 원형 게이지(씬의 UI). 비워두면 퍼담기를 할 수 없다")]
        [SerializeField] private PopcornScoopGame scoopGame;

        private PopcornScoopSettings Scoop => scoopSettings != null ? scoopSettings : (scoopGame != null ? scoopGame.Settings : null);

        [Header("팝콘 보관 영역")]
        [Tooltip("튀겨진 팝콘이 쌓이는 영역(유리 안쪽). Transform의 로컬 스케일이 영역 크기(가로·높이·세로)다. 알갱이는 서로 겹치지 않는 자리에 아래층부터 채워진다")]
        [FormerlySerializedAs("trayArea")]
        [SerializeField] private Transform containerArea;
        [Tooltip("알갱이가 솥에서 튀어 나가는 출발점의 중심 거리(m). 솥 가장자리보다 약간 바깥으로 잡아 솥을 뚫고 떨어지지 않게 한다")]
        [SerializeField, Min(0f)] private float rimRadius = 0.26f;


        private readonly List<PopcornPiece> pieces = new List<PopcornPiece>();
        private CinemaShop shop;
        // 퍼담을 때 알갱이 수로 떨어지지 않은 나머지. 쌓아 두어야 용량만큼 정확히 나온다.
        private float scoopCarry;
        private PopperPhase phase = PopperPhase.Empty;
        private float timer;                 // 현재 단계의 남은 시간(초). Cooking·Ready·Cleaning에서만 쓴다.
        private int pendingSpawn;
        private int spawnTotal;
        private bool spawnBurnt;
        private float spawnCarry;


        private Vector3 potRestPosition;
        private Quaternion potRestRotation;
        private Vector3 potPivot;            // 솥 로컬 공간의 메시 중심
        private Vector3 potRockAxis = Vector3.forward;   // 솥 로컬 공간의 흔들림 축
        private float rockBlend;             // 0 = 정지, 1 = 완전히 흔들리는 중
        private float rockTime;

        private int shownSeconds = -2;
        private PopperPhase shownPhase = (PopperPhase)(-1);

        public PopperPhase Phase => phase;

        /// <summary>켜져 있으면 조리가 끝나도 전원을 끌 수 없다(튜토리얼에서 첫 팝콘을 태울 때).</summary>
        public bool SwitchLocked { get; set; }

        /// <summary>조리 중 솥이 흔들리는 중인지(흔들림이 잦아드는 동안 포함).</summary>
        public bool IsRocking => rockBlend > 0f;

        /// <summary>현재 단계의 남은 시간(초). 시간 제한이 없는 단계는 0.</summary>
        public float Remaining => phase == PopperPhase.Cooking || phase == PopperPhase.Ready || phase == PopperPhase.Cleaning ? timer : 0f;

        public override string StatusText => phase switch
        {
            PopperPhase.Empty => "대기",
            PopperPhase.Loaded => "옥수수 투입됨",
            PopperPhase.Cooking => "조리 중",
            PopperPhase.Ready => "전원 끄기!",
            PopperPhase.Popped => "팝콘 완성",
            PopperPhase.Burnt => "탄 팝콘! 청소 필요",
            PopperPhase.Cleaning => "청소 중",
            _ => string.Empty,
        };

        public override float TimerFill => phase switch
        {
            PopperPhase.Cooking => Mathf.Clamp01(timer / settings.CookSeconds),
            PopperPhase.Ready => Mathf.Clamp01(timer / settings.BurnGraceSeconds),
            PopperPhase.Cleaning => Mathf.Clamp01(timer / settings.CleanSeconds),
            _ => 0f,
        };

        public override int TimerSeconds => Remaining > 0f ? Mathf.CeilToInt(Remaining) : -1;

        public override bool TimerWarning => phase == PopperPhase.Ready || phase == PopperPhase.Burnt;

        public override BoardColumn Column => BoardColumn.Left;

        public override Sprite ResultIcon => phase switch
        {
            PopperPhase.Cooking or PopperPhase.Ready or PopperPhase.Popped => settings.PopcornIcon,
            PopperPhase.Burnt or PopperPhase.Cleaning => settings.BurntIcon,
            _ => null,
        };

        /// <summary>조리가 완료되어 전원을 꺼야 하는 시점(완료 알림음 연결 지점).</summary>
        public event Action CookingCompleted;
        /// <summary>제때 전원을 꺼서 팝콘 스폰이 시작된 시점.</summary>
        public event Action PopcornCompleted;
        /// <summary>팝콘이 타서 탄 팝콘 스폰이 시작된 시점(튜토리얼 OnPopcornBurnt).</summary>
        public event Action PopcornBurnt;
        /// <summary>청소가 끝나 다시 비워진 시점(튜토리얼 OnCleanCompleted).</summary>
        public event Action CleanCompleted;
        /// <summary>단계가 바뀔 때.</summary>
        public event Action<PopperPhase> PhaseChanged;

        private void Awake()
        {
            // 씬의 퍼담기 게이지를 직접 연결하지 않았으면 찾아서 쓴다(프리팹은 씬 오브젝트를 참조할 수 없다). 설비를 새로 놓을 때 연결 작업이 필요 없게 한다.
            if (scoopGame == null) scoopGame = FindAnyObjectByType<PopcornScoopGame>();
            shop = FindAnyObjectByType<CinemaShop>();

            if (settings == null || pool == null || moundArea == null || containerArea == null)
            {
                Debug.LogError("Popper: settings, pool, moundArea, containerArea 중 비어 있는 항목이 있습니다.", this);
                enabled = false;
                return;
            }


            if (pot != null)
            {
                potRestPosition = pot.localPosition;
                potRestRotation = pot.localRotation;
                var filter = pot.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null) potPivot = filter.sharedMesh.bounds.center;

                // 솥의 부모가 회전·스케일돼 있어도 시소처럼 보이게, 플레이어가 마주 보는 방향의 축(기계 로컬 X)을 솥 로컬 축으로 바꿔 둔다.
                Quaternion potWorldRest = pot.parent != null ? pot.parent.rotation * potRestRotation : potRestRotation;
                potRockAxis = (Quaternion.Inverse(potWorldRest) * transform.right).normalized;
            }
        }

        private void Update()
        {
            switch (phase)
            {
                case PopperPhase.Cooking:
                    timer -= Time.deltaTime;
                    Progress = 1f - Mathf.Clamp01(timer / settings.CookSeconds);
                    if (timer <= 0f) FinishCooking();
                    break;

                case PopperPhase.Ready:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) Burn();
                    break;

                case PopperPhase.Cleaning:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) FinishCleaning();
                    break;
            }

            UpdateRock();
            UpdateSpawn();
            RefreshDisplay();
        }

        // ─── 플레이 조작(부품이 전달) ────────────────────────────────────────

        /// <summary>스위치([좌클릭]): 옥수수가 들어 있으면 조리 시작, 조리 완료 상태면 전원 끄기.</summary>
        public override bool StartWork()
        {
            if (phase == PopperPhase.Loaded)
            {
                BeginCooking();
                return true;
            }
            if (phase == PopperPhase.Ready)
            {
                PowerOff();
                return true;
            }
            return false;
        }

        /// <summary>빈 솥에 컵의 옥수수를 넣는다. 컵이 비었거나 솥이 비어 있지 않으면 false.</summary>
        public bool TryLoad(CornCup cup)
        {
            if (phase != PopperPhase.Empty || cup == null || !cup.IsFilled || cup.IsBusy) return false;

            // 컵을 솥 위로 기울여 내밀고, 도착하는 순간 옥수수가 쏟아져 들어간다.
            cup.PlayMotion(PotMouthPoint(0f) + Vector3.up * 0.12f, pourTiltDegrees, () =>
            {
                if (phase != PopperPhase.Empty) return;
                cup.Empty();
                SetPhase(PopperPhase.Loaded);
            });
            return true;
        }

        /// <summary>탄 팝콘이면 청소를 시작한다.</summary>
        public bool TryClean()
        {
            if (phase != PopperPhase.Burnt) return false;
            timer = settings.CleanSeconds;
            SetPhase(PopperPhase.Cleaning);
            return true;
        }

        public override void ResetForNewDay()
        {
            SwitchLocked = false;
            DebugClean();
        }

        // ─── 팝콘 퍼담기 ─────────────────────────────────────────────────────

        /// <summary>팝콘통으로 퍼담을 수 있는 알갱이가 남아 있는지(완성된 팝콘이 다 쏟아진 뒤).</summary>
        public bool CanScoop => phase == PopperPhase.Popped && pendingSpawn <= 0 && pieces.Count > 0
            && scoopGame != null && Scoop != null;

        /// <summary>
        /// 이 기계에 남은 팝콘으로 채울 수 있는 <paramref name="size"/> 통의 수(소수 포함).
        /// 옥수수가 들어가 조리를 앞뒀거나 조리 중이면 한도 없이 큰 값.
        /// </summary>
        public float BucketsLeft(BucketSize size)
        {
            if (phase is PopperPhase.Loaded or PopperPhase.Cooking or PopperPhase.Ready) return float.PositiveInfinity;
            if (phase != PopperPhase.Popped || Scoop == null) return 0f;
            return (pieces.Count + pendingSpawn) / PiecesPerBucket(size);
        }

        /// <summary>
        /// 손에 든 팝콘통으로 퍼담기 게이지를 시작한다. [F]를 떼면 멈춘 구역에 따라 통이 1/횟수 만큼 차고, 그만큼의 알갱이가 사라진다.
        /// </summary>
        public bool TryScoop(PopcornBucket bucket)
        {
            if (!CanScoop || bucket == null || bucket.IsFilled || bucket.IsBusy || scoopGame.IsActive) return false;

            return scoopGame.Begin(bucket.Size, (zone, needed) =>
            {
                float amount = 1f / Mathf.Max(1, needed);
                bucket.PlayScoop(ScoopPoint(), () =>
                {
                    if (phase != PopperPhase.Popped) return;   // 그 사이 팝콘이 치워졌으면 담기지 않는다
                    TakePieces(PiecesToTake(amount, bucket.Size));
                    bucket.AddFill(amount);
                });
            });
        }

        // 팝콘 더미 윗부분 중앙. 통이 이 지점으로 내려가 푼다.
        private Vector3 ScoopPoint()
        {
            return containerArea.TransformPoint(new Vector3(0f, 0.1f, 0f));
        }

        /// <summary>한 번 튀긴 팝콘으로 채울 수 있는 라지 통 수.</summary>
        public int CapacityLarge
        {
            get
            {
                int capacity = settings.CapacityLarge;
                if (shop == null) return capacity;
                foreach (var level in settings.CapacityUpgrades)
                    if (shop.Owns(level.upgradeId)) capacity = level.capacityLarge;
                return capacity;
            }
        }

        // 쌓인 알갱이 수는 연출이고, 한 통이 가져가는 몫은 용량으로 정한다.
        private int PiecesToTake(float fill, BucketSize size)
        {
            float exact = fill * PiecesPerBucket(size) + scoopCarry;
            int take = Mathf.FloorToInt(exact);
            scoopCarry = exact - take;
            // 계산 오차로 남는 몇 알 때문에 한 통이 더 나오지 않게 함께 치운다.
            return pieces.Count - take <= 3 ? pieces.Count : take;
        }

        // 통 하나를 가득 채울 때 이 기계에서 빠지는 알갱이 수.
        private float PiecesPerBucket(BucketSize size)
        {
            float largeShare = (float)Scoop.PiecesFor(size) / Scoop.PiecesFor(BucketSize.Large);
            return largeShare * settings.PopcornPieceCount / CapacityLarge;
        }

        // 가장 나중에 쌓인(맨 위) 알갱이부터 치운다. 다 치우면 기계가 빈다.
        private void TakePieces(int count)
        {
            count = Mathf.Min(count, pieces.Count);
            for (int i = 0; i < count; i++)
            {
                int last = pieces.Count - 1;
                pool.Release(pieces[last]);
                pieces.RemoveAt(last);
            }
            if (pieces.Count == 0) SetPhase(PopperPhase.Empty);
        }

        // ─── 디버그 패널용 ───────────────────────────────────────────────────

        /// <summary>옥수수를 넣은 것으로 치고 바로 조리를 시작한다.</summary>
        public void DebugStartCooking()
        {
            ClearPieces();
            BeginCooking();
        }

        /// <summary>완성된 팝콘을 바로 스폰한다.</summary>
        public void DebugSpawnPopcorn()
        {
            ClearPieces();
            SetPhase(PopperPhase.Popped);
            BeginSpawn(settings.PopcornPieceCount, burnt: false);
            PopcornCompleted?.Invoke();
        }

        /// <summary>탄 팝콘을 바로 스폰한다.</summary>
        public void DebugSpawnBurnt()
        {
            ClearPieces();
            SetPhase(PopperPhase.Burnt);
            BeginSpawn(settings.BurntPieceCount, burnt: true);
            PopcornBurnt?.Invoke();
        }

        /// <summary>지정한 단계로 바로 만든다.</summary>
        public void DebugSetPhase(PopperPhase next)
        {
            switch (next)
            {
                case PopperPhase.Loaded: ClearPieces(); SetPhase(PopperPhase.Loaded); break;
                case PopperPhase.Cooking: DebugStartCooking(); break;
                case PopperPhase.Ready: ClearPieces(); FinishCooking(); break;
                case PopperPhase.Popped: DebugSpawnPopcorn(); break;
                case PopperPhase.Burnt: DebugSpawnBurnt(); break;
                default: DebugClean(); break;
            }
        }

        /// <summary>팝콘을 모두 치우고 비운다(청소 시간 없이).</summary>
        public void DebugClean()
        {
            ClearPieces();
            SetPhase(PopperPhase.Empty);
        }

        // ─── 단계 전환 ───────────────────────────────────────────────────────

        private void BeginCooking()
        {
            timer = settings.CookSeconds;
            Progress = 0f;
            SetPhase(PopperPhase.Cooking);
        }

        private void FinishCooking()
        {
            timer = settings.BurnGraceSeconds;
            Progress = 1f;
            SetPhase(PopperPhase.Ready);
            CookingCompleted?.Invoke();
        }

        private void PowerOff()
        {
            SetPhase(PopperPhase.Popped);
            BeginSpawn(settings.PopcornPieceCount, burnt: false);
            PopcornCompleted?.Invoke();
        }

        private void Burn()
        {
            SetPhase(PopperPhase.Burnt);
            BeginSpawn(settings.BurntPieceCount, burnt: true);
            PopcornBurnt?.Invoke();
        }

        private void FinishCleaning()
        {
            ClearPieces();
            SetPhase(PopperPhase.Empty);
            CleanCompleted?.Invoke();
        }

        private void SetPhase(PopperPhase next)
        {
            phase = next;
            if (next != PopperPhase.Cooking && next != PopperPhase.Ready) Progress = next == PopperPhase.Popped ? 1f : 0f;

            SetState(next switch
            {
                PopperPhase.Cooking or PopperPhase.Cleaning => EquipState.Working,
                PopperPhase.Ready or PopperPhase.Popped or PopperPhase.Burnt => EquipState.Done,
                _ => EquipState.Idle,
            });
            PhaseChanged?.Invoke(next);
            RefreshDisplay();
        }

        // ─── 솥 흔들림 ───────────────────────────────────────────────────────

        // 조리 중에만 솥을 시소처럼 좌우로 기울인다. 시작·종료 때는 서서히 켜고 끈다.
        private void UpdateRock()
        {
            if (pot == null) return;

            float target = phase == PopperPhase.Cooking && settings.PotRockAngle > 0f ? 1f : 0f;
            if (rockBlend <= 0f && target <= 0f) return;

            rockBlend = Mathf.MoveTowards(rockBlend, target, Time.deltaTime / settings.PotRockBlendSeconds);
            if (rockBlend <= 0f)
            {
                // 완전히 멈추면 원래 자세로 정확히 되돌려 오차가 쌓이지 않게 한다.
                pot.localPosition = potRestPosition;
                pot.localRotation = potRestRotation;
                rockTime = 0f;
                return;
            }

            rockTime += Time.deltaTime;
            float angle = Mathf.Sin(rockTime * Mathf.PI * 2f * settings.PotRockCyclesPerSecond)
                          * settings.PotRockAngle * rockBlend;

            // 솥 메시 중심을 축으로 기울이므로 위치도 함께 보정한다(축이 오브젝트 원점이 아니기 때문).
            Quaternion tilt = Quaternion.AngleAxis(angle, potRockAxis);
            pot.localRotation = potRestRotation * tilt;
            pot.localPosition = potRestPosition + potRestRotation * Vector3.Scale(pot.localScale, potPivot - tilt * potPivot);
        }

        // ─── 팝콘 알갱이 스폰 ────────────────────────────────────────────────

        private void BeginSpawn(int count, bool burnt)
        {
            spawnTotal = count;
            pendingSpawn = count;
            spawnBurnt = burnt;
            spawnCarry = 0f;
            PreparePacking(count);
        }

        // 지정한 시간 동안 나눠서 솥에서 쏟아낸다. 프레임마다 밀린 개수만큼만 꺼낸다.
        private void UpdateSpawn()
        {
            if (pendingSpawn <= 0) return;

            spawnCarry += spawnTotal / settings.SpawnSeconds * Time.deltaTime;
            int count = Mathf.Min(pendingSpawn, Mathf.FloorToInt(spawnCarry));
            if (count <= 0) return;
            spawnCarry -= count;
            pendingSpawn -= count;

            Material material = spawnBurnt ? burntMaterial : popcornMaterial;
            Vector2 size = settings.PieceSize;
            Vector2 flight = settings.FlightSeconds;
            Vector2 peak = settings.PeakHeight;
            for (int i = 0; i < count; i++)
            {
                PopcornPiece piece = pool.Get();
                pieces.Add(piece);

                // 칸 간격보다 크면 이웃과 겹치므로 크기를 간격에 맞춰 제한한다.
                float pieceSize = Mathf.Min(UnityEngine.Random.Range(size.x, size.y), packSpacing * 1.15f);
                Vector3 end = NextSlot();
                piece.Launch(RimPoint(end), end, UnityEngine.Random.Range(peak.x, peak.y),
                    UnityEngine.Random.Range(flight.x, flight.y), pieceSize, settings.PopDuration, material);
            }
        }

        // 솥 입구 윗면 중앙에서 spread(m) 안쪽의 한 점. 컵을 기울여 붓는 목표 지점으로 쓴다.
        private Vector3 PotMouthPoint(float spread)
        {
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * spread;
            return moundArea.TransformPoint(new Vector3(jitter.x, 0.5f, jitter.y));
        }

        // 알갱이가 튀어 나오는 출발점: 솥 입구 윗면 가장자리 근처, 떨어질 자리와 같은 방향.
        private Vector3 RimPoint(Vector3 landing)
        {
            Vector3 center = moundArea.position;
            Vector3 dir = landing - center;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.right;
            return new Vector3(center.x, moundArea.position.y + moundArea.lossyScale.y * 0.5f, center.z) + dir * rimRadius;
        }

        // ─── 보관 영역 채우기(물리 없이 겹치지 않는 격자 칸을 아래층부터 차례로 채운다) ───

        private int packCellsX, packCellsZ;
        private float packSpacing;
        private int packNext;               // 이번 스폰에서 지금까지 배정한 칸 수
        private readonly List<Vector2Int> packSlots = new List<Vector2Int>();   // 채울 순서대로의 (칸 번호, 층)

        // 정해 둔 봉우리 높이를 넘지 않게 칸 간격을 정하고, 자리마다 쌓일 높이를 나눈다.
        private void PreparePacking(int total)
        {
            Vector3 box = containerArea.lossyScale;
            float unevenness = settings.SurfaceUnevenness;
            Vector2 noiseOffset = new Vector2(UnityEngine.Random.Range(0f, 100f), UnityEngine.Random.Range(0f, 100f));
            packSpacing = Mathf.Max(0.01f, settings.PackSpacing);
            while (true)
            {
                packCellsX = Mathf.Max(1, Mathf.FloorToInt(box.x / packSpacing));
                packCellsZ = Mathf.Max(1, Mathf.FloorToInt(box.z / packSpacing));
                int[] counts = ColumnCounts(total, unevenness, noiseOffset);
                float highest = Mathf.Max(counts) * packSpacing * LayerRatio;
                if (highest <= settings.BackRightHeight * (1f + unevenness * 0.5f) || packSpacing <= 0.011f)
                {
                    BuildSlots(counts);
                    break;
                }
                packSpacing *= 0.97f;
            }
            packNext = 0;
        }

        // 칸 기둥마다 쌓을 개수. 냄비가 없는 오른쪽 안쪽 모서리가 가장 높고, 오른쪽 바깥 모서리가 그다음이며,
        // 왼쪽으로 갈수록 최저 높이까지 낮아진다. 영역의 -X가 플레이어의 오른쪽, -Z가 안쪽이다.
        private int[] ColumnCounts(int total, float unevenness, Vector2 noiseOffset)
        {
            int cells = packCellsX * packCellsZ;
            var weights = new float[cells];
            float sum = 0f;
            for (int i = 0; i < cells; i++)
            {
                int cx = i % packCellsX;
                int cz = i / packCellsX;
                float right = 1f - (cx + 0.5f) / packCellsX;
                float front = (cz + 0.5f) / packCellsZ;
                float peak = Mathf.Lerp(settings.BackRightHeight, settings.FrontRightHeight, front);
                float height = Mathf.Lerp(settings.LowHeight, peak, Mathf.SmoothStep(0f, 1f, right));

                float noise = Mathf.PerlinNoise(noiseOffset.x + cx * packSpacing * SurfaceFrequency,
                    noiseOffset.y + cz * packSpacing * SurfaceFrequency);
                // 펄린 값은 0.5 근처에 몰리므로 차이를 키운 뒤 쓴다.
                weights[i] = height * (1f + unevenness * Mathf.Clamp((noise - 0.5f) * 3f, -1f, 1f));
                sum += weights[i];
            }

            // 누적값을 반올림해 나누면 칸별 개수의 합이 정확히 total 이 된다.
            var counts = new int[cells];
            float accumulated = 0f;
            int assigned = 0;
            for (int i = 0; i < cells; i++)
            {
                accumulated += weights[i];
                int upTo = i == cells - 1 ? total : Mathf.RoundToInt(total * accumulated / sum);
                counts[i] = upTo - assigned;
                assigned = upTo;
            }
            return counts;
        }

        // 모든 기둥이 같은 비율로 차오르게 순서를 정한다. 퍼낼 때는 거꾸로 빠지므로 능선 모양이 유지된 채 낮아진다.
        private void BuildSlots(int[] counts)
        {
            var ordered = new List<(float level, Vector2Int slot)>();
            for (int i = 0; i < counts.Length; i++)
                for (int layer = 0; layer < counts[i]; layer++)
                    ordered.Add(((layer + UnityEngine.Random.value) / counts[i], new Vector2Int(i, layer)));
            ordered.Sort((a, b) => a.level.CompareTo(b.level));

            packSlots.Clear();
            foreach (var entry in ordered) packSlots.Add(entry.slot);
        }

        private const float LayerRatio = 0.8f;   // 층 높이 = 칸 간격 × 이 값(알갱이가 윗층 틈에 살짝 파고든다)
        private const float SurfaceFrequency = 5f;   // 윗면 굴곡의 촘촘함(1m당 노이즈 주기 수)

        private Vector3 NextSlot()
        {
            Vector2Int slot = packSlots[packNext++];
            int cell = slot.x;
            int layer = slot.y;

            int cx = cell % packCellsX;
            int cz = cell / packCellsX;
            float half = packSpacing * 0.5f;
            float jitter = packSpacing * 0.12f;
            // 홀수 층은 반 칸 어긋나게 놓아 층이 맞물리게 한다.
            float shift = (layer & 1) == 1 ? half * 0.5f : 0f;

            Vector3 box = containerArea.lossyScale;
            float x = -box.x * 0.5f + half + cx * packSpacing + shift + UnityEngine.Random.Range(-jitter, jitter);
            float z = -box.z * 0.5f + half + cz * packSpacing + UnityEngine.Random.Range(-jitter, jitter);
            float y = -box.y * 0.5f + half + layer * packSpacing * LayerRatio;

            // 로컬 스케일은 이미 크기에 반영했으므로 TransformPoint 에는 스케일 없는 좌표를 넣는다.
            Vector3 local = new Vector3(x / box.x, y / box.y, z / box.z);
            return containerArea.TransformPoint(local);
        }

        private void ClearPieces()
        {
            scoopCarry = 0f;
            pendingSpawn = 0;
            foreach (var piece in pieces) pool.Release(piece);
            pieces.Clear();
        }

        // ─── 표시 갱신 ───────────────────────────────────────────────────────

        // 단계나 남은 초가 바뀔 때만 알린다(초 단위). 링과 현황판은 이 알림을 받아 갱신한다.
        private void RefreshDisplay()
        {
            int seconds = TimerSeconds;
            if (phase == shownPhase && seconds == shownSeconds) return;
            shownPhase = phase;
            shownSeconds = seconds;
            NotifyDisplayChanged();
        }

        // 기계를 조준하는 동안에만 월드 링을 보여 준다.
        // ─── 부품 조준 처리 ──────────────────────────────────────────────────

        private PlayerHands aimedHands;   // 마지막으로 조준 판정을 한 손. 호버 안내가 통을 들었는지 알려면 필요하다

        public bool CanInteractPart(PopperPartRole role, PlayerHands hands)
        {
            aimedHands = hands;
            switch (role)
            {
                case PopperPartRole.Pot: return phase == PopperPhase.Empty && (ready == null || !ready.IsWarmingUp) && HeldFilledCup(hands) != null;
                case PopperPartRole.Switch: return phase == PopperPhase.Loaded || phase == PopperPhase.Ready;
                case PopperPartRole.Inside: return phase == PopperPhase.Burnt || ScoopableBucket(hands) != null;
                default: return false;
            }
        }

        public bool InteractPart(PopperPartRole role, PlayerInteractor player, InteractKey key)
        {
            switch (role)
            {
                case PopperPartRole.Pot:
                    if (key != InteractKey.F) return false;
                    // 꺼져 있으면 이번 입력은 예열 시작에 쓰고, 컵은 손에 남는다.
                    if (ready != null && !ready.TryUse()) return true;
                    return TryLoad(HeldFilledCup(player.Hands));
                case PopperPartRole.Switch:
                    if (key == InteractKey.Click && SwitchLocked && phase == PopperPhase.Ready) return true;
                    return key == InteractKey.Click && StartWork();
                case PopperPartRole.Inside:
                    if (key == InteractKey.F) return TryScoop(ScoopableBucket(player.Hands));
                    return key == InteractKey.E && TryClean();
                default: return false;
            }
        }

        public string PartKeyHint(PopperPartRole role) => role switch
        {
            PopperPartRole.Pot => "F",
            PopperPartRole.Switch => "좌클릭",
            _ => ScoopableBucket(aimedHands) != null ? "F" : "E",
        };

        public string PartDescription(PopperPartRole role) => role switch
        {
            PopperPartRole.Pot => "옥수수 솥에 넣기",
            PopperPartRole.Switch => phase != PopperPhase.Ready ? "팝콘 튀기기"
                : SwitchLocked ? "지금은 주문 먼저!" : "Heat 전원 끄기",
            _ => ScoopableBucket(aimedHands) != null ? "누르고 있는 시간만큼 퍼담기"
                : "내부 청소",
        };

        // 손에 든 팝콘통이 아직 덜 찼고 퍼담을 팝콘이 있을 때만 돌려준다.
        private PopcornBucket ScoopableBucket(PlayerHands hands)
        {
            ItemInstance main = hands != null ? hands.Inventory.MainSlot : null;
            if (main == null || !CanScoop || !main.View.TryGetComponent(out PopcornBucket bucket)) return null;
            return !bucket.IsFilled && !bucket.IsBusy ? bucket : null;
        }

        private static CornCup HeldFilledCup(PlayerHands hands)
        {
            ItemInstance main = hands != null ? hands.Inventory.MainSlot : null;
            if (main == null || !main.View.TryGetComponent(out CornCup cup)) return null;
            return cup.IsFilled && !cup.IsBusy ? cup : null;
        }
    }
}
