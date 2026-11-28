using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class FightBloodStains : MonoBehaviour
{
    private const int Capacity = 96;
    private const int GroundDecalOrder = 1;

    [SerializeField] private Sprite[] stains;
    [SerializeField] private Color tint = new Color(0.48f, 0.12f, 0.15f, 0.68f);

    private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>(Capacity);
    // Decal variation must never advance the battle's random sequence.
    private readonly System.Random random = new System.Random();
    private bool acceptingDeaths;
    private int nextIndex;

    public void BeginFight()
    {
        Clear();
        acceptingDeaths = true;
    }

    public void ShowAt(Vector3 position)
    {
        if (!acceptingDeaths || !isActiveAndEnabled || stains == null || stains.Length == 0) return;

        Sprite stain = stains[random.Next(stains.Length)];
        if (!stain) return;

        if (nextIndex == pool.Count)
        {
            var decal = new GameObject("BloodStain");
            decal.layer = gameObject.layer;
            decal.transform.SetParent(transform, false);
            var renderer = decal.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = GroundDecalOrder;
            pool.Add(renderer);
        }

        SpriteRenderer slot = pool[nextIndex];
        // Once the pool fills, recycle the oldest mark instead of growing without a bound.
        nextIndex = (nextIndex + 1) % Capacity;
        float angle = (float)random.NextDouble() * 360f;
        float scale = Mathf.Lerp(0.52f, 0.82f, (float)random.NextDouble());
        slot.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        slot.transform.localScale = Vector3.one * scale;
        slot.sprite = stain;
        slot.color = tint;
        slot.gameObject.SetActive(true);
    }

    public void Clear()
    {
        acceptingDeaths = false;
        nextIndex = 0;
        foreach (SpriteRenderer slot in pool)
        {
            if (slot) slot.gameObject.SetActive(false);
        }
    }

    private void OnDisable() => Clear();
}
