using UnityEngine;

[RequireComponent(typeof(Tile))]
public class Obstacle : MonoBehaviour
{
    public int hitPoints = 1; // 1 = tek eslesmede kaybolur, 2 = iki eslesmede kaybolur.
    public GameObject oneHitAppearance; // cani 1'e dusunce bu objenin sprite'ini alsin diye (orn. 1 canli obstacle prefab'i).

    public void TakeDamage()
    {
        hitPoints--;

        if (hitPoints == 1 && oneHitAppearance != null)
        {
            SpriteRenderer sourceRenderer = oneHitAppearance.GetComponent<SpriteRenderer>();
            if (sourceRenderer != null)
            {
                GetComponent<SpriteRenderer>().sprite = sourceRenderer.sprite;
            }
        }
    }

    public bool IsDestroyed()
    {
        return hitPoints <= 0;
    }
}
