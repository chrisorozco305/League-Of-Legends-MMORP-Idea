using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class ChampionHud : MonoBehaviour
{
    [SerializeField] Health champion;
    [SerializeField] string playerTag = "Player";

    WizardKit kit;
    RectTransform health, xp, tip;
    TextMeshProUGUI rank, life, progress, hint;
    readonly RectTransform[] slots = new RectTransform[5];
    readonly RectTransform[] shade = new RectTransform[4];
    readonly TextMeshProUGUI[] timers = new TextMeshProUGUI[4];
    static readonly string[] Tips = {
        "Q   /   Lance     Pierce enemies toward the cursor for {0:0} damage.   3s",
        "W   /   Ward     Heal 25% and halve incoming damage for 3s.   12s",
        "E   /   Nova     Hit nearby enemies for {0:0} damage.   7s",
        "R   /   Meteor     Strike near the cursor after 0.8s for {0:0} damage.   24s",
        "Passive   /   Kindling     Attacks and spells ignite for 3s. Spells deal +25% to burning foes."
    };

    public void Rebind()
    {
        var player = GameObject.FindGameObjectWithTag(playerTag);
        champion = player ? player.GetComponent<Health>() : null;
        kit = player ? player.GetComponent<WizardKit>() : null;
    }

    static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var panel = Rect(name, parent, Vector2.zero, Vector2.zero, new Vector2(x,y), new Vector2(w,h));
        AddImage(panel,color);
        return panel;
    }

    static TextMeshProUGUI Label(Transform parent, string value, float x, float y, float w, float size, Color color)
    {
        var rect = Rect("Caption", parent, Vector2.zero, Vector2.zero, new Vector2(x,y), new Vector2(w,24));
        return Text("Text", rect, value, size, color, TextAlignmentOptions.Center);
    }

    void Start()
    {
        Rebind();
        var root = new GameObject("Wizard HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = .5f;
        var bottom = new Vector2(.5f,0);
        var frame = Rect("Frame", root.transform, bottom, bottom, new Vector2(0,12), new Vector2(764,106));
        AddImage(frame, HudStyle.Gold);
        var plate = Stretched("Plate", frame, 2);
        AddImage(plate, HudStyle.PanelDark);
        rank = Label(plate, "", 12, 69, 276, 17, HudStyle.Gold);
        health = Panel(plate,"Life",16,41,268,24,new Color(.09f,.52f,.35f));
        life = Label(plate,"",16,41,268,16,Color.white);
        xp = Panel(plate,"Progress",16,10,268,23,new Color(.21f,.33f,.64f));
        progress = Label(plate,"",16,10,268,15,HudStyle.TextCream);
        for (int i=0; i<5; i++)
        {
            Color c = WizardKit.Colors[i];
            var slot = slots[i] = Panel(plate,WizardKit.Names[i],300+i*91,9,83,84,HudStyle.PanelSlate);
            Panel(slot,"Accent",0,82,83,2,c);
            Glyph(slot, i, c);
            Label(slot,WizardKit.Names[i],0,1,83,16,HudStyle.TextCream);
            if (i < 4)
            {
                shade[i] = Panel(slot,"Cooldown",0,0,83,82,new Color(0,.02f,.04f,.82f));
                timers[i] = Label(slot,"",0,31,83,25,Color.white);
            }
            Label(slot,i==4 ? "P" : "QWER"[i].ToString(),2,57,19,15,c);
        }
        tip = Panel(frame,"Hint",0,112,764,36,HudStyle.PanelDark);
        hint = Text("Tip",tip,"",16,HudStyle.TextCream,TextAlignmentOptions.Center);
        tip.gameObject.SetActive(false);
    }

    static void Glyph(Transform slot, int i, Color c)
    {
        void Line(float x, float y, float a, float b, float width=3)
        {
            Vector2 d = new Vector2(a-x,b-y);
            var stroke = Rect("Rune",slot,Vector2.zero,Vector2.one*.5f,
                new Vector2(44+(x+a)/2,51+(y+b)/2), new Vector2(d.magnitude,width));
            stroke.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            AddImage(stroke,c);
        }
        void Diamond(float r, float x=0, float y=0)
        {
            Line(x-r,y,x,y+r); Line(x,y+r,x+r,y);
            Line(x+r,y,x,y-r); Line(x,y-r,x-r,y);
        }
        switch(i)
        {
            case 0:
                Line(-15,-15,16,16,4); Line(0,11,16,16); Line(16,16,11,0);
                Line(-11,-1,-3,7,2); Line(1,-11,9,-3,2); break;
            case 1:
                Line(-14,10,0,16); Line(0,16,14,10); Line(-14,10,-11,-7);
                Line(14,10,11,-7); Line(-11,-7,0,-17); Line(0,-17,11,-7);
                Line(0,-5,0,7); Line(-6,1,6,1); break;
            case 2:
                Diamond(11); Line(0,-19,0,19); Line(-19,0,19,0);
                for (int x=-1;x<=1;x+=2)
                    for (int y=-1;y<=1;y+=2) Line(x*9,y*9,x*13,y*13,2);
                break;
            case 3:
                Diamond(10,-6,-6); Line(-16,-6,0,15); Line(-6,-16,15,0);
                Line(2,2,17,17,4); break;
            case 4:
                Diamond(6,0,-8); Line(-11,-9,-14,3); Line(-14,3,-9,0);
                Line(-9,0,0,18); Line(0,18,7,1); Line(7,1,13,7);
                Line(13,7,11,-9); break;
        }
    }

    void Update()
    {
        if (!champion) return;
        health.sizeDelta = new Vector2(268 * champion.Current / champion.Max,24);
        life.SetText("{0} / {1} HP",Mathf.Ceil(champion.Current),champion.Max);
        if (!kit) return;
        rank.SetText("WIZARD     /     LEVEL {0}",kit.Level);
        xp.sizeDelta = new Vector2(268f * kit.Xp / kit.Needed,23);
        progress.SetText("{0} / {1} XP",(float)kit.Xp,kit.Needed);
        int hovered = -1;
        for (int i=0; i<slots.Length; i++)
        {
            if (Mouse.current != null && RectTransformUtility.RectangleContainsScreenPoint(slots[i],Mouse.current.position.ReadValue()))
                hovered = i;
            if (i == 4) continue;
            shade[i].sizeDelta = new Vector2(83,82 * kit.CooldownFraction(i));
            if (kit.Remaining(i)>0) timers[i].SetText("{0}",Mathf.Ceil(kit.Remaining(i)));
            else timers[i].text = "";
        }
        tip.gameObject.SetActive(!WizardKit.InputBlocked && (hovered >= 0 || kit.Notice.Length > 0));
        if (hovered < 0) hint.text = kit.Notice;
        else hint.SetText(Tips[hovered], kit.SpellDamage(hovered));
    }
    // ---------- tiny UI builders ----------

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot,
                              Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretched(string name, Transform parent, float inset)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    static Image AddImage(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Text(string name, Transform parent, string content, float size,
                                Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }
}
