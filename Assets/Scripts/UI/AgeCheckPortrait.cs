using CinemaRush.Customers;
using UnityEngine;
using UnityEngine.Rendering;

namespace CinemaRush.UI
{
    /// <summary>
    /// 신분증 사진. 맵에서 떨어진 곳의 촬영용 모델에 손님과 같은(또는 남의) 차림을 입혀 얼굴을 한 장 찍는다.
    /// </summary>
    public class AgeCheckPortrait : MonoBehaviour
    {
        [Tooltip("꺼 둔 카메라. Target Texture에 사진이 남는다")]
        [SerializeField] private Camera shotCamera;
        [Tooltip("손님 외형 후보마다 하나씩")]
        [SerializeField] private CustomerAppearance[] models;
        [Tooltip("models와 같은 순서의 머리 뼈")]
        [SerializeField] private Transform[] heads;
        [Tooltip("머리 뼈에서 본 조준점 높이(m)")]
        [SerializeField] private float aimHeight = 0.08f;
        [SerializeField, Min(0.1f)] private float distance = 1.2f;

        private void Awake()
        {
            foreach (var model in models) model.gameObject.SetActive(false);
        }

        /// <param name="someoneElse">true면 다른 사람을 찍는다.</param>
        public void Shoot(CustomerAppearance customer, bool someoneElse)
        {
            for (int i = 0; i < models.Length; i++)
            {
                var model = models[i];
                if (model.Look != customer.Look) continue;

                var outfit = customer.Current;
                if (someoneElse && model.TryRollLookalike(outfit, out var other)) outfit = other;

                model.gameObject.SetActive(true);
                model.Apply(outfit);

                Vector3 aim = heads[i].position + Vector3.up * aimHeight;
                Vector3 forward = model.transform.forward;
                shotCamera.transform.SetPositionAndRotation(aim + forward * distance, Quaternion.LookRotation(-forward));

                var request = new RenderPipeline.StandardRequest { destination = shotCamera.targetTexture };
                RenderPipeline.SubmitRenderRequest(shotCamera, request);
                model.gameObject.SetActive(false);
                return;
            }
            Debug.LogWarning($"AgeCheckPortrait: {customer.Look.name}의 촬영용 모델이 없습니다.", this);
        }
    }
}
