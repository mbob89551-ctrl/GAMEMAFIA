// =======================================================
// BattleHeroSpawner — спавнит боевой аватар из префаба,
// подставляет экипировку игрока на руки по WeaponData.
// Использует PlayerManager → PlayerData → WeaponCatalog.
// -------------------------------------------------------
// Требования к префабу героя:
//  - Корень: любой объект со SpriteRenderer для тела.
//  - Должны быть дочерние объекты с именами:
//      "RightHand" (SpriteRenderer) — спрайт оружия в правой руке
//      "LeftHand"  (SpriteRenderer) — спрайт оружия в левой руке
// Если спрайта/руки нет — просто предупреждение в лог.
// =======================================================
using UnityEngine;
using PandaMafia.Runtime.Player;
using PandaMafia.Data.Weapons;

namespace PandaMafia.Runtime.Combat
{
    public class BattleHeroSpawner : MonoBehaviour
    {
        [Header("Что спавним и куда")]
        [SerializeField] private GameObject heroPrefab;  // префаб твоего персонажа (бывший PLAYER)
        [SerializeField] private Transform  spawnPoint;  // точка появления (пустышка на сцене)
        [SerializeField] private bool       faceRight = true; // смотреть вправо (флип по X, если нужно)

        // кэш: кого заспавнили
        private GameObject _spawned;

        private PlayerManager _pm;

        private void Awake()
        {
#if UNITY_2023_1_OR_NEWER
            _pm = FindFirstObjectByType<PlayerManager>();
#else
            _pm = FindObjectOfType<PlayerManager>();
#endif
            if (heroPrefab == null)
            {
                Debug.LogError("[BattleHeroSpawner] Не назначен heroPrefab.");
                return;
            }

            // спавн
            var parent = spawnPoint != null ? spawnPoint : transform;
            _spawned = Instantiate(heroPrefab, parent.position, parent.rotation, parent);
            if (!faceRight)
            {
                var ls = _spawned.transform.localScale;
                ls.x = Mathf.Abs(ls.x) * -1f;
                _spawned.transform.localScale = ls;
            }

            ApplyEquippedSprites();
        }

        /// <summary>
        /// Подставляем спрайты оружия на руки из экипа игрока.
        /// </summary>
        public void ApplyEquippedSprites()
        {
            if (_spawned == null) return;

            // найдём рендеры рук
            var rightSR = FindChildSprite(_spawned.transform, "RightHand");
            var leftSR  = FindChildSprite(_spawned.transform, "LeftHand");

            WeaponData right = null;
            WeaponData left  = null;

            if (_pm != null && _pm.Player != null && _pm.weaponCatalog != null)
            {
                right = _pm.Player.GetEquippedRight(_pm.weaponCatalog);
                left  = _pm.Player.GetEquippedLeft (_pm.weaponCatalog);
            }

            // если нет PlayerManager — можно подставить что-то по умолчанию (опционально)

            // Правоая рука
            if (rightSR != null)
            {
                var sprite = right != null ? right.rightHandSprite : null;
                rightSR.sprite = sprite;
                rightSR.enabled = (sprite != null);
            }
            else
            {
                Debug.LogWarning("[BattleHeroSpawner] Не найден SpriteRenderer \"RightHand\" в префабе героя.");
            }

            // Левая рука
            if (leftSR != null)
            {
                // если двуручное и спрайт один — обычно используем rightHandSprite
                Sprite sprite = null;
                if (left != null)
                    sprite = (left.leftHandSprite != null) ? left.leftHandSprite : left.rightHandSprite;

                leftSR.sprite = sprite;
                leftSR.enabled = (sprite != null);
            }
            else
            {
                Debug.LogWarning("[BattleHeroSpawner] Не найден SpriteRenderer \"LeftHand\" в префабе героя.");
            }
        }

        private SpriteRenderer FindChildSprite(Transform root, string childName)
        {
            var t = root.Find(childName);
            if (t == null) return null;
            return t.GetComponent<SpriteRenderer>();
        }
    }
}
