// Assets/Scripts/Runtime/Combat/HeroBattleAvatar.cs
using UnityEngine;
using PandaMafia.Data.Weapons;
using PandaMafia.Runtime.Player;

namespace PandaMafia.Runtime.Combat
{
    /// Простой боевой аватар: тело + 2 спрайта оружия (UI-позиции).
    /// Спрайт тела задаёшь в инспекторе, оружие подхватывается из PlayerManager.
    public class HeroBattleAvatar : MonoBehaviour
    {
        [Header("Renderers (назначь в инспекторе)")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer rightWeapon;
        [SerializeField] private SpriteRenderer leftWeapon;

        [Header("Опции")]
        [SerializeField] private bool mirrorLeftWeaponX = true;

        /// Привязка к PlayerManager => подхватываем экип.
        public void BindFrom(PlayerManager pm)
        {
            if (pm == null || pm.Player == null || pm.weaponCatalog == null)
            {
                Debug.LogWarning("[HeroBattleAvatar] PlayerManager или Player пустой.");
                ClearWeapons();
                return;
            }

            WeaponData r = pm.Player.GetEquippedRight(pm.weaponCatalog);
            WeaponData l = pm.Player.GetEquippedLeft (pm.weaponCatalog);

            if (rightWeapon)
                rightWeapon.sprite = r ? (r.rightHandSprite ? r.rightHandSprite : r.icon) : null;

            if (leftWeapon)
            {
                var sprite = l ? (l.leftHandSprite ? l.leftHandSprite : l.icon) : null;
                leftWeapon.sprite = sprite;
                if (mirrorLeftWeaponX && leftWeapon)
                    leftWeapon.flipX = true;
            }
        }

        public void ClearWeapons()
        {
            if (rightWeapon) rightWeapon.sprite = null;
            if (leftWeapon)  leftWeapon.sprite  = null;
        }

        // на будущее: можно добавить обновление поз, смену скинов и т.п.
    }
}
