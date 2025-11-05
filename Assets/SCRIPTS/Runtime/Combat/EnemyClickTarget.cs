// Assets/Scripts/Runtime/Combat/EnemyClickTarget.cs
using UnityEngine;

namespace PandaMafia.Runtime.Combat
{
    [RequireComponent(typeof(Collider2D))]
    public class EnemyClickTarget : MonoBehaviour
    {
        [SerializeField] private EnemyDummy enemy;        // назначь этот же объект
        [SerializeField] private GameObject selectionFx;  // необязательный визуальный маркер

        private static EnemyClickTarget _current;         // простая “подсветка” одной цели

        private void Reset()
        {
            enemy = GetComponent<EnemyDummy>();
        }

        private void OnMouseDown()
        {
            var bc = FindFirstObjectByType<BattleController>();
            if (bc == null || enemy == null) return;

            bc.SetEnemy(enemy);
            HighlightMe();
        }

        private void HighlightMe()
        {
            if (_current && _current.selectionFx) _current.selectionFx.SetActive(false);
            _current = this;
            if (selectionFx) selectionFx.SetActive(true);
        }
    }
}
