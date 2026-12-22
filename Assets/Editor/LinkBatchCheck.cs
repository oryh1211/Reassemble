using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class LinkBatchCheck
{
    const string Active = "Link.Batch.Running";
    const string Started = "Link.Batch.Started";

    static LinkBatchCheck()
    {
        if (Application.isBatchMode) EditorApplication.update += Poll;
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException("Use Tools/Link/Run Eight Stages in Play mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/LinkPlayground.unity");
        SessionState.SetFloat(Started,(float)EditorApplication.timeSinceStartup);
        SessionState.SetInt(Active,1);
        EditorApplication.EnterPlaymode();
    }

    static void Poll()
    {
        int state = SessionState.GetInt(Active,0);
        if (state==0) return;
        if (EditorApplication.timeSinceStartup-SessionState.GetFloat(Started,0)>150)
        {
            Debug.LogError("LINK FAIL timeout");
            EditorApplication.Exit(2);
            return;
        }
        if (state==1 && Application.isPlaying && Time.frameCount>3)
        {
            SessionState.SetInt(Active,2);
            Application.logMessageReceived += Observe;
            if (!EditorApplication.ExecuteMenuItem("Tools/Link/Run Eight Stages")) EditorApplication.Exit(3);
        }
        if (state==3 || state==4)
        {
            SessionState.SetInt(Active,0);
            EditorApplication.Exit(state==3 ? 0 : 1);
        }
    }

    static void Observe(string message,string stack,LogType type)
    {
        if (type==LogType.Exception || type==LogType.Error || type==LogType.Assert) SessionState.SetInt(Active,4);
        else if (message=="LINK PASS 8/8" && SessionState.GetInt(Active,0)==2) SessionState.SetInt(Active,3);
    }
}
