using System.Collections.Generic;
using TMPro;
using UnityEngine;

// วางบน Prefab "Shield" (ลูกของ Ballot). Aura / Label ปรับหน้าตาได้ใน Prefab โดยตรง
public class ShieldController : MonoBehaviour
{
    [SerializeField] private GameObject aura;
    [SerializeField] private TMP_Text label;
    [SerializeField, Min(0.1f)] private float hitProtection = 1.25f;
    [SerializeField, Min(0.01f)] private float flickerInterval = 0.1f;

    private readonly List<Collider2D> disabledColliders = new();
    private SpriteRenderer[] sprites;
    private float shieldEnd;
    private float safeEnd;

    public bool IsProtected => Time.time < safeEnd;

    private void Awake()
    {
        sprites = transform.parent.GetComponentsInChildren<SpriteRenderer>();
        aura.SetActive(false);
        label.gameObject.SetActive(false);
    }

    public void Activate(float duration)
    {
        shieldEnd = Mathf.Max(shieldEnd, Time.time + Mathf.Max(0f, duration));
    }

    // true = โล่กันการชนไว้ให้
    public bool TryAbsorb()
    {
        if (Time.time >= shieldEnd) return false;

        shieldEnd = 0f;
        safeEnd = Time.time + hitProtection;
        foreach (var c in transform.parent.GetComponentsInChildren<Collider2D>())
        {
            if (!c.enabled) continue;
            c.enabled = false;
            disabledColliders.Add(c);
        }
        return true;
    }

    private void Update()
    {
        float shield = shieldEnd - Time.time;
        float safe = safeEnd - Time.time;
        bool hit = safe > 0f;

        if (!hit && disabledColliders.Count > 0) EndProtection();

        bool visible = true;
        if (hit)
        {
            visible = (int)((hitProtection - safe) / flickerInterval) % 2 == 0;
            foreach (var s in sprites) s.enabled = visible;
        }

        bool active = shield > 0f || hit;
        aura.SetActive(shield > 0f || (hit && visible));
        label.gameObject.SetActive(active);
        if (active)
            label.text = shield > 0f ? $"SHIELD {shield:F1}s" : $"SAFE {safe:F1}s";
    }

    private void EndProtection()
    {
        foreach (var c in disabledColliders) c.enabled = true;
        disabledColliders.Clear();
        foreach (var s in sprites) s.enabled = true;
    }
}
