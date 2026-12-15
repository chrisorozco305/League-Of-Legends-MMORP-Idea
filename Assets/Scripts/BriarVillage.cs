using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class BriarVillage : MonoBehaviour
{
    public Transform Hero {get; private set;}
    static readonly Vector3 SpawnPoint=new(0,0,-2);
    readonly List<VillageResident> people=new();
    readonly HashSet<string> petted=new();
    Camera eye;
    NavMeshAgent player;
    Health life;
    WizardKit kit;
    ChampionController controller;
    VillageResident pending,speaker;
    int quest, wolves;
    string line;
    float nextFollow, lastDamage;
    GUIStyle label;
    static readonly Color Ink=new(.035f,.08f,.12f,.91f);
    static readonly Color Gold=new(1,.8f,.43f);
    static readonly Color Cream=new(1,.96f,.86f);

    // Stop the arena's agents before they try to register on the obsolete bake.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Prepare()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="SampleScene") return;
        foreach(var root in scene.GetRootGameObjects())
        {
            if(root.GetComponent<EnemyAI>()) root.SetActive(false);
            if(root.GetComponent<ChampionController>()) root.GetComponent<NavMeshAgent>().enabled=false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="SampleScene" || !FindAnyObjectByType<ChampionController>()) return;
        new GameObject("Briarwick").AddComponent<BriarVillage>().Load(scene);
    }

    void Load(Scene scene)
    {
        controller=FindAnyObjectByType<ChampionController>();
        Hero=controller.transform;
        kit=Hero.GetComponent<WizardKit>();
        life=Hero.GetComponent<Health>();
        player=Hero.GetComponent<NavMeshAgent>();
        eye=Camera.main;
        player.enabled=false;
        foreach(var enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
        foreach(var root in scene.GetRootGameObjects())
        {
            if(root.name=="Cube" || root.name.StartsWith("Cylinder") || root.GetComponent<EnemyAI>())
                root.SetActive(false);
        }
        gameObject.AddComponent<VillageAudio>();
        gameObject.AddComponent<BriarLandscape>().Build(Hero);
        Hero.SetPositionAndRotation(SpawnPoint,Quaternion.Euler(0,155,0));
        player.enabled=true;
        player.autoBraking=true;
        controller.Village=this;
        life.OnDeath+=Return;
        eye.GetComponent<MobaCamera>().VillageView();
        eye.fieldOfView=48;
        var sun=GameObject.Find("Directional Light")?.GetComponent<Light>();
        if(sun)
        {
            sun.transform.rotation=Quaternion.Euler(49,-36,0);
            sun.color=new Color(1,.91f,.77f);
            sun.intensity=1.48f;
            sun.shadowStrength=.74f;
            sun.shadows=LightShadows.Soft;
        }
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.77f,.86f,1);
        RenderSettings.ambientEquatorColor=new Color(.62f,.66f,.76f);
        RenderSettings.ambientGroundColor=new Color(.49f,.39f,.35f);
        RenderSettings.fog=false;

        Spawn("Farmer","Mara",-3,1);
        Spawn("Baker","Nell",-6,.85f);
        Spawn("Farmer","Perrin",-15,-2);
        Spawn("Baker","Ada",4,5);
        Spawn("Pig","Truffle",-17,-6);
        Spawn("Pig","Turnip",-20,-7);
        Spawn("Pig","Pip",-8,-2);
        Spawn("Knight","Sir Orin",9,-1);
        Spawn("Knight","Dame Ash",2,11);
        Spawn("Knight","Sir Hew",-11,1);
        Spawn("Wolf","Grey wolf",23,1);
        Spawn("Wolf","Grey wolf",26,-6);
        Spawn("Wolf","Grey wolf",27,7);
        Spawn("Wolf","Grey wolf",29,-12);
    }

    void Spawn(string type,string title,float x,float z)
    {
        if(!NavMesh.SamplePosition(new Vector3(x,0,z),out var hit,4,NavMesh.AllAreas))
        {
            Debug.LogError("No path for "+title);
            return;
        }
        var go=new GameObject(title);
        go.transform.SetParent(transform);
        go.transform.SetPositionAndRotation(hit.position,Quaternion.Euler(0,x>0?220:140,0));
        if(type=="Wolf" || type=="Knight") go.layer=LayerMask.NameToLayer("Enemy");
        var resident=go.AddComponent<VillageResident>();
        resident.Configure(this,type,hit.position);
        people.Add(resident);
    }

    public void Hurt(float amount)
    {
        Leave();
        lastDamage=Time.time;
        VillageAudio.Play("hurt",Hero.position);
        life.TakeDamage(amount);
    }

    void Return(Health _)
    {
        Leave();
        controller.Stop();
        foreach(var p in people) p.ResetThreat();
        player.Warp(SpawnPoint);
        eye.GetComponent<MobaCamera>().SnapToTarget();
    }

    public void Defeated(VillageResident other)
    {
        bool wolf=other.Kind=="Wolf";
        if(wolf && quest<2) wolves=Mathf.Min(2,wolves+1);
        kit.Award(wolf?55:80);
        people.Remove(other);
        StartCoroutine(Replace(other.Kind,other.name,other.Home));
    }

    IEnumerator Replace(string type,string title,Vector3 home)
    {
        yield return new WaitForSeconds(35);
        Spawn(type,title,home.x,home.z);
    }

    public void Leave()
    {
        if(speaker) speaker.Talking=false;
        pending=speaker=null;
        WizardKit.InputBlocked=false;
    }

    public bool Interact(Ray ray)
    {
        Leave();
        if(!Physics.Raycast(ray,out var hit,200) || !hit.collider.TryGetComponent<VillageResident>(out var person) || !person.Friendly) return false;
        controller.Stop();
        pending=person;
        nextFollow=0;
        return true;
    }

    void Talk()
    {
        speaker=pending;
        pending=null;
        controller.Stop();
        speaker.Greet();
        WizardKit.InputBlocked=true;
        var dir=speaker.transform.position-Hero.position;
        dir.y=0;
        if(dir.sqrMagnitude>.01f) Hero.rotation=Quaternion.LookRotation(dir);
        switch(speaker.name)
        {
            case "Mara":
                if(quest==2) line="The flock is home. I even counted the lamb that always hides under the cart.";
                else if(wolves>=2)
                {
                    quest=2;
                    life.Heal(life.Max);
                    kit.Award(100);
                    VillageAudio.Play("quest",Hero.position);
                    line="Two grey pelts! The flock can cross again. Have a warm meal on me.   +100 XP";
                }
                else
                {
                    quest=1;
                    line="Wolves chased my flock over the east bridge. Follow the road right, drive off two wolves and come back to me.";
                }
                break;
            case "Nell":
                life.Heal(life.Max);
                line="Here, try a honey roll. Still warm enough to melt the butter.   Health restored.";
                break;
            case "Ada": line="The watch keeps the peace here. Mind where that meteor lands. A scorched knight holds a grudge."; break;
            case "Perrin": line="Pip got through the fence again. If you find a pig by the market, give him a scratch behind the ears."; break;
            default:
                bool first=petted.Add(speaker.name);
                if(first) kit.Award(15);
                line=speaker.name+" noses your hand and gives a happy snort."+(first?"   +15 XP":"");
                break;
        }
    }

    void Update()
    {
        if(Time.time-lastDamage>8) life.Heal(2*Time.deltaTime);
        if(speaker)
        {
            if(Keyboard.current!=null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                Leave();
            return;
        }
        if(!pending) return;
        if(Hero.GetComponent<ChampionCombat>().Target) { Leave(); return; }
        if(Vector3.Distance(Hero.position,pending.transform.position)<2.5f && !player.Raycast(pending.transform.position,out _))
            Talk();
        else if(Time.time>nextFollow)
        {
            player.SetDestination(pending.transform.position);
            nextFollow=Time.time+.25f;
        }
    }

    void Fill(Rect r,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void Caption(Rect rect,string text,int size,Color color,bool center=false)
    {
        label.fontSize=size;
        label.normal.textColor=color;
        label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        GUI.Label(rect,text,label);
    }

    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || !eye) return;
        label??=new GUIStyle(GUI.skin.label){wordWrap=true,padding=new RectOffset()};
        float scale=Mathf.Clamp(Screen.height/900f,.8f,2);
        float w=Screen.width/scale,h=Screen.height/scale;
        var prior=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        foreach(var p in people)
        {
            if(!p.Alive || Vector3.Distance(Hero.position,p.transform.position)>14) continue;
            var screen=eye.WorldToScreenPoint(p.transform.position+Vector3.up*p.Height);
            if(screen.z<0) continue;
            float x=screen.x/scale, y=h-screen.y/scale-(p.Friendly?14:29);
            bool goal=p.name=="Mara" && quest!=2;
            string title=(goal?(wolves==2?"?   ":"!   "):"")+p.name;
            label.fontSize=15;
            float width=label.CalcSize(new GUIContent(title)).x+20;
            Rect rect=new(x-width*.5f,y-11,width,22);
            Fill(rect,Ink);
            Caption(rect,title,15,goal?Gold:p.Hostile?new Color(1,.52f,.42f):Cream,true);
        }
        string objective=quest==2?"The flock is safe":wolves>=2?"Return to Mara in the square":quest==0?"Speak to Mara in the square":$"East bridge    /    Wolves    {wolves} of 2";
        Fill(new Rect(22,22,292,75),Ink);
        Fill(new Rect(22,22,3,75),Gold);
        Caption(new Rect(40,29,260,24),"B R I A R W I C K",17,Gold);
        Caption(new Rect(40,55,260,30),objective,17,Cream);
        if(Time.timeSinceLevelLoad<16 && !speaker)
        {
            Fill(new Rect(w-314,22,292,75),Ink);
            Caption(new Rect(w-300,29,270,27),"Click to walk, talk or attack",17,Cream);
            Caption(new Rect(w-300,55,270,28),"Hover a spell to see its effects",15,Gold);
        }
        if(speaker)
        {
            float width=Mathf.Min(w-60,640);
            float x=(w-width)/2,y=h-286;
            Fill(new Rect(x,y,width,125),Ink);
            Fill(new Rect(x,y,width,2),Gold);
            Caption(new Rect(x+22,y+11,width-40,26),speaker.name,21,Gold);
            Caption(new Rect(x+22,y+36,width-44,56),line,18,Cream);
            Caption(new Rect(x+22,y+93,width-44,24),"Click to continue",14,Gold);
        }
        GUI.matrix=prior;
    }
}
