// Assets/Scripts/Runtime/Combat/BattleSceneBootstrap.cs
using UnityEngine;
using PandaMafia.Runtime.Player;

namespace PandaMafia.Runtime.Combat
{
    public class BattleSceneBootstrap : MonoBehaviour
    {
        [Header("Ссылки на сцену/префабы")]
        [SerializeField] private Transform       playerSpawn;      // точка появления героя
        [SerializeField] private HeroBattleAvatar heroPrefab;      // префаб аватара героя
        [SerializeField] private Transform       enemySpawn;       // точка врага (опц.)
        [SerializeField] private EnemyDummy      enemyPrefab;      // префаб врага (опц.)
        [SerializeField] private BattleController battleController;

        private void Start()
        {
            var pm = FindFirstObjectByType<PlayerManager>();
            if (pm == null)
            {
                Debug.LogWarning("[BattleSceneBootstrap] PlayerManager не найден — герой появится без экипа.");
            }

            // 1) Герой
            if (heroPrefab && playerSpawn)
            {
                var hero = Instantiate(heroPrefab, playerSpawn.position, playerSpawn.rotation);
                if (pm) hero.BindFrom(pm);
            }

            // 2) Враг
            EnemyDummy enemy = FindFirstObjectByType<EnemyDummy>();
            if (enemy == null && enemyPrefab && enemySpawn)
            {
                enemy = Instantiate(enemyPrefab, enemySpawn.position, enemySpawn.rotation);
            }

            // 3) Передаём врага в контроллер боя
            if (battleController && enemy)
            {
                battleController.SetEnemy(enemy);
            }
        }
    }
}
