using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class WizardKit : MonoBehaviour
{
    public static bool InputBlocked;
    public static readonly string[] Names = { "Lance", "Ward", "Nova", "Meteor", "Kindling" };
    public static readonly Color[] Colors = {
        new Color(.33f,.85f,1), new Color(.37f,1,.71f), new Color(.78f,.57f,1),
        new Color(1,.46f,.28f), new Color(1,.79f,.33f)
    };
    static readonly Key[] Keys = { Key.Q, Key.W, Key.E, Key.R };
    static readonly float[] Recharge = { 3, 12, 7, 24 };
    readonly float[] ready = new float[4];
    readonly HashSet<Health> struck = new HashSet<Health>();
    ChampionCombat combat;
    Health self;
    float castLock, noticeEnd;
    string notice;

    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }
    public int Needed => 50 * (Level + 1);
    public float Power => 1f + (Level - 1) * .12f;
    public float SpellDamage(int i) => Power * (i switch { 0 => 38, 2 => 32, 3 => 90, _ => 0 });
    public string Notice => Time.time < noticeEnd ? notice : "";
    public float Remaining(int i) => Mathf.Max(0, ready[i] - Time.time);
    public float CooldownFraction(int i) => Remaining(i) / Recharge[i];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetInput() => InputBlocked = false;

    void Awake()
    {
        combat = GetComponent<ChampionCombat>();
        self = GetComponent<Health>();
    }

    public void Award(int xp)
    {
        if (xp <= 0) return;
        Xp += xp;
        int previous = Level;
        while (Xp >= Needed)
        {
            Xp -= Needed;
            Level++;
            self.SetMax(self.Max + 15);
        }
        if (Level != previous)
        {
            VillageAudio.Play("level", transform.position);
            int gains = Level - previous;
            Notify($"LEVEL {Level}    +{15 * gains} HP   /   +{12 * gains}% base damage", 3);
            WizardFx.Pulse(transform.position, 2.3f, Colors[4]);
        }
        else Notify($"+{xp} XP", 1.4f);
    }

    void Notify(string text, float duration)
    {
        notice = text;
        noticeEnd = Time.time + duration;
    }

    public void Respawn()
    {
        combat.CancelOrders();
        Notify("Returned to the village", 2);
    }

    void Update()
    {
        if (!combat.enabled || InputBlocked || !self.IsAlive || Keyboard.current == null) return;
        for (int i = 0; i < Keys.Length; i++)
        {
            if (!Keyboard.current[Keys[i]].wasPressedThisFrame) continue;
            Vector3 aim = transform.position;
            if (i == 0 || i == 3)
            {
                if (Mouse.current == null || !Camera.main) return;
                Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (Physics.Raycast(ray, out var hit, 500, combat.TargetMask)
                    && hit.collider.GetComponentInParent<Health>() is Health victim && victim != self)
                    aim = victim.transform.position;
                else if (!GetComponent<ChampionController>().TryGetGroundPoint(Mouse.current.position.ReadValue(), out aim))
                    return;
            }
            Cast(i, aim);
            break;
        }
    }

    public bool Cast(int i, Vector3 aim)
    {
        if (i < 0 || i >= ready.Length || InputBlocked || !self.IsAlive ||
            !combat.enabled || Time.time < castLock || Remaining(i) > 0) return false;
        castLock = Time.time + .45f;
        ready[i] = Time.time + Recharge[i];
        Vector3 p = transform.position;
        Vector3 dir = Vector3.ProjectOnPlane(aim - p, Vector3.up);
        combat.BeginSpell(dir, i);
        VillageAudio.Play("qwer"[i].ToString(), p);
        Color c = Colors[i];
        switch (i)
        {
            case 0:
                Vector3 end = p + (dir.sqrMagnitude < .01f ? transform.forward : dir.normalized) * 12;
                WizardFx.Lance(p, end, c);
                Hit(p, end, .72f, SpellDamage(i), c);
                break;
            case 1:
                self.WardUntil = Time.time + 3;
                self.Heal(self.Max * .25f);
                WizardFx.Ward(transform, c);
                break;
            case 2:
                WizardFx.Pulse(p, 5, c);
                Hit(p, p, 5, SpellDamage(i), c);
                break;
            case 3:
                StartCoroutine(Meteor(p + Vector3.ClampMagnitude(dir, 13), c));
                break;
        }
        return true;
    }

    IEnumerator Meteor(Vector3 p, Color c)
    {
        WizardFx.Meteor(p, 4.5f, c);
        yield return new WaitForSeconds(.8f);
        WizardFx.Pulse(p, 4.5f, c);
        Hit(p, p, 4.5f, SpellDamage(3), c);
    }

    void Hit(Vector3 a, Vector3 b, float radius, float damage, Color color)
    {
        struck.Clear();
        Vector3 lift = .55f * Vector3.up;
        bool kindled = false;
        foreach (Collider col in Physics.OverlapCapsule(a + lift, b + lift, radius, combat.TargetMask))
        {
            var h = col.GetComponentInParent<Health>();
            if (!h || !h.IsAlive || h == self || !struck.Add(h)) continue;
            bool burning = h.TryGetComponent<BurnEffect>(out _);
            if (burning && !kindled)
            {
                VillageAudio.Play("passive", h.transform.position);
                kindled = true;
            }
            WizardFx.Sparks(h.transform.position + lift, burning ? Colors[4] : color);
            h.TakeDamage(damage * (burning ? 1.25f : 1f));
            BurnEffect.Apply(h, 3, 12, .5f);
        }
    }
}
