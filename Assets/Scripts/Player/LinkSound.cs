using UnityEngine;

internal sealed class LinkAudio2D
{
    private static readonly string[] Tracks =
        { "AfterHours", "Graffiti", "Watercolor", "Collage", "Cyber" };
    private readonly AudioClip[] clips = new AudioClip[Tracks.Length];
    private AudioSource current, previous;
    private float fade = 1f;
    private const float FadeSeconds = 0.85f;
    private static readonly string[] Actions = { "Head", "Arm", "Leg", "Split" };
    private readonly AudioSource[] actionSources = new AudioSource[Actions.Length];
    private readonly AudioClip[,] actionClips = new AudioClip[Tracks.Length, Actions.Length];

    public LinkAudio2D(Transform root, Object context, float musicVolume)
    {
        for (int i = 0; i < Tracks.Length; i++)
        {
            clips[i] = Resources.Load<AudioClip>("LinkSounds/" + Tracks[i]);
            if (!clips[i])
                Debug.LogWarning("Missing LinkSounds/" + Tracks[i], context);
        }
        current = CreateChannel(root, true);
        previous = CreateChannel(root, true);
        current.volume = musicVolume;
        for (int action = 0; action < Actions.Length; action++)
        {
            actionSources[action] = CreateChannel(root, false);
            for (int style = 0; style < Tracks.Length; style++)
            {
                string name = ((LinkStyleKind)style).ToString() + Actions[action];
                var clip = Resources.Load<AudioClip>("LinkSounds/" + name);
                if (!clip)
                {
                    Debug.LogWarning("Missing LinkSounds/" + name, context);
                    clip = Resources.Load<AudioClip>("LinkSounds/" + Actions[action]);
                }
                actionClips[style, action] = clip;
            }
        }
    }

    private static AudioSource CreateChannel(Transform root, bool loop)
    {
        var source = root.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = loop;
        source.volume = 0f;
        return source;
    }

    public void UpdateMusic(LinkStyleKind style, float volume)
    {
        if (!current || !previous) return;
        var clip = clips[(int)style];
        if (!clip) clip = clips[0];
        if (!clip) return;

        // Finish an interrupted transition quickly before reusing either audible channel.
        bool thirdTrack = fade < 1f && current.clip != clip && previous.clip != clip;
        if (!thirdTrack && current.clip != clip)
        {
            if (previous.clip == clip && previous.isPlaying)
            {
                (previous, current) = (current, previous);
                fade = 1f - fade;
            }
            else
            {
                (previous, current) = (current, previous);
                current.Stop();
                current.clip = clip;
                current.volume = 0f;
                current.Play();
                fade = previous.isPlaying ? 0f : 1f;
            }
        }
        fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / (thirdTrack ? 0.12f : FadeSeconds));
        current.volume = volume * Mathf.Sin(fade * Mathf.PI * 0.5f);
        previous.volume = volume * Mathf.Sin((1f - fade) * Mathf.PI * 0.5f);
        if (fade >= 1f && previous.clip)
        {
            previous.Stop();
            previous.clip = null;
        }
    }

    public void PlayAction(LinkStyleKind style, int index, bool alternate, float actionVolume)
    {
        if (index < 0 || index >= actionSources.Length)
            return;
        AudioSource source = actionSources[index];
        var clip = actionClips[(int)style, index];
        if (!source || !clip)
            return;
        source.pitch = alternate ? 1.035f : 1f;
        source.volume = actionVolume;
        source.PlayOneShot(clip);
    }

    public void PlayThrow(LinkStyleKind style, LinkPart part, float actionVolume)
    {
        bool arm = part == LinkPart.LeftArm || part == LinkPart.RightArm;
        PlayAction(style, part == LinkPart.Head ? 0 : arm ? 1 : 2,
            part == LinkPart.RightArm || part == LinkPart.RightLeg,
            actionVolume);
    }
}
