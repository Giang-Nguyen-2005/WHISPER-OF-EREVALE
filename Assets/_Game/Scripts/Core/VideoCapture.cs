#if EREVALE_VIDEO
// Compiled only into the capture build made by VideoTools.Build. The shipped game never contains this file.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// "-video &lt;folder&gt; [-autostage &lt;scene&gt;] [-videolate] [-videoseed n] [-videomax seconds] [-videoshop rank] [-videolang en]" plays one scripted run and writes every frame (JPG),
/// the game's sound (audio.f32, 32-bit float) and a log of what happens when (events.tsv).
/// -videolate skips the menus and starts late in the run with a grown build. The save file is never touched (PlayerProfile.DryRun).
/// </summary>
[DefaultExecutionOrder(-90)] // After InputHandler, so this movement replaces the keyboard's.
public class VideoCapture : MonoBehaviour
{
    private const int Fps = 60;
    private string folder, scene = "Stage_MireFen";
    private bool late, recording;
    private int seed = 1, maxFrames = 330 * Fps, frame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        string[] args = Environment.GetCommandLineArgs();
        string Value(string name, string fallback) { int at = Array.IndexOf(args, name); return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback; }
        if (Array.IndexOf(args, "-video") < 0) return;
        PlayerProfile.DryRun = true;
        PlayerProfile.SimpleControlsOverride = true;
        PlayerProfile.SaveLanguage(Value("-videolang", "vi"), out _);
        var profile = PlayerProfile.Current;
        profile.coins = 48; profile.unlockedStage = 0; profile.clearedStages.Clear();
        profile.vitality = profile.gemReach = profile.startingMana = profile.damage = profile.reloadSpeed = profile.quickstep = int.Parse(Value("-videoshop", "3"));
        profile.masterVolume = 1f; profile.sfxVolume = 0.7f;
        Application.runInBackground = true;
        AudioListener.pause = true; // Nothing reaches the speakers before the recorder takes the sound over.
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = Fps;
        var go = new GameObject("VideoCapture"); DontDestroyOnLoad(go);
        var capture = go.AddComponent<VideoCapture>();
        capture.folder = Value("-video", "video"); capture.scene = Value("-autostage", capture.scene);
        capture.late = Array.IndexOf(args, "-videolate") >= 0;
        capture.maxFrames = int.Parse(Value("-videomax", "330")) * Fps;
        capture.seed = int.Parse(Value("-videoseed", "1"));
        string cards = Value("-videocards", ""); if (cards != "") Wanted = cards.Split(','); // Which cards the scripted player prefers.
        Directory.CreateDirectory(capture.folder);
    }

    // ---------- Recording ----------
    private RenderTexture screen, flipped;
    private FileStream audioFile;
    private StreamWriter events;
    private int queued;
    private void Log(string what, string detail = "") { if (recording) events.WriteLine($"{frame}\t{what}\t{detail}"); }

    private void Begin()
    {
        var format = GraphicsFormat.R8G8B8A8_SRGB;
        screen = new RenderTexture(Screen.width, Screen.height, 0, format); flipped = new RenderTexture(Screen.width, Screen.height, 0, format);
        audioFile = new FileStream(Path.Combine(folder, "audio.f32"), FileMode.Create);
        events = new StreamWriter(Path.Combine(folder, "events.tsv")) { AutoFlush = true };
        recording = true;
        Log("info", $"{Screen.width}x{Screen.height} audio {AudioSettings.outputSampleRate} {AudioSettings.speakerMode}");
        Time.captureFramerate = Fps;
        UnityEngine.Random.InitState(seed); // From here on every frame is a fixed step, so a seed gives nearly the same run again.
        AudioManager.Played += id => Log("sound", id.ToString());
        PlayerEvents.OnAmmoChanged += (left, size) => Log("ammo", left + "/" + size);
        AudioRenderer.Start(); AudioListener.pause = false;
        StartCoroutine(Record());
    }
    private IEnumerator Record()
    {
        var end = new WaitForEndOfFrame();
        while (recording && frame < maxFrames)
        {
            yield return end;
            int samples = AudioRenderer.GetSampleCountForCaptureFrame() * (AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2);
            using (var sound = new NativeArray<float>(samples, Allocator.TempJob))
            {
                AudioRenderer.Render(sound);
                audioFile.Write(sound.Reinterpret<byte>(4).ToArray(), 0, samples * 4);
            }
            ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
            Graphics.Blit(screen, flipped, new Vector2(1f, -1f), new Vector2(0f, 1f));
            string path = Path.Combine(folder, $"{frame:00000}.jpg"); int width = Screen.width, height = Screen.height;
            Interlocked.Increment(ref queued);
            AsyncGPUReadback.Request(flipped, 0, GraphicsFormat.R8G8B8A8_SRGB, request =>
            {
                if (request.hasError) { Debug.LogError("Readback failed " + path); Interlocked.Decrement(ref queued); return; }
                var pixels = new NativeArray<byte>(request.GetData<byte>(), Allocator.Persistent);
                Task.Run(() =>
                {
                    try
                    {
                        using var jpg = ImageConversion.EncodeNativeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_SRGB, (uint)width, (uint)height, 0, 92);
                        File.WriteAllBytes(path, jpg.ToArray());
                    }
                    catch (Exception e) { Debug.LogException(e); }
                    finally { pixels.Dispose(); Interlocked.Decrement(ref queued); }
                });
            });
            frame++;
            while (Volatile.Read(ref queued) > 40) { AsyncGPUReadback.WaitAllRequests(); Thread.Sleep(2); }
        }
        recording = false;
    }
    private IEnumerator Finish()
    {
        recording = false;
        for (int i = 0; i < 600 && queued > 0; i++) { AsyncGPUReadback.WaitAllRequests(); yield return null; }
        AudioRenderer.Stop(); audioFile?.Dispose(); events?.Dispose();
        Application.Quit();
    }
    private static IEnumerator Frames(float seconds) { for (int i = 0, n = Mathf.RoundToInt(seconds * Fps); i < n; i++) yield return null; }
    private static void Submit() => ExecuteEvents.Execute(EventSystem.current.currentSelectedGameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);

    // ---------- The run ----------
    private GameManager game;
    private PlayerManager player;
    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4f);
        if (!late)
        {
            Begin(); Log("menu");
            yield return Frames(2.5f); Submit(); Log("stages");
            yield return Frames(2.5f); Submit(); Log("load");
        }
        else SceneManager.LoadScene(scene);
        while (GameManager.Instance == null || GameManager.Instance.State == RunState.Ready) yield return null;
        yield return null;
        player = FindFirstObjectByType<PlayerManager>();
        enemyLayer = player.GetComponent<ElementalSkills>().enemyLayer; ultimate = player.GetComponent<UltimateController>();
        PlayerEvents.OnDamageTaken += amount => Log("hurt", amount.ToString());
        PlayerEvents.OnLevelUp += level => Log("levelup", level.ToString());
        if (late) { GrowBuild(); SetTime(86f); Begin(); }
        game = GameManager.Instance;
        Log("run");
        bool skipped = false;
        while (game.State != RunState.Ended && frame < maxFrames)
        {
            if (late && !skipped && game.ElapsedTime > 128f && game.State == RunState.Playing) { skipped = true; SetTime(177f); Log("skip"); }
            yield return null;
        }
        Log("ended", game.HasWon ? "won" : "lost");
        yield return Frames(5f);
        yield return Finish();
    }
    private static void SetTime(float seconds) => typeof(GameManager).GetProperty("ElapsedTime").SetValue(GameManager.Instance, seconds);
    /// <summary>Takes cards the normal way, one level at a time, without showing them.</summary>
    private void GrowBuild()
    {
        var levels = FindFirstObjectByType<LevelUpManager>();
        var owned = (Dictionary<string, int>)typeof(LevelUpManager).GetField("playerUpgradeLevels", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(levels);
        foreach (var (id, count) in new[] { ("storm", 3), ("snow_spirit", 4), ("04", 4), ("spear_ascension", 3), ("02", 2) })
            foreach (var upgrade in levels.Upgrades)
                if (upgrade.upgradeID == id)
                    for (int i = 1; i <= count; i++) { owned[id] = i; upgrade.modifier.Apply(player, upgrade.GetValueForLevel(i)); }
    }

    // ---------- The player ----------
    private static string[] Wanted = { "04", "snow_spirit", "storm", "spear_ascension", "gravity_well", "02", "ammo_pin", "toughness", "01", "03" };
    private static readonly FieldInfo CardData = typeof(UpgradeUI).GetField("upgradeData", BindingFlags.NonPublic | BindingFlags.Instance);
    private readonly EnemyQuery query = new EnemyQuery();
    private readonly Collider2D[] gems = new Collider2D[256];
    private readonly List<GroundShape> dangers = new List<GroundShape>();
    private HostileProjectile[] shots = Array.Empty<HostileProjectile>();
    private LayerMask enemyLayer;
    private UltimateController ultimate;
    private Vector2 move = Vector2.right;
    private int cardFrames;
    private float nextThink, holdUntil, lastDash;
    private UpgradeUI choice;
    private RunState lastState;
    private bool bossSeen, warned, surging;
    private BountyPhase bountyPhase;
    private EnemySpawner spawner;
    private BountyDirector bounty;

    private void Update()
    {
        if (game == null || player == null) return;
        if (game.State != lastState) { lastState = game.State; Log("state", lastState.ToString()); }
        if (game.State == RunState.Upgrading) { PickCard(); return; }
        cardFrames = 0; choice = null;
        if (game.State != RunState.Playing) return;
        Watch();
        if (game.ElapsedTime >= nextThink) { nextThink = game.ElapsedTime + 0.1f; Think(); }
        player.inputHandler.moveInput = move;
    }
    private void Watch()
    {
        if (spawner == null) { spawner = FindFirstObjectByType<EnemySpawner>(); bounty = game.GetComponent<BountyDirector>(); }
        if (spawner.SurgeIncoming != surging) { surging = !surging; Log("surge", surging ? "warning" : "arrives"); }
        if (bounty != null && bounty.Phase != bountyPhase) { bountyPhase = bounty.Phase; Log("bounty", bountyPhase.ToString()); }
        var boss = game.ActiveBoss;
        if (boss != null && !bossSeen) { bossSeen = true; Log("boss"); }
        if (boss != null && boss.AttackIncoming != warned) { warned = !warned; Log("attack", warned ? boss.ActionLabel : "end"); }
        if (frame % 60 == 0)
        {
            var health = player.GetComponent<PlayerHealth>();
            Log("stat", $"t={game.ElapsedTime:0} hp={health.CurrentHealth}/{health.GetTotalMaxHealth()} kills={game.KillCount} near={query.Find(player.transform.position, 7f, enemyLayer).Count} boss={(boss != null ? boss.HealthFraction : 0f):0.00} fps={1f / Mathf.Max(0.001f, Time.realtimeSinceStartup - lastReal) * 60f:0} unscaled={Time.unscaledDeltaTime:0.0000}");
            lastReal = Time.realtimeSinceStartup;
        }
    }
    private float lastReal;

    // Read, move the focus to the card, then take it.
    private void PickCard()
    {
        cardFrames++;
        if (cardFrames == 70)
        {
            var owned = FindFirstObjectByType<LevelUpManager>().OwnedLevels;
            int best = int.MaxValue;
            foreach (var card in FindObjectsByType<UpgradeUI>(FindObjectsSortMode.InstanceID))
            {
                string id = ((UpgradeData)CardData.GetValue(card)).upgradeID;
                int rank = Array.IndexOf(Wanted, id); if (rank < 0) rank = 20;
                if (rank < 4 && owned.ContainsKey(id)) rank -= 10;
                if (rank < best) { best = rank; choice = card; }
            }
            if (choice != null) { EventSystem.current.SetSelectedGameObject(choice.gameObject); Log("card", ((UpgradeData)CardData.GetValue(choice)).upgradeID); }
        }
        if (cardFrames >= 125 && choice != null) { var taken = choice; choice = null; cardFrames = 0; taken.OnClickUpgrade(); }
    }

    private void Think()
    {
        Vector2 here = player.transform.position;
        var enemies = query.Find(here, 9f, enemyLayer);
        FindDangers(enemies);
        int close = 0; EnemyBase nearest = null; float nearestDistance = 99f;
        foreach (var enemy in enemies)
        {
            float d = Vector2.Distance(here, enemy.transform.position);
            if (d < 4f) close++;
            if (d < nearestDistance) { nearestDistance = d; nearest = enemy; }
        }
        if (ultimate != null && ultimate.currentMana >= ultimate.maxMana && (close >= 6 || game.ActiveBoss != null)) { Log("awaken"); ultimate.ActivateUltimate(); }

        Vector2 goal = Vector2.zero;
        if (bounty != null && bounty.Phase == BountyPhase.Cache) goal = (bounty.Location - here).normalized * 1.6f;
        else if (bounty != null && bounty.Phase == BountyPhase.Hunting && bounty.Distance > 4f) goal = (bounty.Location - here).normalized;
        else goal = NearestGem(here) * 1.1f;
        if (goal == Vector2.zero && nearest != null && nearestDistance > 4.5f) goal = ((Vector2)nearest.transform.position - here).normalized;

        Vector2 best = move; float bestCost = float.MaxValue, currentCost = float.MaxValue;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f; var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float cost = Cost(here, direction, enemies) - Vector2.Dot(direction, goal) - 0.6f * Vector2.Dot(direction, move);
            if (Vector2.Dot(direction, move) > 0.99f) currentCost = cost;
            if (cost < bestCost) { bestCost = cost; best = direction; }
        }
        if (player.movement.DashReady)
        {
            var dash = DashDirection(here, enemies, Time.time - lastDash > 4f ? 1 : 2, out int marks);
            bool trapped = InDanger(here, 0.3f) && bestCost > 5f;
            if (dash == Vector2.zero && trapped) dash = best;
            if (dash != Vector2.zero)
            {
                player.inputHandler.moveInput = move = dash;
                if (player.movement.TryDash()) { lastDash = Time.time; Log("dash", $"marks={marks}{(trapped ? " escape" : "")}"); }
                holdUntil = game.ElapsedTime + 0.25f;
                return;
            }
        }
        // A thumb does not change direction ten times a second.
        if (game.ElapsedTime < holdUntil && currentCost < bestCost + 3f) return;
        if (currentCost < bestCost + 0.35f) return;
        move = best; holdUntil = game.ElapsedTime + 0.3f;
    }
    private float Cost(Vector2 here, Vector2 direction, List<EnemyBase> enemies)
    {
        float cost = 0f, speed = Mathf.Max(2.5f, player.movement.currentSpeed);
        foreach (float t in new[] { 0.2f, 0.5f, 0.9f })
        {
            Vector2 at = here + direction * speed * t;
            foreach (var enemy in enemies)
            {
                Vector2 body = enemy.transform.position; body = Vector2.MoveTowards(body, at, t * 0.8f);
                float d = Mathf.Max(0.1f, Vector2.Distance(at, body) - (enemy is BossEnemy ? 1.3f : enemy is EliteEnemy ? 0.5f : 0f));
                if (d < 2.4f) cost += 0.45f / (d * d + 0.08f);
            }
            if (InDanger(at, 0.4f)) cost += 5f;
            foreach (var shot in shots)
                if (shot != null && Vector2.Distance((Vector2)(shot.transform.position + shot.transform.right * 5f * t), at) < 0.8f) cost += 3f;
        }
        return cost;
    }
    private Vector2 DashDirection(Vector2 here, List<EnemyBase> enemies, int least, out int marks)
    {
        Vector2 best = Vector2.zero; marks = least - 1;
        foreach (var target in enemies)
        {
            if (!Marked(target)) continue;
            Vector2 direction = ((Vector2)target.transform.position - here).normalized; int count = 0;
            foreach (var other in enemies)
            {
                if (!Marked(other)) continue;
                Vector2 offset = (Vector2)other.transform.position - here; float along = Vector2.Dot(offset, direction);
                if (along > 0f && along < 3.4f && Mathf.Abs(offset.x * direction.y - offset.y * direction.x) < 0.6f) count++;
            }
            if (count > marks && !InDanger(here + direction * 2.5f, 0.3f)) { marks = count; best = direction; }
        }
        return best;
    }
    private static bool Marked(EnemyBase enemy) => enemy.TryGetComponent(out ResonanceMark mark) && mark.IsMarked;
    private Vector2 NearestGem(Vector2 here)
    {
        var filter = new ContactFilter2D { useTriggers = true }; filter.SetLayerMask(LayerMask.GetMask("Gem"));
        int count = Physics2D.OverlapCircle(here, 9f, filter, gems); Vector2 best = Vector2.zero; float nearest = float.MaxValue;
        for (int i = 0; i < count; i++) { Vector2 offset = (Vector2)gems[i].transform.position - here; if (offset.sqrMagnitude < nearest) { nearest = offset.sqrMagnitude; best = offset; } }
        return best.normalized;
    }

    // ---------- Reading the warnings on the ground ----------
    private static readonly Dictionary<Type, List<FieldInfo>> WarningFields = new Dictionary<Type, List<FieldInfo>>();
    private void FindDangers(List<EnemyBase> enemies)
    {
        dangers.Clear();
        foreach (var enemy in enemies)
        {
            if (!WarningFields.TryGetValue(enemy.GetType(), out var fields))
            {
                WarningFields[enemy.GetType()] = fields = new List<FieldInfo>();
                for (var type = enemy.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                    foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                        if (field.FieldType == typeof(CombatTelegraph) || field.FieldType == typeof(List<CombatTelegraph>)) fields.Add(field);
            }
            foreach (var field in fields)
            {
                object value = field.GetValue(enemy);
                if (value is CombatTelegraph one) { if (one.Visible) dangers.Add(one.Shape); }
                else if (value is List<CombatTelegraph> many) foreach (var item in many) if (item != null && item.Visible) dangers.Add(item.Shape);
            }
        }
        shots = game.ActiveBoss != null ? FindObjectsByType<HostileProjectile>(FindObjectsSortMode.None) : Array.Empty<HostileProjectile>();
    }
    private bool InDanger(Vector2 point, float margin) { foreach (var shape in dangers) if (Contains(shape, point, margin)) return true; return false; }
    private static bool Contains(in GroundShape shape, Vector2 point, float margin)
    {
        Vector2 offset = point - shape.center;
        switch (shape.kind)
        {
            case GroundShape.Kind.Ellipse: return new Vector2(offset.x / (shape.size.x + margin), offset.y / (shape.size.y + margin)).sqrMagnitude < 1f;
            case GroundShape.Kind.Lane: return FromLine(offset, shape.direction, shape.size.x) < shape.size.y + margin;
            case GroundShape.Kind.Cone: return offset.magnitude < shape.size.x + shape.rounding + margin && Vector2.Angle(offset, shape.direction) * Mathf.Deg2Rad < shape.size.y + 0.2f;
            default:
                for (int i = 0; i < shape.count; i++)
                    if (FromLine(offset, Quaternion.Euler(0f, 0f, (i - (shape.count - 1) * 0.5f) * shape.spread * Mathf.Rad2Deg) * shape.direction, shape.size.x) < 0.2f + margin) return true;
                return false;
        }
    }
    private static float FromLine(Vector2 offset, Vector2 direction, float length) => Vector2.Distance(offset, direction * Mathf.Clamp(Vector2.Dot(offset, direction), 0f, length));
}
#endif
