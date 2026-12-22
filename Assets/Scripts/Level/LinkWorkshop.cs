using UnityEngine;
using System.Linq;

public static class LinkWorkshop
{
    public const float LegHeight=LinkBody2D.LegHeight;
    public const string Folder="Assets/Resources/Workshop";
    static LinkCampaignMap[] extra;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Refresh() => extra=null;
    static LinkCampaignMap[] Extra => extra ??= Resources.LoadAll<GameObject>("Workshop")
        .Select(g=>g.GetComponent<LinkCampaignMap>()).Where(m=>m && m.workshop && (!Application.isPlaying || Ready(m)))
        .OrderBy(m=>m.sortKey).ThenBy(m=>m.name,System.StringComparer.Ordinal).ToArray();
    // Keep incomplete drafts editable, but never spawn a player without a valid route.
    public static bool Ready(LinkCampaignMap m)
    {
        if(!m || !m.spawn || !m.exit || m.spawn.kind!=LinkPiece.SpawnPoint || m.exit.kind!=LinkPiece.Exit)return false;
        var parts=m.GetComponentsInChildren<LinkMapItem>();
        return parts.Contains(m.spawn) && parts.Contains(m.exit) &&
            parts.Count(p=>p.kind==LinkPiece.SpawnPoint)==1 && parts.Count(p=>p.kind==LinkPiece.Exit)==1 &&
            parts.Any(p=>p.kind==LinkPiece.Floor || p.kind==LinkPiece.MovingPlatform) &&
            m.spawn.transform.position.y>m.fallY;
    }
    public static int Last => 18+Extra.Length;
    public static int Index(LinkCampaignMap map)
    {
        if(!map || !Ready(map))return 0;
        int id=19;
        foreach(var m in Extra)
        {
            if(!Ready(m))continue;
            if(m==map)return id;
            id++;
        }
        return 0;
    }
    public static LinkCampaignMap Asset(int stage)=>stage>18 ? Extra[stage-19] :
        Resources.Load<LinkCampaignMap>("Campaign/Level"+(stage-8).ToString("00"));
    public static string Title(int stage,string fallback)
    {
        if(stage<=18)return fallback;
        var m=Asset(stage);
        return m && !string.IsNullOrWhiteSpace(m.displayName)?m.displayName:fallback;
    }
}