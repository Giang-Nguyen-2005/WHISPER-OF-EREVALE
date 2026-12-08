using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public static class CampaignImporter
{
    public const string HubScene="Assets/_Game/Scenes/CampHub.unity";
    private const string CatalogPath="Assets/_Game/Data/Encounter/Campaign.asset";
    public static readonly string[] StageScenes={"Stage_MireFen","Stage_VenomHollow","Stage_FrozenBastion","Stage_EclipseSanctum"};
    [MenuItem("Tools/Demo/Build Camp and Four Stage Campaign")]
    public static void Configure()
    {
        var scene=EditorSceneManager.OpenScene(VongAmImporter.DemoScene,OpenSceneMode.Single);
        var pool=UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();var player=UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
        if(catalog==null){catalog=ScriptableObject.CreateInstance<CampaignCatalog>();AssetDatabase.CreateAsset(catalog,CatalogPath);}
        catalog.theme=AssetDatabase.LoadAssetAtPath<FrontEndTheme>("Assets/_Game/Data/UI/FrontEndTheme.asset");
        catalog.heroController=player.transform.Find("Visuals").GetComponent<Animator>().runtimeAnimatorController;
        catalog.heroSprite=player.transform.Find("Visuals").GetComponent<SpriteRenderer>().sprite;
        catalog.purchaseSound=UnityEngine.Object.FindFirstObjectByType<AudioManager>().gemCollectSFX;
        PrepareAudio(UnityEngine.Object.FindFirstObjectByType<AudioManager>());
        catalog.shopIcons=new[]{catalog.theme.vitalityIcon,catalog.theme.gemIcon,catalog.theme.manaIcon,
            Icon("Icon_Ricochet"),Icon("Icon_Return"),FindSpeedIcon()};
        CampaignBossImporter.Import(pool);
        var allPools=pool.pools.Select(CopyPool).ToArray();
        catalog.stages=new[]{
            Stage("mire_fen","MIRE FEN",0,"Boss_MireWarden","Learn the hunt.\nBreak the Mire Warden.",Color.white,new Color(0.12f,0.17f,0.12f),pool),
            Stage("venom_hollow","VENOM HOLLOW",1,"Boss_BlightMatriarch","Avoid venom pools.\nControl the brood.",new Color(0.78f,1f,0.8f),new Color(0.08f,0.16f,0.11f),pool),
            Stage("frozen_bastion","FROZEN BASTION",2,"Boss_RimeBastion","Read returning blades.\nEscape the ice ring.",new Color(0.75f,0.87f,1f),new Color(0.12f,0.17f,0.24f),pool),
            Stage("eclipse_sanctum","ECLIPSE SANCTUM",3,"Boss_EclipseArchon","Dodge the constellation.\nSurvive totality.",new Color(0.8f,0.7f,0.96f),new Color(0.12f,0.08f,0.19f),pool)
        };
        PrepareCampSprites(catalog);EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
        ConfigureStage(scene,catalog,0,allPools);EditorSceneManager.SaveScene(scene,"Assets/_Game/Scenes/"+StageScenes[0]+".unity");
        for(int i=1;i<4;i++)
        {
            scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/"+StageScenes[0]+".unity",OpenSceneMode.Single);
            ConfigureStage(scene,catalog,i,allPools);EditorSceneManager.SaveScene(scene,"Assets/_Game/Scenes/"+StageScenes[i]+".unity");
        }
        BuildHub(catalog);
        if (File.Exists(CampArtistImporter.LayoutPath)) CampArtistImporter.Configure();
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(HubScene,true)}.Concat(StageScenes.Select(n=>new EditorBuildSettingsScene("Assets/_Game/Scenes/"+n+".unity",true))).ToArray();
        AssetDatabase.SaveAssets();Debug.Log("CAMPAIGN_CONFIGURED camp=walkable stages=4 newBosses=3 shop=6x3 progression=atomic_save");
    }
    private static CampaignCatalog.Stage Stage(string id,string title,int index,string tag,string text,Color tint,Color background,ObjectPooler pool)
    {
        var boss=pool.pools.Single(p=>p.tag==tag).prefab.GetComponent<BossVisualDriver>();
        return new CampaignCatalog.Stage{id=id,title=title,sceneName=StageScenes[index],bossTag=tag,description=text,groundTint=tint,ambience=background,portrait=boss.library.Get("Idle").directions[0].core[0],biome=SurvivalBiomeImporter.LoadForStage(index)};
    }
    private static ObjectPooler.Pool CopyPool(ObjectPooler.Pool p)=>new ObjectPooler.Pool{tag=p.tag,prefab=p.prefab,size=p.size,maxSize=p.maxSize};
    private static void ConfigureStage(UnityEngine.SceneManagement.Scene scene,CampaignCatalog catalog,int index,ObjectPooler.Pool[] allPools)
    {
        var game=UnityEngine.Object.FindFirstObjectByType<GameManager>();var player=UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        string selectedBoss=catalog.stages[index].bossTag;
        string effectPrefix=selectedBoss.Replace("Boss_","");
        var levelPool=UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        levelPool.pools=allPools.Where(p=>!p.tag.StartsWith("Boss_",StringComparison.Ordinal)&&!p.tag.StartsWith("BossFX_",StringComparison.Ordinal)||p.tag==selectedBoss||index==1&&p.tag=="Boss_BroodMite"||p.tag.StartsWith("BossFX_"+effectPrefix+"_",StringComparison.Ordinal)).Select(CopyPool).ToList();
        EditorUtility.SetDirty(levelPool);
        var run=game.GetComponent<StageRun>();if(run==null)run=game.gameObject.AddComponent<StageRun>();run.campaign=catalog;run.stageIndex=index;
        var spawner=UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        string[] tags={"Encounter_Swarm","Encounter_Runner","Encounter_Bulwark","Encounter_Ranged"};
        int ranged=index==3?35:25,runner=index==1?40:30,tank=index==2?30:20;
        spawner.ConfigureEncounter(player.transform,tags,new[]{
            Wave("FIRST CONTACT",0,1.15f,1,12, Mix(tags[0],100)),
            Wave("QUICKENING",30,0.95f,2,22,Mix(tags[0],65),Mix(tags[1],35)),
            Wave(index==1?"THE BROOD STIRS":index==2?"COLD ADVANCE":index==3?"FALLING STARS":"CROSSFIRE",60,1.1f,2,28,Mix(tags[0],45),Mix(tags[1],runner),Mix(tags[3],ranged)),
            Wave("BREAK THE LINE",100,1.15f,3,36,Mix(tags[0],35),Mix(tags[1],runner),Mix(tags[2],tank),Mix(tags[3],ranged)),
            Wave("LAST PUSH",140,0.9f,3,42,Mix(tags[0],35),Mix(tags[1],runner),Mix(tags[2],tank),Mix(tags[3],ranged)),
            Wave("GATHER YOUR STRENGTH",165,3,0,18)
        });
        spawner.SetBossTag(catalog.stages[index].bossTag);
        spawner.SetBossSpawnOffset(index==0?new Vector2(0,5.5f):new Vector2(4.5f,0.8f));
        foreach(var map in UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include,FindObjectsSortMode.None))map.color=catalog.stages[index].groundTint;
        if(Camera.main!=null)Camera.main.backgroundColor=catalog.stages[index].ambience;
        var settings=new SerializedObject(game);settings.FindProperty("waitForStart").boolValue=true;settings.FindProperty("survivalDuration").floatValue=180;settings.FindProperty("requireBossVictory").boolValue=true;settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(run);EditorUtility.SetDirty(spawner);EditorSceneManager.MarkSceneDirty(scene);
    }
    private static EnemySpawner.EnemyMix Mix(string tag,float weight)=>new EnemySpawner.EnemyMix{tag=tag,weight=weight};
    private static EnemySpawner.Stage Wave(string title,float time,float interval,int batch,int max,params EnemySpawner.EnemyMix[] mix)=>new EnemySpawner.Stage{title=title,startsAt=time,interval=interval,batch=batch,maxAlive=max,mix=mix};
    private static Sprite Icon(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/AmmoSynergy/"+name+".png");
    private static Sprite FindSpeedIcon()
    {
        foreach(string guid in AssetDatabase.FindAssets("t:UpgradeData",new[]{"Assets/_Game/Data/Demo"}))
        {var data=AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guid));if(data.modifier is MoveSpeedModifier && data.icon!=null)return data.icon;}
        return Icon("Icon_Return");
    }
    private static void PrepareCampSprites(CampaignCatalog catalog)
    {
        const string camp="Assets/_Game/Art/Tilesets/tileset_camp.png";
        const string house="Assets/_Game/Art/Tilesets/TilesetHouse.png";
        catalog.campTent=Crop(camp,"CampTent",new Rect(64,0,48,48));
        catalog.campShop=Crop(house,"CampShop",new Rect(192,0,64,64));
        catalog.campGate=Crop(house,"CampGate",new Rect(480,320,48,48));
        catalog.campFire=Crop(camp,"CampFire",new Rect(160,48,32,32));
    }
    private static Sprite Crop(string source,string name,Rect topLeft)
    {
        const string folder="Assets/_Game/Art/UI/CampHub";Folder(folder);
        string path=folder+"/"+name+".png";File.Copy(source,path,true);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.GetSourceTextureWidthAndHeight(out int width,out int height);
        if(topLeft.xMax>width||topLeft.yMax>height)throw new InvalidDataException("Camp crop outside atlas "+source);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=32;importer.filterMode=FilterMode.Point;
        importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
        var factory=new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var old=provider.GetSpriteRects().FirstOrDefault(r=>r.name==name);var id=old!=null?old.spriteID:GUID.Generate();
        provider.SetSpriteRects(new[]{new UnityEditor.SpriteRect{name=name,spriteID=id,rect=new Rect(topLeft.x,height-topLeft.yMax,topLeft.width,topLeft.height),alignment=SpriteAlignment.Custom,pivot=new Vector2(0.5f,0)}});
        provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(new[]{new SpriteNameFileIdPair(name,id)});provider.Apply();importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s=>s.name==name);
    }
    private static void BuildHub(CampaignCatalog catalog)
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Campaign/CampAudio.prefab"));
        var camera=new GameObject("Camp Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);
        camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().orthographicSize=5.5f;camera.GetComponent<Camera>().backgroundColor=new Color(0.08f,0.12f,0.1f);
        var light=new GameObject("Camp daylight",typeof(Light2D));light.GetComponent<Light2D>().lightType=Light2D.LightType.Global;light.GetComponent<Light2D>().intensity=1;
        var floor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/MapChunk_GroundCleanA.prefab"));floor.name="Camp Ground";
        var map=floor.GetComponentsInChildren<Tilemap>().OrderByDescending(t=>t.cellBounds.size.x*t.cellBounds.size.y).FirstOrDefault();
        if(map!=null)floor.transform.position-=map.transform.TransformPoint(map.localBounds.center);
        foreach(var collider in floor.GetComponentsInChildren<Collider2D>())collider.enabled=false;
        var director=new GameObject("Camp",typeof(CampHub),typeof(CampHubUI),typeof(AudioSource));var hub=director.GetComponent<CampHub>();hub.campaign=catalog;
        hub.sound=director.GetComponent<AudioSource>();hub.sound.playOnAwake=false;
        var actor=new GameObject("Camp Adventurer",typeof(Rigidbody2D),typeof(CapsuleCollider2D));actor.transform.position=new Vector3(0,-2,0);
        var rb=actor.GetComponent<Rigidbody2D>();rb.gravityScale=0;rb.constraints=RigidbodyConstraints2D.FreezeRotation;
        actor.GetComponent<CapsuleCollider2D>().size=new Vector2(0.42f,0.55f);
        var visual=new GameObject("Visuals",typeof(SpriteRenderer),typeof(Animator),typeof(CampDepthSort));visual.transform.SetParent(actor.transform,false);
        var sprite=visual.GetComponent<SpriteRenderer>();sprite.sprite=catalog.heroSprite;sprite.sortingLayerName="Player";sprite.sharedMaterial=Core;
        var animator=visual.GetComponent<Animator>();animator.runtimeAnimatorController=catalog.heroController;hub.avatar=rb;hub.animator=animator;
        var tent=Prop("Travelers' Tent",catalog.campTent,new Vector2(0,2.3f),2f);
        Obstacle(tent,new Vector2(1.45f,1.4f),new Vector2(0,0.7f));
        var shop=Prop("Camp Merchant",catalog.campShop,new Vector2(-4.4f,1.2f),1.4f);
        Obstacle(shop,new Vector2(1.9f,1.85f),new Vector2(0,0.925f));
        var gate=Prop("Expedition Gate",catalog.campGate,new Vector2(4.4f,1.2f),1.8f);hub.gate=gate.transform;
        Obstacle(gate,new Vector2(1.45f,1.4f),new Vector2(0,0.7f));
        Prop("Camp Fire",catalog.campFire,new Vector2(0,-0.15f),1.3f);
        var merchant=new GameObject("Merchant",typeof(SpriteRenderer));merchant.transform.position=new Vector3(-4.4f,0.5f,0);
        var npc=merchant.GetComponent<SpriteRenderer>();npc.sprite=catalog.heroSprite;npc.color=new Color(0.85f,0.72f,1f);npc.sortingLayerName="Player";npc.sortingOrder=-50;npc.sharedMaterial=Core;hub.shop=merchant.transform;
        WorldText("MERCHANT  /  UPGRADES",new Vector2(-4.4f,3.4f),catalog.theme);
        WorldText("EXPEDITION GATE",new Vector2(4.4f,3.4f),catalog.theme);
        WorldText("WAYFARER CAMP",new Vector2(0,4.7f),catalog.theme);
        Wall(new Vector2(-9.5f,0),new Vector2(0.3f,12));Wall(new Vector2(9.5f,0),new Vector2(0.3f,12));Wall(new Vector2(0,-4.7f),new Vector2(20,0.3f));Wall(new Vector2(0,5.1f),new Vector2(20,0.3f));
        new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        EditorSceneManager.SaveScene(scene,HubScene);
    }
    private static Material Core=>AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/PixelFX/ElementalSkills/ElementalCore.mat");
    private static void PrepareAudio(AudioManager source)
    {
        Folder("Assets/_Game/Prefabs/Campaign");var root=new GameObject("Camp Audio",typeof(AudioManager));
        try {
            var manager=root.GetComponent<AudioManager>();EditorUtility.CopySerialized(source,manager);
            var music=root.AddComponent<AudioSource>();var sound=root.AddComponent<AudioSource>();music.playOnAwake=sound.playOnAwake=false;music.loop=true;
            var settings=new SerializedObject(manager);settings.FindProperty("musicSource").objectReferenceValue=music;settings.FindProperty("sfxSource").objectReferenceValue=sound;settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/_Game/Prefabs/Campaign/CampAudio.prefab");
        } finally {UnityEngine.Object.DestroyImmediate(root);}
    }
    private static GameObject Prop(string name,Sprite sprite,Vector2 position,float scale)
    {var obj=new GameObject(name,typeof(SpriteRenderer));obj.transform.position=position;obj.transform.localScale=Vector3.one*scale;var renderer=obj.GetComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sharedMaterial=Core;renderer.sortingLayerName="Player";renderer.sortingOrder=-Mathf.RoundToInt(position.y*100);return obj;}
    private static void Obstacle(GameObject obj,Vector2 size,Vector2 offset){var collider=obj.AddComponent<BoxCollider2D>();collider.size=size;collider.offset=offset;}
    private static void Wall(Vector2 position,Vector2 size){var obj=new GameObject("Camp Boundary",typeof(BoxCollider2D));obj.transform.position=position;obj.GetComponent<BoxCollider2D>().size=size;}
    private static void WorldText(string value,Vector2 position,FrontEndTheme theme)
    {var obj=new GameObject(value,typeof(TextMeshPro));obj.transform.position=position;var text=obj.GetComponent<TextMeshPro>();text.font=theme.font;text.fontSize=2.3f;text.text=value;text.alignment=TextAlignmentOptions.Center;text.color=new Color(1f,0.88f,0.6f);text.rectTransform.sizeDelta=new Vector2(5,0.5f);obj.GetComponent<MeshRenderer>().sortingLayerName="Gun";}
    private static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;string parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
}
