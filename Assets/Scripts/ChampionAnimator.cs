using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Locomotion and attack animation for a champion.
///
/// Reads agent.velocity rather than ChampionController.IsMoving, because
/// IsMoving is true the instant an order is issued - including through the
/// agent's acceleration ramp and while it brakes - so the feet would slide.
/// Velocity is what the model is genuinely doing.
///
/// Drives states by name via CrossFade rather than animator parameters, so the
/// controller needs no triggers or bools wired up. Same approach as EnemyAI.
///
/// Attacks hang off ChampionCombat.OnAttack, which fires on the actual shot.
/// Moving cancels the cast, matching League - you can walk out of your own
/// attack wind-down.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class ChampionAnimator : MonoBehaviour
{
    [Header("States")]
    [SerializeField] string idleState = "Idle";
    [SerializeField] string walkState = "Walk";
    [Tooltip("Leave empty if the model has no attack clip.")]
    [SerializeField] string attackState = "CastAttack";

    [Header("Attack")]
    [Tooltip("How long to hold the cast animation before returning to locomotion. Should match the clip length.")]
    [SerializeField] float attackDuration = 1.47f;
    [Tooltip("Let movement cut the cast animation short, League-style.")]
    [SerializeField] bool movementCancelsAttack = true;

    [Header("Tuning")]
    [Tooltip("Speed below which the champion counts as standing still.")]
    [SerializeField] float moveThreshold = 0.1f;
    [Tooltip("Scale walk playback to the agent's speed so the stride matches the ground.")]
    [SerializeField] bool matchSpeedToVelocity = true;
    [Tooltip("Agent speed the walk clip was authored for.")]
    [SerializeField] float referenceSpeed = 3.5f;
    [SerializeField] float crossFade = 0.12f;

    Animator animator;
    NavMeshAgent agent;
    ChampionCombat combat;

    string currentState;
    float attackHold;
    [System.Serializable]
    sealed class Gestures
    {
        public string[] bones;
        public int[] lengths;
        public Quaternion[] frames;
    }
    Gestures gestures;
    Transform[] joints;
    Quaternion[] basePose;
    bool applied;
    public bool HasGestures => gestures != null;
    float gestureStart;
    int offset, frameCount;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        combat = GetComponent<ChampionCombat>();
        if (!animator) return;
        var data = Resources.Load<TextAsset>("Village/Gestures");
        if (!data) return;
        gestures = JsonUtility.FromJson<Gestures>(data.text);
        var rig = animator.GetComponentsInChildren<Transform>(true);
        joints = System.Array.ConvertAll(gestures.bones, name =>
            System.Array.Find(rig, bone => bone.name == name));
        if (System.Array.Exists(joints, bone => !bone)) gestures = null;
        basePose = new Quaternion[joints.Length];
    }

    void OnEnable()
    {
        if (combat != null) combat.OnAttack += OnAttackFired;
    }

    void OnDisable()
    {
        if (combat != null) combat.OnAttack -= OnAttackFired;
    }

    void Update()
    {
        if (animator == null) return;
        if (applied)
        {
            for (int j = 0; j < joints.Length; j++) joints[j].localRotation = basePose[j];
            applied = false;
        }

        bool moving = agent.velocity.sqrMagnitude > moveThreshold * moveThreshold;

        // An actual move order, not just leftover momentum. TickCombat calls
        // ResetPath() and Fire() in the same frame, but ResetPath only clears
        // the path - velocity keeps decaying for several frames afterwards
        // (more so with autoBraking off). Cancelling on velocity therefore ate
        // the animation of the first attack after walking into range, every
        // time. hasPath goes false the instant the order is dropped.
        bool ordered = agent.hasPath && agent.remainingDistance > agent.stoppingDistance;

        if (attackHold > 0f)
        {
            attackHold -= Time.deltaTime;

            // walking out of a cast is allowed, and reads far better than
            // sliding across the ground mid-animation
            if (ordered && movementCancelsAttack) attackHold = 0f;
            else if (attackHold > 0f) return;
        }

        if (moving && ordered) frameCount = 0;
        Play(moving ? walkState : idleState);

        if (moving && matchSpeedToVelocity)
        {
            float ratio = agent.velocity.magnitude / Mathf.Max(0.01f, referenceSpeed);
            animator.speed = Mathf.Clamp(ratio, 0.4f, 2f);
        }
        else
        {
            animator.speed = 1f;
        }
    }

    void OnAttackFired()
    {
        frameCount = 0;
        if (string.IsNullOrEmpty(attackState) || animator == null) return;

        attackHold = attackDuration;
        animator.speed = 1f;
        Play(attackState, force: true);
    }

    public void Gesture(int slot)
    {
        if (gestures == null) { OnAttackFired(); return; }
        attackHold = 0;
        gestureStart = Time.time;
        offset = 0;
        for (int i = 0; i < slot; ++i) offset += gestures.lengths[i];
        frameCount = gestures.lengths[slot];
        Play(idleState);
    }

    // The animator supplies the base pose. Apply the Blender rotations from parent
    // to child in the wizard's frame, so the staff stays in its hand socket.
    void LateUpdate()
    {
        if (frameCount == 0) return;
        float sample = (Time.time - gestureStart) * 30;
        int frame = Mathf.FloorToInt(sample);
        if (frame >= frameCount - 1) { frameCount = 0; return; }
        Quaternion facing = transform.rotation;
        Quaternion inverse = Quaternion.Inverse(facing);
        for (int j = 0; j < joints.Length; ++j)
        {
            int a = (offset + frame) * joints.Length + j;
            var delta = Quaternion.Slerp(gestures.frames[a], gestures.frames[a+joints.Length], sample-frame);
            basePose[j] = joints[j].localRotation;
            joints[j].rotation = facing * delta * inverse * joints[j].rotation;
        }
        applied = true;
    }

    void Play(string state, bool force = false)
    {
        if (string.IsNullOrEmpty(state)) return;
        if (!force && currentState == state) return;

        currentState = state;
        animator.CrossFade(state, crossFade, 0, 0f);
    }
}
