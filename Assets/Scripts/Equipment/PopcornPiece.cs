using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 팝콘 알갱이 하나. 솥에서 튀어 올라 포물선을 그리며 도착점에 떨어진다.
    /// 날아가는 동안에만 Update 가 돌도록 enabled 를 끈다(알갱이 수백 개가 매 프레임 돌지 않게).
    /// 물리 엔진 대신 포물선을 직접 계산해 기계 밖으로 새거나 서로 튕겨 흩어지지 않게 한다.
    /// </summary>
    public class PopcornPiece : MonoBehaviour
    {
        [SerializeField] private MeshRenderer meshRenderer;
        [Tooltip("모델 원본 상태에서 가장 긴 변의 길이(m). 이 값으로 요청한 크기에 맞게 스케일을 정한다")]
        [SerializeField, Min(0.001f)] private float nativeSize = 0.5f;

        private Vector3 start;
        private Vector3 end;
        private float peak;
        private float duration;
        private float popDuration;
        private float elapsed;
        private float scale;
        private Quaternion startRotation;
        private Vector3 spinAxis;
        private float spinDegrees;

        private void Awake()
        {
            if (meshRenderer == null) meshRenderer = GetComponentInChildren<MeshRenderer>();
            enabled = false;
        }

        /// <summary>알갱이의 가장 긴 변이 <paramref name="size"/>(m)가 되는 스케일.</summary>
        public float ScaleFor(float size) => size / nativeSize;

        /// <summary>
        /// <paramref name="from"/>에서 솟아 <paramref name="to"/>에 떨어지는 비행을 시작한다.
        /// <paramref name="peakHeight"/>는 두 지점을 잇는 직선 위로 솟는 높이(m).
        /// </summary>
        public void Launch(Vector3 from, Vector3 to, float peakHeight, float flightSeconds,
            float size, float popSeconds, Material material)
        {
            start = from;
            end = to;
            peak = Mathf.Max(0f, peakHeight);
            duration = Mathf.Max(0.05f, flightSeconds);
            popDuration = Mathf.Max(0.01f, popSeconds);
            scale = ScaleFor(size);
            elapsed = 0f;

            startRotation = Random.rotation;
            spinAxis = Random.onUnitSphere;
            spinDegrees = Random.Range(180f, 540f);

            transform.SetPositionAndRotation(from, startRotation);
            transform.localScale = Vector3.zero;
            if (meshRenderer != null) meshRenderer.sharedMaterial = material;
            enabled = true;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // 직선 이동에 포물선 높이를 더한다. 4t(1-t)는 중간(t=0.5)에서 1이 되는 곡선이다.
            Vector3 position = Vector3.Lerp(start, end, t);
            position.y += 4f * t * (1f - t) * peak;
            transform.SetPositionAndRotation(position,
                Quaternion.AngleAxis(spinDegrees * t, spinAxis) * startRotation);

            // 나타날 때 살짝 넘쳤다가 돌아오는 ease-out-back
            float p = Mathf.Clamp01(elapsed / popDuration);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float eased = 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
            transform.localScale = Vector3.one * (scale * eased);

            if (t >= 1f)
            {
                transform.position = end;
                transform.localScale = Vector3.one * scale;
                enabled = false;
            }
        }
    }
}
