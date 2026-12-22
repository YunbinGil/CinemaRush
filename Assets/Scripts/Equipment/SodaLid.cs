using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>소다 뚜껑. 빈 소다 컵을 든 채 바라보고 [F]를 누르면 손의 컵에 덮인다. 반대 방향은 <see cref="SodaCup"/>이 처리한다.</summary>
    public class SodaLid : MonoBehaviour, ICombinable
    {
        public string CombineDescription => "컵에 뚜껑 덮기";

        public bool CanCombine(PlayerHands hands)
        {
            ItemInstance main = hands.Inventory.MainSlot;
            return main != null && main.View.TryGetComponent(out SodaCup cup) && !cup.HasLid;
        }

        public void Combine(PlayerHands hands)
        {
            SodaCup cup = hands.Inventory.MainSlot.View.GetComponent<SodaCup>();
            cup.AttachLid();
            hands.ChangeMainData(cup.SodaItem);
            gameObject.SetActive(false);   // Destroy는 프레임 끝에 일어나므로 그전에 조준에 걸리지 않게 끈다.
            transform.SetParent(null, true);   // 트레이에서 바로 빠지게 한다.
            Destroy(gameObject);
        }
    }
}
