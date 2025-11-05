// =======================================================
// BattleAvatarBinder — подтягивает внешний вид героя из PlayerManager
// и применяет его к спрайтам на боевой сцене.
// =======================================================
using UnityEngine;
using PandaMafia.Runtime.Player;
using PandaMafia.Data.Weapons;

namespace PandaMafia.Runtime.Combat
{
    public class BattleAvatarBinder : MonoBehaviour
    {
        [Header("SpriteRenderers боевой сцены")]
        [SerializeField] private SpriteRenderer rightHandRenderer;
        [SerializeField] private SpriteRenderer leftHandRenderer;

        private void Start()
        {
#if UNITY_2023_1_OR_NEWER
            var pm = FindFirstObjectByType<PlayerManager>();
#else
            var pm = FindObjectOfType<PlayerManager>();
#endif
            if (pm == null || pm.Player == null || pm.weaponCatalog == null) return;

            var right = pm.Player.GetEquippedRight(pm.weaponCatalog);
            var left  = pm.Player.GetEquippedLeft (pm.weaponCatalog);

            ApplyWeaponSprite(rightHandRenderer, right, true);
            ApplyWeaponSprite(leftHandRenderer,  left,  false);
        }

        private static void ApplyWeaponSprite(SpriteRenderer rend, WeaponData w, bool isRight)
        {
            if (!rend) return;
            if (w == null)
            {
                rend.sprite = null;
                rend.enabled = false;
                return;
            }

            var sprite = isRight ? w.rightHandSprite : w.leftHandSprite;
            rend.sprite = sprite;
            rend.enabled = sprite != null;
        }
    }
}
