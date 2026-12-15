using UnityEngine;

// One short-lived hierarchy per cast. All strokes share the same unlit material.
public sealed class WizardFx : MonoBehaviour
{
    static Material ink;
    Color tint;
    float start, duration;
    Vector3 travel;
    bool expand, orbit;
    LineRenderer[] strokes;
    Light flash;

    static WizardFx Create(string name, Vector3 p, Color c, float seconds, int count)
    {
        if (!ink) ink = new Material(Shader.Find("Sprites/Default"));
        var fx = new GameObject(name).AddComponent<WizardFx>();
        fx.transform.position = p;
        fx.tint = c;
        fx.start = Time.time;
        fx.duration = seconds;
        fx.strokes = new LineRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var line = new GameObject("Arc").AddComponent<LineRenderer>();
            line.transform.SetParent(fx.transform, false);
            line.useWorldSpace = false;
            line.sharedMaterial = ink;
            line.startColor = Color.Lerp(c, Color.white, .45f);
            line.endColor = c;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fx.strokes[i] = line;
        }
        fx.flash = fx.gameObject.AddComponent<Light>();
        fx.flash.color = c;
        fx.flash.range = 5;
        fx.flash.intensity = 3;
        return fx;
    }

    void Ring(int index, float radius, int count, int step, float width)
    {
        LineRenderer line = strokes[index];
        line.loop = true;
        line.positionCount = count;
        line.widthMultiplier = width;
        for (int j = 0; j < count; j++)
            line.SetPosition(j, Quaternion.Euler(0, j * 360f * step / count, 0) * Vector3.forward * radius);
    }

    public static void Ward(Transform hero, Color c)
    {
        var fx = Create("Verdant ward", hero.position + Vector3.up, c, 3, 3);
        fx.transform.SetParent(hero, true);
        fx.orbit = true;
        for (int i = 0; i < 3; i++)
        {
            fx.Ring(i, 1.1f, 48, 1, .045f);
            fx.strokes[i].transform.localRotation = Quaternion.Euler(52, i * 120, 0);
        }
    }

    public static void Lance(Vector3 a, Vector3 b, Color c)
    {
        var fx = Create("Ice lance", a + Vector3.up, c, .36f, 3);
        for (int i = 0; i < 3; i++)
        {
            var line = fx.strokes[i];
            line.positionCount = 48;
            line.startWidth = i == 0 ? .28f : .06f;
            line.endWidth = .01f;
            for (int j = 0; j < 48; j++)
            {
                Vector3 span = b - a;
                Vector3 helix = Quaternion.AngleAxis(25 * j, span) * Vector3.up * ((i == 0) ? 0 : i == 1 ? .3f : -.3f);
                line.SetPosition(j, span * (j / 47f) + helix);
            }
        }
    }

    public static void Meteor(Vector3 p, float radius, Color c)
    {
        var glyph = Create("Impact zone", p + .18f * Vector3.up, c, .8f, 2);
        glyph.Ring(0, radius, 64, 1, .1f);
        glyph.Ring(1, radius, 7, 3, .06f);
        var path = new Vector3(-3, 11, 2);
        var fx = Create("Falling star", p + path, c, .8f, 5);
        fx.travel = -path;
        for (int i = 0; i < 4; i++)
        {
            fx.Ring(i, .66f, 12, 1, .34f);
            fx.strokes[i].transform.localRotation = Quaternion.Euler(70, i * 45, 0);
        }
        var tail = fx.strokes[4];
        tail.startWidth = 1.2f;
        tail.endWidth = .02f;
        tail.SetPosition(0, Vector3.zero);
        tail.SetPosition(1, path * .46f);
    }

    public static void Pulse(Vector3 p, float radius, Color c)
    {
        var fx = Create("Shockwave", p + .26f * Vector3.up, c, .58f, 3);
        fx.expand = true;
        fx.Ring(0, radius, 64, 1, .16f);
        fx.Ring(1, radius * .92f, 64, 1, .055f);
        fx.Ring(2, radius * .92f, 9, 4, .06f);
        fx.transform.localScale = Vector3.one * .1f;
    }

    public static void Sparks(Vector3 p, Color c)
    {
        var fx = Create("Sparks", p, c, .34f, 8);
        fx.expand = true;
        for (int i = 0; i < 8; i++)
        {
            Vector3 dir = Quaternion.Euler(0, i * 45, 0) * new Vector3(.8f, .3f + .6f * (i % 2), 0);
            var line = fx.strokes[i];
            line.startWidth = .095f;
            line.endWidth = 0;
            line.SetPosition(0, dir * .38f);
            line.SetPosition(1, dir);
        }
    }

    void Update()
    {
        float t = (Time.time - start) / duration;
        if (t >= 1) { Destroy(gameObject); return; }
        if (orbit) transform.Rotate(0, 170 * Time.deltaTime, 0);
        if (expand) transform.localScale = Vector3.one * (1 - Mathf.Pow(1 - t, 4));
        transform.position += travel * (Time.deltaTime / duration);
        float alpha = 1 - t * t;
        flash.intensity = 3 * alpha;
        Color c = tint;
        c.a = alpha;
        foreach (var line in strokes)
        {
            line.startColor = Color.Lerp(c, new Color(1,1,1,alpha), .5f);
            line.endColor = c;
        }
    }
}
