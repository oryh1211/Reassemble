using UnityEngine;

internal sealed class LinkAudio2D
{
    private readonly AudioSource musicSource;
    private readonly AudioSource[] actionSources;

    public LinkAudio2D(Transform root, Object context, float musicVolume)
    {
        musicSource = CreateSound(root, context, "AfterHours", true);
        actionSources = new[]
        {
            CreateSound(root, context, "Head", false),
            CreateSound(root, context, "Arm", false),
            CreateSound(root, context, "Leg", false),
            CreateSound(root, context, "Split", false)
        };
        if (musicSource)
            musicSource.volume = musicVolume;
    }

    public void StartMusic()
    {
        if (musicSource && musicSource.clip)
            musicSource.Play();
    }

    public void SetMusicVolume(float volume)
    {
        if (musicSource)
            musicSource.volume = volume;
    }

    public void PlayAction(int index, bool alternate, float actionVolume)
    {
        if (actionSources == null || index < 0 || index >= actionSources.Length)
            return;
        AudioSource source = actionSources[index];
        if (!source || !source.clip)
            return;
        source.pitch = alternate ? 1.035f : 1f;
        source.volume = actionVolume;
        source.PlayOneShot(source.clip);
    }

    public void PlayThrow(LinkPart part, float actionVolume)
    {
        bool arm = part == LinkPart.LeftArm || part == LinkPart.RightArm;
        PlayAction(part == LinkPart.Head ? 0 : arm ? 1 : 2,
            part == LinkPart.RightArm || part == LinkPart.RightLeg,
            actionVolume);
    }

    private static AudioSource CreateSound(Transform root, Object context, string clipName, bool loop)
    {
        AudioSource source = root.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = loop;
        source.clip = Resources.Load<AudioClip>("LinkSounds/" + clipName);
        if (!source.clip)
            Debug.LogWarning("Missing LinkSounds/" + clipName, context);
        return source;
    }
}
