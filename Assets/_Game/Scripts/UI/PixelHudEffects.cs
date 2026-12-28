using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PixelHudEffects : MonoBehaviour
{
    [Serializable] public class Box { public int x,y,w,h; }
    [Serializable] public class Frame { public Box frame; }
    [Serializable] public class Timing { public int fps,frames; }
    [Serializable] public class Meta { public Box size; public Timing pixelfx; }
    [Serializable] public class Sheet { public Frame[] frames; public Meta meta; }

    class Strip
    {
        public readonly Texture2D texture;
        public readonly Sheet sheet;
        public Strip(string name)
        {
            string path = "HudFX/" + name;
            texture = Resources.Load<Texture2D>(path);
            sheet = JsonUtility.FromJson<Sheet>(Resources.Load<TextAsset>(path).text);
        }
        public bool Draw(RawImage image, float time)
        {
            int i = Mathf.FloorToInt(time * sheet.meta.pixelfx.fps);
            if (i >= sheet.frames.Length) return false;
            var r = sheet.frames[i].frame;
            float w = sheet.meta.size.w, h = sheet.meta.size.h;
            image.texture = texture;
            image.uvRect = new Rect(r.x/w, 1-(r.y+r.h)/h,r.w/w,r.h/h);
            image.enabled = true;
            return true;
        }
    }

    readonly Queue<int> milestones = new Queue<int>();
    Strip[] combos;
    RawImage badge;
    PixelBar bar;
    Vector2 restingPosition;
    float hitTime, badgeTime;
    int kills, playing = -1, previousHp = -1;
    bool hit;

    public void Setup(PixelBar hp)
    {
        bar = hp;
        restingPosition = ((RectTransform)hp.transform).anchoredPosition;
        combos = new[]{new Strip("Combo_10"),new Strip("Combo_20"),new Strip("Combo_30")};
        badge = Graphic<RawImage>("Combo",hp.GetComponentInParent<Canvas>().rootCanvas.transform);
        var rect = badge.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-16,-16);
        rect.sizeDelta = new Vector2(208,100)*GothicUIKit.UnitsPerPixel;
    }
    static T Graphic<T>(string name, Transform parent) where T : Graphic
    {
        var obj = new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T));
        obj.transform.SetParent(parent,false);
        var g = obj.GetComponent<T>(); g.raycastTarget = false; g.enabled = false;
        return g;
    }
    void OnEnable() => EnemyBase.Killed += Kill;
    void OnDisable() => EnemyBase.Killed -= Kill;
    void Kill()
    {
        kills++;
        if(kills==10 || kills==20 || kills==30) milestones.Enqueue(kills/10-1);
    }
    public void Health(int current,int max)
    {
        if(previousHp >= 0 && current < previousHp)
        {
            kills=0; milestones.Clear(); playing=-1; badge.enabled=false;
            hit=true; hitTime=0;
        }
        previousHp=current;
    }
    void Update()
    {
        if(playing<0 && milestones.Count>0){playing=milestones.Dequeue();badgeTime=0;}
        if(playing>=0)
        {
            if(!combos[playing].Draw(badge,badgeTime)){playing=-1;badge.enabled=false;}
            badgeTime+=Time.unscaledDeltaTime;
        }
        if(!hit) return;
        // A short shake in whole pixels; the bar itself shows what was lost.
        hitTime+=Time.unscaledDeltaTime;
        float reach=Mathf.Max(0,1-hitTime/.25f)*4;
        ((RectTransform)bar.transform).anchoredPosition=restingPosition+Vector2.right*Mathf.Round(Mathf.Sin(hitTime*85)*reach/2)*2;
        if(hitTime>=.25f){hit=false;((RectTransform)bar.transform).anchoredPosition=restingPosition;}
    }
}
