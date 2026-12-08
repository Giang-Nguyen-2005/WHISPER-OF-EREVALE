using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class CampaignBossImporter
{
    private const string Art = "Assets/_Game/Art/Bosses/";
    private const string Data = "Assets/_Game/Data/Encounter/";
    private const string Anim = "Assets/_Game/Animation/Vfx/CampaignBosses";
    private const string Prefabs = "Assets/_Game/Prefabs/Encounter/";
    public class Spec { public string folder, prefix, title; public CampaignBoss.Kind kind; public int hp; public float speed; }
    public static readonly Spec[] Specs = {
        new Spec { folder="blight-matriarch",prefix="BlightMatriarch",title="BLIGHT MATRIARCH",kind=CampaignBoss.Kind.Blight,hp=2800,speed=1.4f },
        new Spec { folder="rime-bastion",prefix="RimeBastion",title="RIME BASTION",kind=CampaignBoss.Kind.Rime,hp=3200,speed=1.05f },
        new Spec { folder="eclipse-archon",prefix="EclipseArchon",title="ECLIPSE ARCHON",kind=CampaignBoss.Kind.Eclipse,hp=3600,speed=1.3f }
    };
    [Serializable] private class Box { public int x,y,w,h; }
    [Serializable] private class Point { public float x,y; }
    [Serializable] private class Frame { public Box rect; }
    [Serializable] private class Row { public string direction; public Frame[] frames; }
    [Serializable] private class Ellipse { public float radiusX,radiusY; }
    [Serializable] private class Sheet {
        public string name,image,phase2Image; public int frameCount,fps,ppu,impactFrame;
        public Box frameSize,sheet; public Point pivot,startAnchor,endAnchor; public bool loop; public Row[] rows; public Frame[] frames; public Ellipse groundEllipse;
    }
    public static void Import(ObjectPooler pool)
    {
        Folder(Anim);
        string vfxPath=Data+"CampaignBossVfx.asset";
        var effects=AssetDatabase.LoadAssetAtPath<SkillVfxLibrary>(vfxPath);
        if(effects==null){effects=ScriptableObject.CreateInstance<SkillVfxLibrary>();AssetDatabase.CreateAsset(effects,vfxPath);}
        var entries=new List<SkillVfxLibrary.Entry>();
        foreach(var spec in Specs)
        {
            var clips=new List<BossAnimationLibrary.Clip>();
            foreach(string file in Directory.GetFiles(Art+spec.folder,"*.json").OrderBy(p=>p))
            {
                var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(file)); if(sheet.frameCount<1)continue;
                if(sheet.ppu!=32 || sheet.pivot==null || sheet.fps<1)throw new InvalidDataException("Invalid boss metadata "+file);
                if(sheet.rows!=null && sheet.rows.Length==4)
                {
                    string[] dirs={"South","North","East","West"};
                    var groups=dirs.Select(d=>sheet.rows.Single(r=>r.direction==d).frames).ToArray();
                    var body=Slice(spec.folder,sheet.image,sheet,groups);
                    var alternate=!string.IsNullOrEmpty(sheet.phase2Image)?Slice(spec.folder,sheet.phase2Image,sheet,groups):null;
                    clips.Add(new BossAnimationLibrary.Clip {name=sheet.name.Substring(spec.prefix.Length+1),fps=sheet.fps,frameCount=sheet.frameCount,impactFrame=sheet.impactFrame,loop=sheet.loop,
                        directions=Enumerable.Range(0,4).Select(i=>new BossAnimationLibrary.Facing {core=body[i],phase2=alternate!=null?alternate[i]:Array.Empty<Sprite>(),enraged=Array.Empty<Sprite>()}).ToArray()});
                }
                else entries.Add(ImportEffect(spec,sheet,pool));
            }
            string path=Data+spec.prefix+"Animations.asset";
            var library=AssetDatabase.LoadAssetAtPath<BossAnimationLibrary>(path);
            if(library==null){library=ScriptableObject.CreateInstance<BossAnimationLibrary>();AssetDatabase.CreateAsset(library,path);}
            library.clips=clips.ToArray();EditorUtility.SetDirty(library);
            MakeBoss(spec,library,effects,pool);
        }
        effects.entries=entries.ToArray();EditorUtility.SetDirty(effects);
        MakeBrood(pool);EditorUtility.SetDirty(pool);AssetDatabase.SaveAssets();
        Debug.Log("CAMPAIGN_BOSSES_IMPORTED bosses=3 bodyClips=27 vfx="+entries.Count+" phase2=full_sheets");
    }
    private static void MakeBoss(Spec spec,BossAnimationLibrary library,SkillVfxLibrary effects,ObjectPooler pool)
    {
        var template=pool.pools.Single(p=>p.tag=="Boss_MireWarden").prefab;
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>(Data+spec.prefix+".asset");
        if(data==null){data=UnityEngine.Object.Instantiate(template.GetComponent<BossEnemy>().data);AssetDatabase.CreateAsset(data,Data+spec.prefix+".asset");}
        data.actorName=spec.title;data.maxHealth=spec.hp;data.baseSpeed=spec.speed;EditorUtility.SetDirty(data);
        var root=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(template));
        try {
            UnityEngine.Object.DestroyImmediate(root.GetComponent<BossVisualDriver>());UnityEngine.Object.DestroyImmediate(root.GetComponent<BossEnemy>());
            var boss=root.AddComponent<CampaignBoss>();boss.data=data;boss.kind=spec.kind;boss.title=spec.title;boss.prefix=spec.prefix;boss.effects=effects;
            var serialized=new SerializedObject(boss);serialized.FindProperty("experienceReward").intValue=100;serialized.ApplyModifiedPropertiesWithoutUndo();
            var driver=root.AddComponent<BossVisualDriver>();driver.library=library;driver.core=root.GetComponent<SpriteRenderer>();driver.core.sprite=library.Get("Idle").directions[0].core[0];
            driver.enraged=root.transform.Find("Mire Warden Enraged").GetComponent<SpriteRenderer>();driver.slam=root.transform.Find("Mire Warden Slam").GetComponent<SpriteRenderer>();
            driver.enraged.enabled=driver.slam.enabled=false;root.name=spec.prefix;
            PrefabUtility.SaveAsPrefabAsset(root,Prefabs+spec.prefix+".prefab");
        } finally {PrefabUtility.UnloadPrefabContents(root);}
        Pool(pool,"Boss_"+spec.prefix,AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+spec.prefix+".prefab"),1,1);
    }
    private static SkillVfxLibrary.Entry ImportEffect(Spec spec,Sheet sheet,ObjectPooler pool)
    {
        var frames=Slice(spec.folder,sheet.image,sheet,new[]{sheet.frames})[0];
        string clipPath=Anim+"/"+sheet.name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,clipPath);}
        clip.name=sheet.name;clip.frameRate=sheet.fps;
        AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),frames.Select((s,i)=>new ObjectReferenceKeyframe{time=(float)i/sheet.fps,value=s}).ToArray());
        float duration=(float)sheet.frameCount/sheet.fps;
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.startTime=0;settings.stopTime=duration;settings.loopTime=sheet.loop;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AnimationUtility.SetAnimationEvents(clip,sheet.loop?Array.Empty<AnimationEvent>():new[]{new AnimationEvent{time=(float)sheet.impactFrame/sheet.fps,functionName="Impact"},new AnimationEvent{time=duration-0.0001f,functionName="Complete"}});
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Anim+"/"+sheet.name+".controller");
        if(controller==null){controller=AnimatorController.CreateAnimatorControllerAtPath(Anim+"/"+sheet.name+".controller");controller.AddMotion(clip);foreach(string p in new[]{"Attack","Hurt","Death"})controller.AddParameter(p,AnimatorControllerParameterType.Trigger);controller.AddParameter("InputX",AnimatorControllerParameterType.Float);controller.AddParameter("InputY",AnimatorControllerParameterType.Float);}
        var root=new GameObject(sheet.name,typeof(SpriteRenderer),typeof(Animator),typeof(VongAmEffect));
        try {
            var sprite=root.GetComponent<SpriteRenderer>();sprite.sprite=frames[0];sprite.sharedMaterial=Core; sprite.sortingLayerName="Default";sprite.sortingOrder=sheet.groundEllipse!=null?18:70;
            root.GetComponent<Animator>().runtimeAnimatorController=controller;root.GetComponent<VongAmEffect>().Configure(duration,sheet.fps,sheet.loop);
            string suffix=sheet.name.Substring(spec.prefix.Length+1);
            if(new[]{"VenomGlob","ChitinSpine","CryoShard","FrostChakram","OrbProjectile","SolarLance"}.Contains(suffix))
            {
                var rb=root.AddComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;rb.gravityScale=0;
                var collider=root.AddComponent<CircleCollider2D>();collider.isTrigger=true;collider.radius=0.15f;root.AddComponent<HostileProjectile>();
            }
            PrefabUtility.SaveAsPrefabAsset(root,Prefabs+sheet.name+".prefab");
        } finally {UnityEngine.Object.DestroyImmediate(root);}
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+sheet.name+".prefab"); string tag="BossFX_"+sheet.name;
        Pool(pool,tag,prefab,2,sheet.loop?96:24);EditorUtility.SetDirty(clip);EditorUtility.SetDirty(controller);
        return new SkillVfxLibrary.Entry{name=sheet.name,poolTag=tag,prefab=prefab,duration=duration,impactDelay=(float)sheet.impactFrame/sheet.fps,
            ellipse=sheet.groundEllipse!=null?new Vector2(sheet.groundEllipse.radiusX,sheet.groundEllipse.radiusY)/32f:Vector2.zero,
            boltLength=sheet.startAnchor!=null&&sheet.endAnchor!=null?Vector2.Distance(new Vector2(sheet.startAnchor.x,sheet.startAnchor.y),new Vector2(sheet.endAnchor.x,sheet.endAnchor.y))/32f:sheet.frameSize.w/32f};
    }
    private static Material Core=>AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/PixelFX/ElementalSkills/ElementalCore.mat");
    private static void MakeBrood(ObjectPooler pool)
    {
        string path=Data+"BroodMite.asset";var data=AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if(data==null){data=ScriptableObject.CreateInstance<EnemyData>();AssetDatabase.CreateAsset(data,path);}
        data.actorName="Brood Mite";data.maxHealth=20;data.baseSpeed=2.5f;data.contactDamage=4;data.attackRange=0.5f;data.attackCooldown=1.3f;EditorUtility.SetDirty(data);
        var root=new GameObject("BroodMite",typeof(MeleeEnemy),typeof(Rigidbody2D),typeof(CircleCollider2D),typeof(SpriteRenderer),typeof(Animator));
        try {
            root.layer=LayerMask.NameToLayer("TargetSpear");root.GetComponent<MeleeEnemy>().data=data;
            var serialized=new SerializedObject(root.GetComponent<MeleeEnemy>());serialized.FindProperty("experienceReward").intValue=3;serialized.ApplyModifiedPropertiesWithoutUndo();
            root.GetComponent<Rigidbody2D>().gravityScale=0;root.GetComponent<Rigidbody2D>().constraints=RigidbodyConstraints2D.FreezeRotation;
            root.GetComponent<CircleCollider2D>().radius=0.22f;
            var template=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"BlightMatriarch_BroodMite.prefab");
            root.GetComponent<SpriteRenderer>().sprite=template.GetComponent<SpriteRenderer>().sprite;root.GetComponent<SpriteRenderer>().sharedMaterial=Core;root.GetComponent<SpriteRenderer>().sortingLayerName="Enemy";
            root.GetComponent<Animator>().runtimeAnimatorController=template.GetComponent<Animator>().runtimeAnimatorController;
            PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"BroodMite.prefab");
        } finally {UnityEngine.Object.DestroyImmediate(root);}
        Pool(pool,"Boss_BroodMite",AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"BroodMite.prefab"),3,8);
    }
    private static Sprite[][] Slice(string folder,string image,Sheet sheet,Frame[][] groups)
    {
        string path=Art+folder+"/"+image;var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int width,out int height);
        if(width!=sheet.sheet.w||height!=sheet.sheet.h)throw new InvalidDataException("Image size mismatch "+path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=32;
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
        importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=Mathf.NextPowerOfTwo(Mathf.Max(width,height));importer.SaveAndReimport();
        var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var old=provider.GetSpriteRects().ToDictionary(r=>r.name);var rects=new List<SpriteRect>();var names=new List<string[]>();
        for(int g=0;g<groups.Length;g++)
        {
            if(groups[g]==null||groups[g].Length!=sheet.frameCount)throw new InvalidDataException("Frame count "+path);
            var groupNames=new string[sheet.frameCount];
            for(int i=0;i<sheet.frameCount;i++)
            {
                var b=groups[g][i].rect;if(b==null||b.x<0||b.y<0||b.x+b.w>width||b.y+b.h>height)throw new InvalidDataException("Frame bounds "+path);
                string name=Path.GetFileNameWithoutExtension(image)+"_"+g+"_"+i.ToString("D2");groupNames[i]=name;
                rects.Add(new SpriteRect{name=name,spriteID=old.TryGetValue(name,out var previous)?previous.spriteID:GUID.Generate(),rect=new Rect(b.x,height-b.y-b.h,b.w,b.h),alignment=SpriteAlignment.Custom,pivot=new Vector2(sheet.pivot.x/b.w,1f-sheet.pivot.y/b.h)});
            }
            names.Add(groupNames);
        }
        provider.SetSpriteRects(rects.ToArray());provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();
        var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);return names.Select(group=>group.Select(n=>sprites[n]).ToArray()).ToArray();
    }
    private static void Pool(ObjectPooler pool,string tag,GameObject prefab,int size,int max)
    {var entry=pool.pools.FirstOrDefault(p=>p.tag==tag);if(entry==null){entry=new ObjectPooler.Pool{tag=tag};pool.pools.Add(entry);}entry.prefab=prefab;entry.size=size;entry.maxSize=max;}
    private static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;string parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
}
