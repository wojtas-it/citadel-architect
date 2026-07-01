using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Muzyka tla: MenuSong w glownym menu, ScenarioSong po wystartowaniu scenariusza (GameScene). Petla,
/// przelaczanie utworu przy zmianie sceny (bez restartu gdy juz gra wlasciwy). Self-bootstrap PERSISTENT.
///
/// Utwory z Resources/Music/ (MenuSong, ScenarioSong). Glosnosc steruje wyciszenie z Opcji menu
/// (AudioListener.volume = 0/1) — wiec suwak dzwieku wycisza takze muzyke, bez dodatkowej logiki.
/// </summary>
public class MusicManager : MonoBehaviour
{
    static MusicManager instance;

    AudioSource src;
    AudioClip menuClip, scenarioClip;

    const string MenuScene = "MainMenu";
    const string GameScene = "GameScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("MusicManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MusicManager>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;

        src = gameObject.AddComponent<AudioSource>();
        src.loop = true;
        src.playOnAwake = false;
        src.volume = 0.5f;            // tunable; AudioListener.volume (Opcje) i tak nakłada wyciszenie
        src.priority = 0;

        menuClip = Resources.Load<AudioClip>("Music/MenuSong");
        scenarioClip = Resources.Load<AudioClip>("Music/ScenarioSong");
        if (menuClip == null || scenarioClip == null)
            Debug.LogWarning("MusicManager: brak Resources/Music/MenuSong lub ScenarioSong.");
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayForScene(SceneManager.GetActiveScene().name);   // gdy wystartowano juz w jakiejs scenie
    }

    void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    void OnDestroy() { if (instance == this) instance = null; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) { PlayForScene(scene.name); }

    void PlayForScene(string sceneName)
    {
        AudioClip clip = sceneName == MenuScene ? menuClip
                       : sceneName == GameScene ? scenarioClip
                       : null;

        if (clip == null) { if (src.isPlaying) src.Stop(); return; }

        // Juz gra wlasciwy utwor -> nie restartuj.
        if (src.clip == clip && src.isPlaying) return;

        src.clip = clip;
        src.Play();
        Debug.Log($"MusicManager: gram '{clip.name}' (scena {sceneName}).");
    }
}
