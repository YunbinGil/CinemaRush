using CinemaRush.Interaction;
using TMPro;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>적외선 온도계. 손에 들고 [좌클릭]하면 레이저를 쏘고, 서 있는 상영관의 온도를 잠깐 액정에 띄운다.</summary>
    public class Thermometer : MonoBehaviour, IHeldUsable, ICarryable, IHandOffset
    {
        private const string NoReading = "--.-";

        [SerializeField] private TMP_Text display;
        [Tooltip("켜진 화면(백라이트, 글자, 주변을 비추는 약한 빛). 측정하면 잠깐 켜지고, 꺼지면 빈 액정만 남는다")]
        [SerializeField] private GameObject screen;
        [SerializeField] private LineRenderer laser;
        [Tooltip("레이저가 나오는 곳")]
        [SerializeField] private Transform muzzle;
        [Tooltip("손을 옮기는 값(손 위치 기준). 손잡이를 쥐게 한다")]
        [SerializeField] private Vector3 handOffset;

        private ScreeningCheckManager checks;
        private Transform view;
        private float laserLeft;
        private float screenLeft;

        public Vector3 HandOffset => handOffset;
        public InteractKey UseKey => InteractKey.Click;

        private void Awake()
        {
            checks = FindAnyObjectByType<ScreeningCheckManager>();
            laser.enabled = false;
            screen.SetActive(false);
        }

        // 서브 칸으로 넘기면 레이저와 화면도 끈다. 꺼지는 중에는 자식을 끌 수 없어 다시 켜질 때 끈다.
        private void OnEnable() => screen.SetActive(false);

        private void OnDisable()
        {
            StopLaser();
            screenLeft = 0f;
        }

        public void Use(Transform viewer)
        {
            if (checks == null) return;

            display.text = checks.TryMeasure(viewer.position, out float temperature) ? temperature.ToString("0.0") : NoReading;

            view = viewer;
            laserLeft = checks.Settings.LaserSeconds;
            laser.enabled = true;
            screenLeft = checks.Settings.ScreenSeconds;
            screen.SetActive(screenLeft > 0f);
        }

        public void OnPicked() { }

        public void OnDropped() => StopLaser();

        private void LateUpdate()
        {
            if (screenLeft > 0f)
            {
                screenLeft -= Time.deltaTime;
                if (screenLeft <= 0f) screen.SetActive(false);
            }

            if (laserLeft <= 0f) return;
            laserLeft -= Time.deltaTime;
            if (laserLeft <= 0f)
            {
                StopLaser();
                return;
            }
            // 시점을 돌려도 레이저가 늘 화면 가운데를 가리키도록 매번 다시 조준한다.
            var aim = new Ray(view.position, view.forward);
            float range = checks.Settings.LaserRange;
            laser.SetPosition(0, muzzle.position);
            laser.SetPosition(1, Physics.Raycast(aim, out RaycastHit hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point : aim.GetPoint(range));
        }

        private void StopLaser()
        {
            laserLeft = 0f;
            laser.enabled = false;
        }
    }
}
