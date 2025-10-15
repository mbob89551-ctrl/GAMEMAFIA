using UnityEngine;

[ExecuteAlways]
public class FitBackgroundToCamera : MonoBehaviour
{
    public SpriteRenderer background;

    void LateUpdate()
    {
        if (background == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        // Получаем видимую область камеры
        float worldHeight = cam.orthographicSize * 2f;
        float worldWidth = worldHeight * cam.aspect;

        // Размер спрайта
        float spriteWidth = background.sprite.bounds.size.x;
        float spriteHeight = background.sprite.bounds.size.y;

        // Подгоняем масштаб
        float scaleX = worldWidth / spriteWidth;
        float scaleY = worldHeight / spriteHeight;

        background.transform.localScale = new Vector3(scaleX, scaleY, 1);
    }
}
