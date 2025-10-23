// =======================================================
// EquipmentDebugUI — простой список оружия из инвентаря игрока.
// Создаёт элементы (EquipmentItemUI) в Content ScrollView.
// Требуется для мини-экрана EQUIPMENT.
// =======================================================

using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using PandaMafia.Runtime.Player;
using PandaMafia.Data.Weapons;

#if TMP_PRESENT
using TMPro;
#endif

namespace PandaMafia.Runtime.UI.Equipment
{
    public class EquipmentDebugUI : MonoBehaviour
    {
        [Header("Ссылки")]
        [Tooltip("PlayerManager со сцены (Canvas/HUD/PANDA/PlayerManager).")]
        public PlayerManager playerManager;

        [Tooltip("Каталог WeaponData. Можно оставить пустым — возьмём из PlayerManager.")]
        public WeaponCatalog weaponCatalog;

        [Tooltip("Контейнер ScrollView: Scroll View/Viewport/Content.")]
        public RectTransform content;

        [Tooltip("Префаб элемента списка (с компонентом EquipmentItemUI).")]
        public EquipmentItemUI itemPrefab;

        [Header("Заголовок (опционально)")]
#if TMP_PRESENT
        public TMP_Text titleTmp;
#else
        public Text titleLegacy;
#endif

        private void OnEnable() => Refresh();
        private void Start()    => Refresh();

        public void Refresh()
        {
            // --- PlayerManager ---
            if (playerManager == null)
            {
#if UNITY_2023_1_OR_NEWER
                playerManager = FindFirstObjectByType<PlayerManager>();
#else
                playerManager = FindObjectOfType<PlayerManager>();
#endif
            }
            if (playerManager == null || playerManager.Player == null) return;

            var player = playerManager.Player;  // <-- НЕЛЬЗЯ писать "!player"

            // --- Catalog ---
            if (weaponCatalog == null)
                weaponCatalog = playerManager.weaponCatalog;

            if (weaponCatalog == null || content == null || itemPrefab == null)
                return;

            // Очистим контент
            foreach (Transform child in content)
                Destroy(child.gameObject);

            // Вытащим id из инвентаря игрока
            var ids = player.InventoryWeaponIds;  // список строковых id
            int count = ids != null ? ids.Count : 0;

            // Заголовок (опционально)
#if TMP_PRESENT
            if (titleTmp) titleTmp.text = $"Inventory ({count})";
#else
            if (titleLegacy) titleLegacy.text = $"Inventory ({count})";
#endif

            if (count == 0) return;

            // Создаём элементы
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                var w  = weaponCatalog.FindById(id);
                if (w == null) continue;

                var item = Instantiate(itemPrefab, content);
                item.Init(w, playerManager);
            }
        }
    }
}
