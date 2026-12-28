using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A shared pixel silhouette behind the animated bolt. Independent of its damage events.
internal sealed class StormFlash
{
    private readonly List<SpriteRenderer> slots = new List<SpriteRenderer>();
    private Sprite sprite;
    private int sequence;
    public static float Height(bool awakened) => awakened ? 4.8f : 3.6f;

    public IEnumerator Play(Vector3 point, bool awakened)
    {
        SpriteRenderer flash = null;
        foreach (var slot in slots)
            if (slot != null && !slot.enabled) { flash = slot; break; }
        if (flash == null)
        {
            if (slots.Count >= 10) yield break;
            if (sprite == null) sprite = Draw();
            flash = new GameObject("Storm Fork").AddComponent<SpriteRenderer>();
            flash.sprite = sprite;
            flash.sortingLayerName = "Gun";
            flash.sortingOrder = 89;
            slots.Add(flash);
        }
        flash.enabled = true;
        flash.transform.position = point;
        flash.flipX = (++sequence & 1) == 0;
        flash.transform.localScale = new Vector3(awakened ? 1.08f : 0.8f, Height(awakened) / 4.5f, 1f);
        float duration = awakened ? 0.36f : 0.29f;
        float t = 0;
        while (t < duration)
        {
            if (GameManager.AllowsGameplay)
            {
                float alpha = t < 0.035f ? 0.48f : t < 0.1f ? 1f : t < 0.14f ? 0.34f :
                    0.8f * Mathf.InverseLerp(duration, 0.14f, t);
                flash.color = new Color(1, 1, 1, alpha);
                t += Time.deltaTime;
            }
            yield return null;
        }
        flash.enabled = false;
    }

    private static Sprite Draw()
    {
        const int w = 112, h = 160;
        var pixels = new Color32[w * h];
        void Dot(int x, int y, int power)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            int index = y * w + x;
            if (pixels[index].a >= power) return;
            pixels[index] = power == 255 ? new Color32(255, 255, 236, 255) :
                power >= 200 ? new Color32(116, 242, 255, (byte)power) :
                new Color32(87, 119, 255, (byte)power);
        }
        void Arc(int size, params int[] path)
        {
            for (int i = 2; i < path.Length; i += 2)
            {
                int x = path[i-2], y = path[i-1], dx = path[i]-x, dy = path[i+1]-y;
                int n = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                for (int k = 0; k <= n; k++)
                {
                    int u = x + k*dx/n, v = y + k*dy/n;
                    for (int a = -size; a <= size; a++)
                    for (int b = -size; b <= size; b++)
                    {
                        int d = a*a + b*b;
                        if (d <= size*size) Dot(u+a, v+b, d == 0 ? 255 : d <= size/2 ? 218 : 115/d);
                    }
                }
            }
        }
        // Broken ground flare and reflected light.
        for (int y = -9; y <= 9; y++)
        for (int x = -41; x <= 41; x++)
        {
            float r = x*x/1681f + y*y/81f;
            if (r < 1) Dot(56+x, 10+y, (int)(142*(1-r)));
        }
        Arc(4, 56,10, 61,31, 52,27, 65,59, 54,55, 68,88, 52,80, 62,115, 56,110, 69,159);
        Arc(2, 59,96, 37,113, 40,101, 20,119, 13,118, 4,130);
        Arc(1, 37,113, 31,132, 34,128, 29,146);
        Arc(2, 64,58, 81,79, 80,68, 94,91, 101,92, 106,105);
        Arc(1, 81,79, 87,98, 83,94, 92,119);
        Arc(2, 55,29, 39,51, 39,43, 24,65, 17,64);
        Arc(2, 14,10, 38,13, 55,10, 77,12, 99,10);
        Arc(2, 33,4, 56,8, 80,5);
        Arc(1, 29,10, 19,23, 21,16, 8,27);
        Arc(1, 74,11, 88,25, 86,18, 101,32);
        var texture = new Texture2D(w,h,TextureFormat.RGBA32,false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        return Sprite.Create(texture, new Rect(0,0,w,h), new Vector2(0.5f,10f/h),32,0,SpriteMeshType.FullRect);
    }

    public void Hide()
    {
        foreach (var slot in slots) if (slot != null) slot.enabled = false;
    }

    public void Dispose()
    {
        foreach (var slot in slots) if (slot != null) Object.Destroy(slot.gameObject);
        if (sprite == null) return;
        Object.Destroy(sprite.texture);
        Object.Destroy(sprite);
    }
}
