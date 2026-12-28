using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

[Category("UnifiedBiomes")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class UnifiedBiomeTests
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static Type Type(string name) => AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "Assembly-CSharp").GetType(name, true);
    private static object Read(object o, string name) => o.GetType().GetProperty(name, Flags)?.GetValue(o) ?? o.GetType().GetField(name, Flags).GetValue(o);
    private static T Read<T>(object o, string name) => (T)Read(o, name);
    private static void Set(object o, string name, object v) => o.GetType().GetField(name, Flags).SetValue(o, v);
    private static object Call(object o, string method, params object[] args) => o.GetType().GetMethod(method, Flags).Invoke(o, args);
    private static Object Biome(int stage)
    {
#if UNITY_EDITOR
        string[] names = { "", "VenomForest", "FrozenBastion", "EclipseRuins", "AshenDesert" };
        return UnityEditor.AssetDatabase.LoadAssetAtPath("Assets/_Game/Data/SurvivalBiomes/" + names[stage] + ".asset", Type("SurvivalBiome"));
#else
        throw new NotSupportedException("Asset integration checks require Editor PlayMode.");
#endif
    }
    private readonly List<GameObject> created = new List<GameObject>();
    private Component Chunk(object biome, Vector2Int coordinate, Transform actor = null)
    {
        var root = Object.Instantiate(Read<GameObject>(biome, "chunkPrefab")); created.Add(root);
        root.transform.position = new Vector3(coordinate.x * 32, coordinate.y * 32, 0);
        var painter = root.GetComponent(Type("SurvivalTerrainChunk")); Call(painter, "Paint", biome, coordinate, actor); return painter;
    }
    private GameObject New(string name) { var go = new GameObject(name); created.Add(go); return go; }
    [TearDown] public void Clean() { foreach(var go in created) if(go != null) Object.DestroyImmediate(go); created.Clear(); Time.timeScale = 1; ErevaleTestEnvironment.ResetControls(); }
    private static bool Tier(object b, int layer, int x, int y) => (bool)Call(b, layer == 1 ? "IsTier1" : "IsTier2", x, y);
    private static int Expected(object b, int layer, int x, int y)
    {
        if (!Tier(b, layer, x, y)) return -1;
        bool n=Tier(b,layer,x,y+1),e=Tier(b,layer,x+1,y),s=Tier(b,layer,x,y-1),w=Tier(b,layer,x-1,y);
        int mask=(n?1:0)|(n&&e&&Tier(b,layer,x+1,y+1)?2:0)|(e?4:0)|(e&&s&&Tier(b,layer,x+1,y-1)?8:0)|(s?16:0)|(s&&w&&Tier(b,layer,x-1,y-1)?32:0)|(w?64:0)|(w&&n&&Tier(b,layer,x-1,y+1)?128:0);
        uint h=(uint)Type("BiomeNoise").GetMethod("Hash").Invoke(null,new object[]{x,-y,Read<int>(b,"seed")+17});
        return mask!=255 ? Read<int[]>(b,"maskLut")[mask] : layer==2 ? 46+(int)(h%4) : h%5<3 ? 46 : 47+(int)(h%3);
    }
    [Test] public void SpawnClearingAndTierTwoSafetyBufferHoldAcrossAllBiomes()
    {
        for(int stage=1;stage<=4;stage++)
        {
            var b=Biome(stage); Assert.IsNotNull(b); int wet=0;
            for(int y=-40;y<=40;y++)for(int x=-40;x<=40;x++)
            {
                if(x*x+y*y<=56)Assert.IsTrue(Tier(b,1,x,y));
                bool water=Tier(b,2,x,y);
                if(x*x+y*y<=72)Assert.IsFalse(water);
                if(!water)continue; wet++;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)Assert.IsTrue(Tier(b,1,x+dx,y+dy));
            }
            Assert.Greater(wet,0,"Tier two should exist beyond the spawn clearing.");
        }
    }
    [Test] public void AdjacentPositiveAndNegativeChunksUseWorldMasksAtEveryBorderCell()
    {
        for(int stage=1;stage<=4;stage++)
        {
            var b=Biome(stage); var a=Read<TileBase[]>(b,"tier1Tiles");var second=Read<TileBase[]>(b,"tier2Tiles");
            foreach(var c in new[]{new Vector2Int(-1,0),Vector2Int.zero,Vector2Int.right,Vector2Int.up,Vector2Int.down})
            {
                var chunk=Chunk(b,c); var floor=Read<Tilemap>(chunk,"ground"); var detail=Read<Tilemap>(chunk,"details");
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {
                    if(x!=0&&x!=63&&y!=0&&y!=63)continue;
                    int wx=c.x*64-32+x,wy=c.y*64-32+y, ai=Expected(b,1,wx,wy),bi=Expected(b,2,wx,wy);
                    if(ai<0){uint h=(uint)Type("BiomeNoise").GetMethod("Hash").Invoke(null,new object[]{wx,-wy,Read<int>(b,"seed")+17});ai=50+(int)(h%4);}
                    Assert.AreSame(a[ai],floor.GetTile(new Vector3Int(x,y,0)),"Ground seam at "+wx+","+wy);
                    Assert.AreSame(bi<0?null:second[bi],detail.GetTile(new Vector3Int(x,y,0)),"Tier two seam at "+wx+","+wy);
                }
                Object.DestroyImmediate(chunk.gameObject);
            }
        }
    }
    [Test] public void ScrollRecyclesPropInstancesAndAssignsEveryLandmarkToOneChunk()
    {
        for(int stage=1;stage<=4;stage++)
        {
            var b=Biome(stage); var chunks=new List<Component>();
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)chunks.Add(Chunk(b,new Vector2Int(x,y)));
            var seen=new HashSet<string>();
            foreach(var c in chunks)foreach(var p in c.GetComponentsInChildren(Type("BiomeProp")))
                Assert.IsTrue(seen.Add(Read<string>(p,"StableId")),"Duplicate prop across chunk border");
            Assert.Greater(seen.Count,0);
            var target=chunks[4]; var initial=target.GetComponentsInChildren(Type("BiomeProp")).Select(p=>Read<string>(p,"StableId")).OrderBy(s=>s).ToArray();
            foreach(var coord in new[]{new Vector2Int(4,-3),Vector2Int.zero,new Vector2Int(4,-3),Vector2Int.zero})
            {
                target.transform.position=new Vector3(coord.x*32,coord.y*32);Call(target,"Paint",b,coord,null);
            }
            int count=target.GetComponentsInChildren(Type("BiomeProp"),true).Length;
            Call(target,"Paint",b,new Vector2Int(4,-3),null);Call(target,"Paint",b,Vector2Int.zero,null);
            Assert.AreEqual(count,target.GetComponentsInChildren(Type("BiomeProp"),true).Length,"Prop pool grows on repeated routes");
            CollectionAssert.AreEqual(initial,target.GetComponentsInChildren(Type("BiomeProp")).Select(p=>Read<string>(p,"StableId")).OrderBy(s=>s).ToArray());
            foreach(var c in chunks)Assert.IsEmpty(c.GetComponentsInChildren<Collider2D>(true));
            foreach(var c in chunks)Object.DestroyImmediate(c.gameObject);
        }
    }
    [UnityTest] public IEnumerator TallPropsFadeBehindActorAndRestoreWhenActorMovesInFront()
    {
        var biome=Biome(1);var prop=Read<Array>(biome,"props").Cast<object>().First(p=>Read<int>(p,"height")>=40);
        var actor=New("Occlusion actor");var obj=New("Tall prop");var behavior=obj.AddComponent(Type("BiomeProp"));
        actor.transform.position=new Vector3(0,0.3f,0);Call(behavior,"Configure",biome,prop,Vector2.zero,actor.transform,"occlusion");
        yield return new WaitForSecondsRealtime(0.2f);Assert.That(obj.GetComponent<SpriteRenderer>().color.a,Is.EqualTo(0.45f).Within(0.03f));
        actor.transform.position=Vector3.down;yield return new WaitForSecondsRealtime(0.2f);Assert.That(obj.GetComponent<SpriteRenderer>().color.a,Is.EqualTo(1).Within(0.03f));
    }
    [Test] public void OptionalFootCollidersOnlyUseConfiguredPositiveRadius()
    {
        var biome=Object.Instantiate(Biome(1));
        try
        {
            Set(biome,"enablePropColliders",true);var props=Read<Array>(biome,"props").Cast<object>().ToArray();
            var solid=props.First(p=>Read<float>(p,"colliderRadiusPx")>0);var tiny=props.First(p=>Read<float>(p,"colliderRadiusPx")==0);
            var obj=New("Optional collider");var behavior=obj.AddComponent(Type("BiomeProp"));
            Call(behavior,"Configure",biome,solid,Vector2.zero,null,"solid");Assert.That(obj.GetComponent<CircleCollider2D>().radius,Is.EqualTo(Read<float>(solid,"colliderRadiusPx")/32));
            Call(behavior,"Configure",biome,tiny,Vector2.zero,null,"tiny");Assert.IsFalse(obj.GetComponent<CircleCollider2D>().enabled);
        }
        finally{Object.DestroyImmediate(biome);}
    }
    [Test] public void DesertWaterHasFourFramesAndWeatherReconfigurationDoesNotDuplicateSystems()
    {
        var b=Biome(4);foreach(var tile in Read<TileBase[]>(b,"tier2Tiles")){Assert.AreEqual("BiomeAnimatedWaterTile",tile.GetType().Name);Assert.AreEqual(4,Read<Sprite[]>(tile,"frames").Length);Assert.AreEqual(4,Read<float>(tile,"fps"));}
        var camera=New("Weather camera");var weather=camera.AddComponent(Type("BiomeWeather"));
        for(int i=1;i<=4;i++){Call(weather,"Configure",Biome(i));Assert.AreEqual(1,camera.GetComponentsInChildren<ParticleSystem>().Length);Assert.LessOrEqual(camera.GetComponentInChildren<ParticleSystem>().main.maxParticles,64);}
    }
    [UnityTest] public IEnumerator DesertRippleOnlyTriggersInWaterAndReturnsToPool()
    {
        yield return new VongAmCombatTests().LoadDemo();
        var pool=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(m=>m.GetType().Name=="ObjectPooler");
        var actor=New("Ripple actor");var behavior=actor.AddComponent(Type("BiomeWaterRipple"));var desert=Biome(4);
        Vector2 water=Vector2.zero;
        for(int y=10;y<100&&water==Vector2.zero;y++)for(int x=10;x<100;x++)if(Tier(desert,2,x,y)){water=new Vector2(x*0.5f+0.25f,y*0.5f+0.25f);break;}
        Assert.AreNotEqual(Vector2.zero,water);
        actor.transform.position=water;Call(behavior,"Configure",Biome(1));yield return null;Assert.AreEqual(0,Call(pool,"GetActiveCount","Biome_OasisRipple"));
        Call(behavior,"Configure",desert);yield return null;Assert.AreEqual(1,Call(pool,"GetActiveCount","Biome_OasisRipple"));
        yield return new WaitForSeconds(0.9f);Assert.AreEqual(0,Call(pool,"GetActiveCount","Biome_OasisRipple"));
        yield return new WaitForSeconds(0.3f);Assert.AreEqual(1,Call(pool,"GetActiveCount","Biome_OasisRipple"));
        actor.transform.position=Vector3.zero;yield return new WaitForSeconds(1.2f);Assert.AreEqual(0,Call(pool,"GetActiveCount","Biome_OasisRipple"));
    }
    [UnityTest] public IEnumerator LiveBiomeMapScrollKeepsNineChunksAndNoDuplicateLandmarks()
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Stage_VenomHollow.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        yield return null;yield return null;
        var map=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(m=>m.GetType().Name=="MapController");
        var actor=Read<Transform>(map,"player");
        Assert.IsNotNull(actor.GetComponent(Type("BiomeDepthActor")));
        var initial=((IDictionary)Read(map,"activeChunks")).Values.Cast<GameObject>().Select(g=>g.GetInstanceID()).OrderBy(i=>i).ToArray();
        Assert.AreEqual(9,initial.Length);
        foreach(var position in new[]{new Vector3(40,0),new Vector3(75,-40),new Vector3(-40,40),Vector3.zero})
        {
            actor.position=position;yield return null;
            var chunks=((IDictionary)Read(map,"activeChunks")).Values.Cast<GameObject>().ToArray();
            CollectionAssert.AreEqual(initial,chunks.Select(g=>g.GetInstanceID()).OrderBy(i=>i).ToArray());
            var ids=new HashSet<string>();
            foreach(var c in chunks)foreach(var prop in c.GetComponentsInChildren(Type("BiomeProp")))Assert.IsTrue(ids.Add(Read<string>(prop,"StableId")));
        }
        Assert.AreEqual(1,Camera.main.GetComponentsInChildren<ParticleSystem>().Length);
