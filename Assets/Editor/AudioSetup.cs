using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-off editor setup: imports the audio in Assets/Audios, creates the
/// ambient audio director and the player's footstep emitter. Safe to re-run.
/// </summary>
public static class AudioSetup
{
    const string AudioFolder = "Assets/Audios";

    [MenuItem("Tools/AudioSetup")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");

        // ---- import settings -------------------------------------------------
        string musicPath = Find("relax");
        string naturePath = Find("morning");
        string stepPath = Find("walking");
        string bellPath = Find("bell");
        string welcomePath = Find("appear");

        Configure(musicPath, true);
        Configure(naturePath, true);
        Configure(stepPath, false);
        Configure(bellPath, false);
        Configure(welcomePath, false);

        // ---- ambient director ------------------------------------------------
        var old = GameObject.Find("Audio");
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject("Audio");
        var dir = go.AddComponent<AudioDirector>();
        dir.music = Clip(musicPath);
        dir.nature = Clip(naturePath);
        dir.welcome = Clip(welcomePath);
        dir.bell = Clip(bellPath);
        dir.musicVolume = 0.26f;
        dir.natureVolume = 0.38f;
        dir.welcomeVolume = 0.9f;
        dir.bellVolume = 0.6f;

        // ---- footsteps -------------------------------------------------------
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var fs = player.GetComponent<FootstepAudio>();
            if (fs == null) fs = player.AddComponent<FootstepAudio>();
            var step = Clip(stepPath);
            fs.clips = step != null ? new[] { step } : new AudioClip[0];
            fs.volume = 0.4f;
            fs.walkInterval = 0.5f;
            fs.runInterval = 0.33f;
        }

        // ---- welcome delay ---------------------------------------------------
        var gt = Object.FindFirstObjectByType<GateTrigger>();
        if (gt != null) gt.welcomeDelay = 0.9f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("AudioSetup complete. music=" + musicPath + " nature=" + naturePath +
                  " steps=" + stepPath + " bell=" + bellPath + " welcome=" + welcomePath);
    }

    static string Find(string keyword)
    {
        if (!Directory.Exists(AudioFolder)) return null;
        foreach (var f in Directory.GetFiles(AudioFolder))
        {
            string ext = Path.GetExtension(f).ToLowerInvariant();
            if (ext != ".mp3" && ext != ".wav" && ext != ".ogg") continue;
            if (Path.GetFileName(f).ToLowerInvariant().Contains(keyword))
                return f.Replace('\\', '/');
        }
        return null;
    }

    static AudioClip Clip(string path)
    {
        return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    static void Configure(string path, bool streaming)
    {
        if (string.IsNullOrEmpty(path)) return;
        var imp = AssetImporter.GetAtPath(path) as AudioImporter;
        if (imp == null) return;

        var s = imp.defaultSampleSettings;
        s.loadType = streaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = streaming ? 0.6f : 0.8f;
        imp.defaultSampleSettings = s;
        imp.forceToMono = false;
        imp.loadInBackground = streaming;
        imp.SaveAndReimport();
    }
}
