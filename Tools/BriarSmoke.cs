// Copy into the throwaway build's Assets directory. Run its development player
// with -logFile <absolute-path> and graphics enabled. Exit 0 means all checks passed.
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class BriarSmoke : MonoBehaviour
{
    static readonly Vector3 Spawn = new Vector3(0,0,-2);
    float deadline;
    int failures;
    bool done;
    Mouse mouse;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var test = new GameObject("Briar Smoke").AddComponent<BriarSmoke>();
        test.deadline = Time.realtimeSinceStartup + 50;
        Application.logMessageReceived += test.Observe;
    }

    void Observe(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failures++;
    }

    void Update()
    {
        if (!done && Time.realtimeSinceStartup >= deadline)
        {
            Check(false,"deadline exceeded");
            Finish();
        }
    }

    void Finish()
    {
        done = true;
        if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        Application.logMessageReceived -= Observe;
        Debug.Log("[BriarSmoke] " + (failures == 0 ? "PASS" : $"FAIL ({failures} failures)"));
        Application.Quit(failures == 0 ? 0 : 1);
    }

    bool Check(bool ok, string label)
    {
        if (!ok) failures++;
        Debug.Log($"[BriarSmoke] {(ok ? "ok" : "FAILED")} {label}");
        return ok;
    }

    bool Approach(NavMeshAgent hero, Transform target)
    {
        Vector3 pos = target.position + Vector3.back * 2.5f;
        return NavMesh.SamplePosition(pos, out var snap, 2, NavMesh.AllAreas)
            && hero.Warp(snap.position);
    }

    IEnumerator Capture(string title)
    {
        var cam = Camera.main;
        var buffer = RenderTexture.GetTemporary(1440,900,24);
        var old = RenderTexture.active;
        var hud = GameObject.Find("Wizard HUD").GetComponent<Canvas>();
        hud.renderMode=RenderMode.ScreenSpaceCamera;
        hud.worldCamera=cam;
        hud.planeDistance=1;
        cam.targetTexture=buffer;
        yield return null;
        cam.Render();
        RenderTexture.active=buffer;
        var image = new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
        image.Apply();
        cam.targetTexture=null;
        RenderTexture.active=old;
        hud.renderMode=RenderMode.ScreenSpaceOverlay;
        RenderTexture.ReleaseTemporary(buffer);
        var dir = System.IO.Directory.GetParent(Application.dataPath).Parent.FullName;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,title+".png"), image.EncodeToPNG());
        Destroy(image);
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(2);
        Debug.Log($"[BriarSmoke] display {Screen.width} x {Screen.height}, focus {Application.isFocused}");
        yield return Capture("Square");
        yield return null;
        var wizard = GameObject.FindGameObjectWithTag("Player");
        var kit = wizard ? wizard.GetComponent<WizardKit>() : null;
        var hero = wizard ? wizard.GetComponent<NavMeshAgent>() : null;
        var hp = wizard ? wizard.GetComponent<Health>() : null;
        var residents = FindObjectsByType<VillageResident>(FindObjectsSortMode.None);
        VillageResident knight = null, wolf = null;
        bool baker = false, farmer = false, pig = false;
        foreach (var npc in residents)
        {
            switch(npc.Kind)
            {
                case "Baker": baker = true; break;
                case "Farmer": farmer = true; break;
                case "Pig": pig = true; break;
                case "Knight": knight = npc; break;
                case "Wolf": wolf = npc; break;
            }
        }
        Check(baker && farmer && pig,"farmer, baker and pig");
        if (!Check(kit && hp && hero && hero.isOnNavMesh && Camera.main, "wizard, camera and navigation") |
            !Check(knight && wolf,"knight and wolf present"))
        {
            Finish();
            yield break;
        }

        var start = wizard.transform.position;
        Check(wizard.GetComponent<ChampionAnimator>().HasGestures, "Blender gesture bindings");
        var path = new NavMeshPath();
        foreach (var resident in residents)
        {
            bool reachable = hero.CalculatePath(resident.Home,path) && path.status == NavMeshPathStatus.PathComplete;
            Check(reachable, "route to " + resident.name);
        }
        Check(!NavMesh.SamplePosition(new Vector3(16.5f,0,9),out _,1,NavMesh.AllAreas),"river is impassable off bridge");
        Check(!NavMesh.SamplePosition(new Vector3(-6,0,9),out _,1,NavMesh.AllAreas),"inn footprint blocked");
        Check(GameObject.Find("music").GetComponent<AudioSource>().isPlaying,"village score");
        Vector2 point = Camera.main.WorldToScreenPoint(start + Vector3.right * 2.5f);
        mouse = InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(mouse);
        mouse.MakeCurrent();
        var state = new MouseState { position = point };
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Right));
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return new WaitForSeconds(.95f);
        InputSystem.RemoveDevice(mouse);
        mouse = null;
        Check(Vector3.Distance(wizard.transform.position,start) > .4f, "right click moves wizard");
        wizard.GetComponent<ChampionController>().Stop();

        var mara = GameObject.Find("Mara");
        mouse = InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(mouse);
        mouse.MakeCurrent();
        point = Camera.main.WorldToScreenPoint(mara.transform.position+Vector3.up);
        InputSystem.QueueStateEvent(mouse,new MouseState {position=point}.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState {position=point});
        yield return new WaitForSeconds(2);
        Check(WizardKit.InputBlocked && mara.GetComponent<VillageResident>().Talking,"left click walks to Mara and opens dialogue");
        yield return Capture("Mara");
        yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState {position=point}.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState {position=point});
        yield return null;
        Check(!WizardKit.InputBlocked,"dialogue closes");
        InputSystem.RemoveDevice(mouse);
        mouse=null;
        hero.Warp(new Vector3(16,0,0));
        yield return new WaitForSeconds(.75f);
        yield return Capture("Bridge");
        yield return null;

        Check(Approach(hero,knight.transform), "approach knight");
        yield return new WaitForSeconds(.35f);
        Check(!knight.Hostile, "knight stays neutral");
        wizard.GetComponent<ChampionCombat>().AttackTarget(knight.transform);
        yield return new WaitForSeconds(1.45f);
        wizard.GetComponent<ChampionController>().Stop();
        Check(knight.Hostile,"knight retaliates on damage");

        Check(Approach(hero,wolf.transform),"approach wolf");
        yield return new WaitForSeconds(.2f);
        var target = wolf.GetComponent<Health>();
        int originalXp = kit.Xp;
        int originalLevel = kit.Level;
        float before = target.Current;
        var aim = wolf.transform.position;
        Check(kit.Cast(0,aim) && target.Current < before, "Q damages wolf");
        Check(!kit.Cast(0,aim),"Q cannot immediately repeat");
        yield return new WaitForSeconds(.55f);
        hp.TakeDamage(10);
        float wounded = hp.Current;
        Check(kit.Cast(1,aim) && hp.Current > wounded,"W heals");
        float restored = hp.Current;
        hp.TakeDamage(10);
        Check(Mathf.Approximately(restored-hp.Current,5), "ward halves damage");
        yield return new WaitForSeconds(.55f);
        Check(kit.Cast(2,aim),"E nova");
        yield return new WaitForSeconds(.55f);
        Check(kit.Cast(3,wolf ? wolf.transform.position : aim),"R meteor");
        yield return new WaitForSeconds(.57f);
        yield return Capture("Meteor");
        yield return new WaitForSeconds(.63f);
        Check(!target || !target.IsAlive,"wolf defeated by spells");
        Check(kit.Xp > originalXp || kit.Level > originalLevel,"combat rewards XP");
        var second = System.Array.Find(residents, p => p && p.Kind=="Wolf" && p.Alive);
        if (second) second.GetComponent<Health>().TakeDamage(999);
        var village = wizard.GetComponent<ChampionController>().Village;
        Check(Approach(hero,mara.transform),"return to square");
        int earned = kit.Xp;
        int rank = kit.Level;
        var ray = new Ray(mara.transform.position + Vector3.up*4, Vector3.down);
        village.Interact(ray);
        yield return new WaitForSeconds(1);
        Check(kit.Level>rank || kit.Xp >= earned+100,"turn in both wolves to Mara");
        village.Leave();
        earned=kit.Xp;
        village.Interact(ray);
        yield return new WaitForSeconds(.5f);
        Check(kit.Xp==earned,"quest cannot pay twice");
        village.Leave();
        int level = kit.Level;
        float oldMax = hp.Max;
        kit.Award(kit.Needed-kit.Xp);
        Check(kit.Level == level+1 && hp.Max == oldMax+15 && kit.Xp == 0,"XP advances level and stats");

        hp.TakeDamage(99999);
        yield return new WaitForSeconds(.65f);
        Check(hp && hp.IsAlive && Vector3.Distance(hp.transform.position,Spawn) < 1.5f, "death returns wizard to village");
        Finish();
    }
}
#endif
