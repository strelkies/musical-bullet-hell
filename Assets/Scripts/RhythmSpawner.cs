using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class RhythmSpawner : MonoBehaviour
{
    [Header("Audio & Chart")]
    public AudioSource musicSource;
    public string defaultChartFileName = "mysong.sng";
    public string difficultySection = "[ExpertSingle]";
    [Range(0f, 1f)]
    public float masterVolume = 0.25f;

    [Header("Prefabs")]
    public GameObject gemProjectilePrefab;  // Prefab with ProjectileController + ProjectileVisual
    public GameObject burstCarrierPrefab;   // Prefab with ProjectileController + BurstProjectileController + ProjectileVisual
    public GameObject floorSweepPrefab;     // Prefab for sustained open-note floor sweeps

    [Header("Measure-Based Arena Emitters")]
    public Transform[] arenaEmitters;       // Perimeter emitters rotated every measure
    public Transform floorSweepLeft;
    public Transform floorSweepRight; // Low emitter near floor for sustained open notes
    public Transform playerTransform;
    public bool randomizeEachMeasure = false;

    [Header("Timing & Pacing")]
    public float travelTime = 0f;           // 0 = spawn right on the beat
    public float minSustainForBurst = 0.2f; // Minimum sustain length to spawn a BurstProjectileController
    public float minSustainForSweep = 0.25f;// Minimum sustain length for an Open Note floor sweep
    public float minSweepCooldown = 0.65f;  // Minimum gap between floor sweeps so player can land

    [Header("Lane Path Shapes (0-4)")]
    public PathShape[] laneShapes = new PathShape[]
    {
        PathShape.Straight,   // 0: Green
        PathShape.SineWave,   // 1: Red
        PathShape.CurveLeft,  // 2: Yellow
        PathShape.CurveRight, // 3: Blue
        PathShape.Straight    // 4: Orange
    };

    [Header("Telegraph References")]
    public EmitterTelegraph emitterTelegraph;
    public EmitterTelegraph floorSweepTelegraph;


    public double CurrentSongPosition { get; private set; }
    public double TotalSongDuration { get; private set; }
    public bool HasSongEnded { get; private set; }

    private bool playbackStarted = false;

    private List<ChartNote> chartNotes;
    private ArrayList stemAudioSources = new ArrayList();
    private double songStartDspTime;
    private double lastSweepSongTime = -10.0;
    private int nextNoteIndex = 0;
    private int lastMeasure = -1;
    private int activeEmitterIndex = 0;
    private bool isPlaying = false;

    void Start()
    {
        if (GameManager.Instance == null && !string.IsNullOrEmpty(defaultChartFileName))
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Songs", defaultChartFileName);
            if (!File.Exists(path))
            {
                Debug.LogError("Song file not found at: " + path);
                return;
            }

            if (path.EndsWith(".sng", System.StringComparison.OrdinalIgnoreCase))
            {
                LoadAndStartFromSng(path);
            }
            else
            {
                chartNotes = ChartParser.ParseChart(path, difficultySection);
                BeginStandalonePlayback();
            }
        }

        if (playerTransform == null)
        {
            PlayerController2D pc = (PlayerController2D)FindFirstObjectByType(typeof(PlayerController2D));
            if (pc != null) playerTransform = pc.transform;
        }
    }

    public void LoadAndStartFromSng(string sngPath)
    {
        SngSongData data = SngExtractor.ExtractSng(sngPath);
        if (data == null || string.IsNullOrEmpty(data.extractedChartPath) || data.extractedAudioPaths.Count == 0)
        {
            Debug.LogError("Could not extract playable chart or audio stems from .sng file.");
            return;
        }

        ResetSpawnerState();
        chartNotes = ChartParser.ParseChart(data.extractedChartPath, difficultySection);
        StartCoroutine(LoadAllStemsAndPlay(data.extractedAudioPaths));
    }

    public void LoadAndStartSong(string chartPath, string audioPath)
    {
        ResetSpawnerState();
        chartNotes = ChartParser.ParseChart(chartPath, difficultySection);

        ArrayList singleStem = new ArrayList();
        singleStem.Add(audioPath);
        StartCoroutine(LoadAllStemsAndPlay(singleStem));
    }

    private void ResetSpawnerState()
    {
        StopAllCoroutines();
        isPlaying = false;
        nextNoteIndex = 0;
        lastSweepSongTime = -10.0;
        lastMeasure = -1;
        activeEmitterIndex = 0;
    }

    private IEnumerator LoadAllStemsAndPlay(ArrayList audioPaths)
    {
        ClearStemAudioSources();

        int i = 0;
        while (i != audioPaths.Count)
        {
            string path = (string)audioPaths[i];
            AudioClip clip = null;

            if (path.EndsWith(".opus", System.StringComparison.OrdinalIgnoreCase))
            {
                clip = OpusAudioLoader.LoadOpusToAudioClip(path);
            }
            else
            {
                string uri = "file://" + path;
                using (UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.UNKNOWN))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        clip = DownloadHandlerAudioClip.GetContent(req);
                    }
                }
            }

            if (clip != null)
            {
                AudioSource stemSource = CreateStemAudioSource(clip);
                stemAudioSources.Add(stemSource);
            }

            yield return null;
            i++;
        }

        if (stemAudioSources.Count != 0)
        {
            BeginStemPlayback();
        }
    }

    private AudioSource CreateStemAudioSource(AudioClip clip)
    {
        GameObject child = new GameObject("Stem_" + clip.name);
        child.transform.SetParent(transform);

        AudioSource src = (AudioSource)child.AddComponent(typeof(AudioSource));
        src.clip = clip;
        src.playOnAwake = false;
        src.loop = false;
        src.volume = (clip.name.ToLowerInvariant() == "crowd") ? (masterVolume * 0.5f) : masterVolume;

        return src;
    }

    private void BeginStemPlayback()
    {
        songStartDspTime = AudioSettings.dspTime + 1.0;
        double maxLen = 0.0;
        int i = 0;
        while (i != stemAudioSources.Count)
        {
            AudioSource src = (AudioSource)stemAudioSources[i];
            if (src.clip != null && src.clip.length > maxLen)
            {
                maxLen = src.clip.length;
            }
            src.PlayScheduled(songStartDspTime);
            i++;
        }

        TotalSongDuration = maxLen;
        HasSongEnded = false;
        playbackStarted = true;
        isPlaying = true;
    }

    private void BeginStandalonePlayback()
    {
        if (musicSource == null) return;
        musicSource.volume = masterVolume;
        songStartDspTime = AudioSettings.dspTime + 1.0;
        musicSource.PlayScheduled(songStartDspTime);

        TotalSongDuration = musicSource.clip != null ? musicSource.clip.length : 0.0;
        HasSongEnded = false;
        playbackStarted = true;
        isPlaying = true;
    }

    private void ClearStemAudioSources()
    {
        int i = 0;
        while (i != stemAudioSources.Count)
        {
            AudioSource src = (AudioSource)stemAudioSources[i];
            if (src != null)
            {
                src.Stop();
                Destroy(src.gameObject);
            }
            i++;
        }
        stemAudioSources.Clear();
    }

    void Update()
    {
        if (!isPlaying || HasSongEnded) return;

        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        double pausedOffset = (GameManager.Instance != null) ? GameManager.Instance.TotalPausedDspTime : 0.0;
        double songPosition = (AudioSettings.dspTime - songStartDspTime) - pausedOffset;
        CurrentSongPosition = songPosition;

        // Spawn notes while notes remain
        if (chartNotes != null)
        {
            while (nextNoteIndex != chartNotes.Count &&
                chartNotes[nextNoteIndex].timeInSeconds - travelTime <= songPosition)
            {
                ChartNote note = chartNotes[nextNoteIndex];
                double exactSpawnDsp = songStartDspTime + pausedOffset + (note.timeInSeconds - travelTime);

                SpawnNoteObstacle(note, songPosition, exactSpawnDsp);
                nextNoteIndex++;
            }
        }

        // Check if song playback has started and finished
        if (playbackStarted && songPosition > 0.5 && TotalSongDuration > 0.0)
        {
            if (songPosition >= TotalSongDuration && !IsAnyAudioPlaying())
            {
                HasSongEnded = true;
                isPlaying = false;
                HandleSongCompleted();
            }
        }
    }

    private bool IsAnyAudioPlaying()
    {
        if (musicSource != null && musicSource.isPlaying) return true;

        int i = 0;
        while (i != stemAudioSources.Count)
        {
            AudioSource src = (AudioSource)stemAudioSources[i];
            if (src != null && src.isPlaying) return true;
            i++;
        }
        return false;
    }

    private void HandleSongCompleted()
    {
        ResultsScreenController results = (ResultsScreenController)FindFirstObjectByType(typeof(ResultsScreenController));
        if (results != null)
        {
            results.ShowEndOfSongResults();
        }
    }

    private Transform GetEmitterForMeasure(int measureIndex)
    {
        if (arenaEmitters == null || arenaEmitters.Length == 0) return null;

        if (measureIndex != lastMeasure)
        {
            lastMeasure = measureIndex;

            if (randomizeEachMeasure)
            {
                if (arenaEmitters.Length > 1)
                {
                    int next = Random.Range(0, arenaEmitters.Length - 1);
                    if (next >= activeEmitterIndex) next++;
                    activeEmitterIndex = next;
                }
            }
            else
            {
                activeEmitterIndex = measureIndex % arenaEmitters.Length;
            }

            if (emitterTelegraph != null)
            {
                emitterTelegraph.MoveToEmitter(arenaEmitters[activeEmitterIndex]);
            }
        }

        return arenaEmitters[activeEmitterIndex];
    }

    private Transform GetFartherFloorSweepPoint()
    {
        if (floorSweepLeft == null) return floorSweepRight;
        if (floorSweepRight == null) return floorSweepLeft;
        if (playerTransform == null) return floorSweepLeft;

        float distLeft = Mathf.Abs(playerTransform.position.x - floorSweepLeft.position.x);
        float distRight = Mathf.Abs(playerTransform.position.x - floorSweepRight.position.x);

        return (distLeft >= distRight) ? floorSweepLeft : floorSweepRight;
    }

    private void SpawnNoteObstacle(ChartNote note, double songPosition, double exactSpawnDsp)
    {
        // open notes
        if (note.lane == 7)
        {
            bool isLongSustain = note.duration >= minSustainForSweep;
            bool cooldownReady = (songPosition - lastSweepSongTime) >= minSweepCooldown;
            Transform sweepPoint = GetFartherFloorSweepPoint();

            if (isLongSustain && cooldownReady && floorSweepPrefab != null && sweepPoint != null)
            {
                lastSweepSongTime = songPosition;

                if (floorSweepTelegraph != null)
                {
                    floorSweepTelegraph.MoveToEmitter(sweepPoint);
                }

                SpawnPrefab(floorSweepPrefab, sweepPoint, note, PathShape.Straight, exactSpawnDsp, false);
                return;
            }


            Transform openEmitter = GetEmitterForMeasure(note.measureIndex);
            if (openEmitter != null)
            {
                SpawnPrefab(gemProjectilePrefab, openEmitter, note, PathShape.SineWave, exactSpawnDsp, false);
            }
            return;
        }

        // standard frets
        if (note.lane < 0 || note.lane > 4) return;

        Transform spawnPoint = GetEmitterForMeasure(note.measureIndex);
        if (spawnPoint == null) return;

        PathShape shape = (note.lane < laneShapes.Length) ? laneShapes[note.lane] : PathShape.Straight;

        bool isBurst = (note.duration >= minSustainForBurst) && (burstCarrierPrefab != null);
        GameObject prefabToUse = isBurst ? burstCarrierPrefab : gemProjectilePrefab;

        SpawnPrefab(prefabToUse, spawnPoint, note, shape, exactSpawnDsp, isBurst);
    }

    private void SpawnPrefab(GameObject prefab, Transform point, ChartNote note, PathShape shape, double exactSpawnDsp, bool initializeBurst)
    {
        if (prefab == null || point == null) return;
        GameObject obj = Instantiate(prefab, point.position, point.rotation);
        ProjectileVisual visual = (ProjectileVisual)obj.GetComponent(typeof(ProjectileVisual));
        FloorSweepHazard sweep = (FloorSweepHazard)obj.GetComponent(typeof(FloorSweepHazard));

        if (sweep != null)
        {
            sweep.InitializeSweep(point.position, point.right, exactSpawnDsp, note.duration);
        }

        if (visual != null)
        {
            visual.SetLaneColor(note.lane);
        }
        ProjectileController fp = (ProjectileController)obj.GetComponent(typeof(ProjectileController));
        if (fp != null)
        {
            fp.Initialize(point.position, point.right, shape, exactSpawnDsp);
        }
        if (initializeBurst)
        {
            BurstProjectileController bp = (BurstProjectileController)obj.GetComponent(typeof(BurstProjectileController));
            if (bp != null)
            {
                bp.InitializeBurst(exactSpawnDsp, note.duration);
            }
        }
    }
}
