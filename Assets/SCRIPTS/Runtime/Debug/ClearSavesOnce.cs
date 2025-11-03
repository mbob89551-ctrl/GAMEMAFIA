// Assets/Scripts/Runtime/Debug/ClearSavesOnce.cs
// Повесь один раз на любой объект в сцене (например, Canvas).
// При запуске удалит PlayerPrefs и самые частые файлы сохранений, выведет путь и самоуничтожится.
using System.IO;
using UnityEngine;

public class ClearSavesOnce : MonoBehaviour
{
    [Tooltip("Оставь true, чтобы очистка сработала при первом Play. Скрипт сам себя удалит после выполнения.")]
    public bool runOnStart = true;

    void Start()
    {
        if (!runOnStart) return;

        // 1) PlayerPrefs
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // 2) Частые файлы в persistentDataPath (подчищаем безопасно по маскам)
        var dir = Application.persistentDataPath;
        TryDeleteByMask(dir, "*.json");
        TryDeleteByMask(dir, "*.sav");
        TryDeleteByMask(dir, "player*.*");

        Debug.Log($"[Dev] Save cleared. persistentDataPath={dir}");

        // 3) Один раз выполнились — удаляем компонент
        Destroy(this);
    }

    private void TryDeleteByMask(string folder, string mask)
    {
        try
        {
            var files = Directory.GetFiles(folder, mask);
            foreach (var f in files) File.Delete(f);
        }
        catch { /* тихо игнорируем */ }
    }
}
