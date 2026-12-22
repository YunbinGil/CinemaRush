using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 튀김기 기름 수면. 바구니별 끓는 세기를 기름 셰이더(CinemaRush/FryerOil)에 넘긴다.
    /// 공용 머티리얼은 건드리지 않는다.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class FryerOil : MonoBehaviour
    {
        private static readonly int[] BoilIds = { Shader.PropertyToID("_Boil0"), Shader.PropertyToID("_Boil1") };

        private Renderer surface;
        private MaterialPropertyBlock block;

        /// <param name="slot">바구니 번호(0 또는 1).</param>
        /// <param name="center">끓는 중심(월드).</param>
        /// <param name="strength">0 = 잔잔함, 1 = 세게 끓음.</param>
        public void SetBoil(int slot, Vector3 center, float strength)
        {
            if (slot < 0 || slot >= BoilIds.Length) return;
            if (surface == null) surface = GetComponent<Renderer>();
            if (block == null) block = new MaterialPropertyBlock();

            surface.GetPropertyBlock(block);
            block.SetVector(BoilIds[slot], new Vector4(center.x, center.y, center.z, strength));
            surface.SetPropertyBlock(block);
        }
    }
}