#else
        yield break;
#endif
    }
    [UnityTest] public IEnumerator FrozenFloorRenderDoesNotChangeWithinOneScreenPixel()
    {
#if UNITY_EDITOR
        var biome=Biome(2);var chunk=Chunk(biome,Vector2Int.zero);
        var ground=Read<Tilemap>(chunk,"ground");var details=Read<Tilemap>(chunk,"details");details.ClearAllTiles();
        ground.gameObject.layer=31;ground.color=Color.white;
        var tiles=new TileBase[64*64];for(int i=0;i<tiles.Length;i++)tiles[i]=Read<TileBase[]>(biome,"tier1Tiles")[46];
        ground.SetTilesBlock(new BoundsInt(0,0,0,64,64,1),tiles);
        var root=New("Frozen raster camera");var camera=root.AddComponent<Camera>();camera.enabled=false;
        camera.orthographic=true;camera.orthographicSize=6.8f;camera.aspect=1280f/720;camera.cullingMask=1<<31;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.magenta;
        root.AddComponent(Type("BiomePixelCamera"));
        var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32){filterMode=FilterMode.Point,antiAliasing=1};rt.Create();camera.targetTexture=rt;
        var image=new Texture2D(1280,720,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try
        {
            yield return null; Color32[] reference=null;
            foreach(float fraction in new[]{0f,0.12f,0.25f,-0.25f})
            {
                float step=2*camera.orthographicSize/720;Vector3 position=new Vector3(step*fraction,step*fraction,-10);camera.transform.position=position;
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});
                RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();var pixels=image.GetPixels32();
                if(reference==null)reference=pixels;
                else Assert.AreEqual(0,pixels.Where((p,i)=>!p.Equals(reference[i])).Count(),"Fractional camera motion changed the tile raster.");
                Assert.AreEqual(position,camera.transform.position,"Rendering must not move the camera/aim transform.");
                Assert.IsFalse(pixels.Any(p=>p.r>245&&p.b>245&&p.g<10),"An opaque snow floor exposed the background.");
            }
        }
        finally{camera.targetTexture=null;RenderTexture.active=previous;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);}
#else
        yield break;
#endif
    }
}
