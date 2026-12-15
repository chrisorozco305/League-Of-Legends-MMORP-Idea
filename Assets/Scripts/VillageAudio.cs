using System.Collections.Generic;
using UnityEngine;

/// <summary>Scene-owned music, ambience and pooled positional one-shots.</summary>
[DisallowMultipleComponent]
public sealed class VillageAudio : MonoBehaviour
{
    static VillageAudio current;
    readonly Dictionary<string, AudioClip> clips = new();
    readonly Dictionary<string, float> nextAllowed = new();
    readonly AudioSource[] voices = new AudioSource[16];
    Transform player;
    Vector3 previous;
    float travel;
    int nextVoice;

    void Awake()
    {
        current = this;
        foreach (var clip in Resources.LoadAll<AudioClip>("Village/Audio"))
            clips[clip.name] = clip;
        for (int i = 0; i < voices.Length; ++i)
        {
            var source = voices[i] = NewSource("Village SFX");
            source.dopplerLevel = 0;
            source.spatialBlend = .49f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 10;
            source.maxDistance = 38;
        }
    }

    AudioSource NewSource(string label)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(transform, false);
        var source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    void Start()
    {
        Loop("music", .21f);
        Loop("ambience", .082f);
        var champion = FindAnyObjectByType<ChampionController>();
        if (!champion) return;
        player = champion.transform;
        previous = player.position;
    }

    void Loop(string key, float volume)
    {
        if (!clips.TryGetValue(key, out var clip)) return;
        var src = NewSource(key);
        src.clip = clip;
        src.volume = volume;
        src.loop = true;
        src.Play();
    }

    void LateUpdate()
    {
        if (!player) return;
        float delta = Vector3.Distance(previous, player.position);
        previous = player.position;
        if (delta < .001f || delta > 2.5f)
        {
            travel = 0;
            return;
        }
        travel += delta;
        if (travel >= 1.38f)
        {
            travel -= 1.38f;
            Play("step", previous);
        }
    }

    public static void Play(string key, Vector3 position)
    {
        if (current) current.Trigger(key, position);
    }

    void Trigger(string key, Vector3 position)
    {
        if (!clips.TryGetValue(key, out var clip)) return;
        if (nextAllowed.TryGetValue(key, out float deadline) && Time.time < deadline) return;
        nextAllowed[key] = Time.time + (key == "step" ? .14f : key == "hurt" ? .35f : .075f);
        var src = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        src.transform.position = position;
        src.clip = clip;
        src.volume = key switch
        {
            "step" or "click" => .12f,
            "wolf" or "hit" or "passive" => .24f,
            "r" or "level" => .62f,
            "attack" => .33f,
            _ => .44f
        };
        // Keep the meteor impact exactly 800ms after cast and fanfares in key.
        src.pitch = key switch
        {
            "step" or "talk" or "baker" or "knight" or "pig" or "wolf" => Random.Range(.88f, 1.14f),
            "hit" or "attack" or "hurt" => Random.Range(.94f, 1.06f),
            _ => 1f
        };
        src.Play();
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }
}
