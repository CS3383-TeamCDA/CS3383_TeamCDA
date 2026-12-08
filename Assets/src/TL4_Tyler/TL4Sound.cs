using UnityEngine;
using UnityEngine.SceneManagement;

internal static class TL4Sound
{
    internal enum Cue
    {
        Fire, Launch, Impact, Defeat, Explosion, BeamCharge, Beam, Charge
    }

    private static readonly AudioClip[] clips = new AudioClip[System.Enum.GetValues(typeof(Cue)).Length];

    internal static void Play(Component owner, Cue cue, Vector2 position, float volume)
    {
        if (!Application.isPlaying || !owner.gameObject.scene.isLoaded) return;

        int index = (int)cue;
        AudioClip clip = clips[index];
        if (clip == null)
        {
            clip = Resources.Load<AudioClip>("TL4Sfx/" + cue);
            clips[index] = clip;
        }
        if (clip == null) return;

        // Keep the tail audible if the enemy or projectile is destroyed by the same event.
        var voice = new GameObject("TL4 SFX " + cue);
        SceneManager.MoveGameObjectToScene(voice, owner.gameObject.scene);
        voice.transform.position = position;
        var source = voice.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 12f;
        source.maxDistance = 30f;
        source.Play();
        Object.Destroy(voice, clip.length + .1f);
    }
}
