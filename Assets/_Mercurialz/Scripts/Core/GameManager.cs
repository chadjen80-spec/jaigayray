using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mercurialz
{
    /// <summary>
    /// Owns the shared services and scene flow. The services prefab is created before the first scene loads,
    /// so any scene can be played directly in the editor.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameManager : MonoBehaviour
    {
        public const string SceneBootstrap = "00_Bootstrap", SceneMenu = "01_MainMenu", SceneCharacter = "02_CharacterSelection",
            SceneTutorial = "03_Tutorial", SceneConvention = "04_CosplayConvention", SceneHq = "05_RescueHeadquarters", SceneResults = "06_MissionResults";

        public static readonly string[] AllScenes =
            { SceneBootstrap, SceneMenu, SceneCharacter, SceneTutorial, SceneConvention, SceneHq, SceneResults };

        [SerializeField] ContentDatabase content;

        public static GameManager Instance { get; private set; }
        public ContentDatabase Content => content;
        public GameStateManager State { get; private set; }
        public SaveManager Save { get; private set; }
        public AudioManager Audio { get; private set; }
        public LocalizationManager Localization { get; private set; }
        public InputManager Input { get; private set; }
        public UIManager UI { get; private set; }
        public PlatformManager Platform { get; private set; }
        public ObjectPoolManager Pool { get; private set; }
        public ProgressionManager Progression { get; private set; }
        public ReputationManager Reputation { get; private set; }

        public MissionRequest Mission { get; set; }
        public MissionResult LastResult { get; private set; }
        public bool IsLoading { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var prefab = Resources.Load<GameObject>("GameServices");
            if (prefab != null) Instantiate(prefab).name = "GameServices";
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            State = GetComponent<GameStateManager>();
            Save = GetComponent<SaveManager>();
            Audio = GetComponent<AudioManager>();
            Localization = GetComponent<LocalizationManager>();
            Input = GetComponent<InputManager>();
            UI = GetComponent<UIManager>();
            Platform = GetComponent<PlatformManager>();
            Pool = GetComponent<ObjectPoolManager>();
            Progression = GetComponent<ProgressionManager>();
            Reputation = GetComponent<ReputationManager>();

            Save.Init();
            var settings = Save.Data.settings;
            Localization.Init(content.strings, settings);
            Platform.Init(settings);
            Audio.Init(content.audio, settings);
            Input.Init();
            Reputation.Init(Save);
            Progression.Init(Save, content);
            UI.Init(content);
            Progression.AchievementUnlocked += a => UI.Toast(L.F("ui.achievement", L.T(a.NameKey)), Palette.Yellow, Sfx.Unlock);
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; Time.timeScale = 1; }
        }

        // ---- Flow ----
        public void GoToMenu() => Load(SceneMenu);
        public void GoToHeadquarters() => Load(SceneHq);
        public void GoToCharacterSelection() => Load(SceneCharacter);

        /// <summary>Play button: straight into the action for new players, headquarters for returning ones.</summary>
        public void StartGame()
        {
            if (Save.Data.tutorialDone) GoToHeadquarters();
            else GoToCharacterSelection();
        }

        public void StartTutorial()
        {
            Mission = new MissionRequest { incident = content.tutorial, seed = 7 };
            Load(SceneTutorial);
        }

        public void StartNextIncident()
        {
            var last = LastResult?.incident != null ? LastResult.incident.id : null;
            StartMission(IncidentGenerator.Next(content.incidents, Save.Data, Progression.Level, last, new System.Random()));
        }

        public void StartMission(MissionRequest request)
        {
            Mission = request;
            Load(request.incident.isTutorial ? SceneTutorial : SceneConvention);
        }

        public void FinishMission(MissionResult result)
        {
            LastResult = result;
            State.Set(GameState.Results);
            Progression.Apply(result, Reputation);
            Load(SceneResults);
        }

        public void Load(string scene)
        {
            if (!IsLoading) StartCoroutine(LoadRoutine(scene));
        }

        IEnumerator LoadRoutine(string scene)
        {
            IsLoading = true;
            State.ClearPause();
            yield return UI.Fade(true);
            Pool.ReleaseAll();
            UI.ClearWorldUI();
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone)
            {
                UI.SetLoading(op.progress);
                yield return null;
            }
            yield return null;
            IsLoading = false;
            yield return UI.Fade(false);
        }
    }
}
