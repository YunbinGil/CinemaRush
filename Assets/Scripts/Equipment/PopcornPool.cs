using UnityEngine;
using UnityEngine.Pool;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 팝콘 알갱이 오브젝트 풀. 조리가 끝날 때마다 수백 개를 만들고 없애지 않도록 재사용한다.
    /// 여러 팝퍼기가 한 풀을 같이 써도 된다.
    /// </summary>
    public class PopcornPool : MonoBehaviour
    {
        [SerializeField] private PopcornPiece piecePrefab;
        [Tooltip("꺼낸 알갱이가 놓이는 부모. 비워두면 이 오브젝트")]
        [SerializeField] private Transform container;
        [Tooltip("시작할 때 미리 만들어 둘 알갱이 수")]
        [SerializeField, Min(0)] private int prewarm = 150;
        [SerializeField, Min(1)] private int maxSize = 1000;

        private ObjectPool<PopcornPiece> pool;

        private void Awake()
        {
            if (container == null) container = transform;
            pool = new ObjectPool<PopcornPiece>(
                createFunc: () => Instantiate(piecePrefab, container),
                actionOnGet: piece => piece.gameObject.SetActive(true),
                actionOnRelease: piece => piece.gameObject.SetActive(false),
                actionOnDestroy: piece => { if (piece != null) Destroy(piece.gameObject); },
                collectionCheck: false,
                defaultCapacity: Mathf.Max(prewarm, 1),
                maxSize: maxSize);

            // 첫 조리 때 한꺼번에 생성하느라 프레임이 튀지 않도록 미리 만들어 둔다.
            var warm = new PopcornPiece[prewarm];
            for (int i = 0; i < prewarm; i++) warm[i] = pool.Get();
            for (int i = 0; i < prewarm; i++) pool.Release(warm[i]);
        }

        public PopcornPiece Get() => pool.Get();

        public void Release(PopcornPiece piece) => pool.Release(piece);
    }
}
