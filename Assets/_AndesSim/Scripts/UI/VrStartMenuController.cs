using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AndesSim.Audio;
using AndesSim.Core;
using AndesSim.Data;
using AndesSim.Environment;
using AndesSim.Scenario01;
using AndesSim.UI;

namespace AndesSim.VR
{
    /// <summary>
    /// Controlador central del Centro Holográfico Flotante VR "ANDES-SIM: BANCO ANDINO".
    /// Menú interactivo de 5 pestañas suspendido en el vestíbulo con tipografía moderna,
    /// animaciones EaseOutBack, vista previa 3D del virus, selector de iluminación ambiental,
    /// teletransporte directo por puestos, fichas de sospechosos y accesibilidad Cardboard.
    /// </summary>
    public class VrStartMenuController : MonoBehaviour
    {
        private const string LogPrefix = "[ANDES-SIM - VrStartMenu]";

        public static VrStartMenuController I { get; private set; }

        public enum MenuTab
        {
            MisionYModos = 0,
            MapaYPuestos = 1,
            Sospechosos = 2,
            GuiaVR = 3,
            AjustesYFx = 4
        }

        [Header("--- Paneles de Pestañas (5) ---")]
        [SerializeField] private GameObject[] tabPanels;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Image[] tabButtonBgs;
        [SerializeField] private TextMeshProUGUI[] tabButtonLabels;

        [Header("--- Tab 0: Inicio & Modos ---")]
        [SerializeField] private Button btnModoAtaque;
        [SerializeField] private Button btnModoDefensa;
        [SerializeField] private Image imgModoAtaqueBorder;
        [SerializeField] private Image imgModoDefensaBorder;
        [SerializeField] private TextMeshProUGUI txtModoSeleccionadoBadge;
        [SerializeField] private TextMeshProUGUI txtModoDescripcion;
        [SerializeField] private Button btnIniciarSimulacion;

        [Header("--- Flujo Rápido y Accesos Directos ---")]
        [SerializeField] private Button btnTogglePasos;
        [SerializeField] private TextMeshProUGUI txtBtnTogglePasosLabel;
        [SerializeField] private GameObject panelVistaModos;
        [SerializeField] private GameObject panelVistaPasos;
        [SerializeField] private Button btnAbrirCreditos;

        [Header("--- Tab 1: Teletransporte Directo por Puestos ---")]
        [SerializeField] private Button[] quickTeleportButtons;
        [SerializeField] private string[] quickTeleportPointNames;

        [Header("--- Tab 2: Sospechosos (4 Perfiles) ---")]
        [SerializeField] private Button[] suspectCardsButtons;
        [SerializeField] private Image[] suspectCardBgs;
        [SerializeField] private GameObject[] suspectDetailPanels;
        [SerializeField] private TextMeshProUGUI suspectPreviewTitle;
        [SerializeField] private TextMeshProUGUI suspectPreviewRole;
        [SerializeField] private TextMeshProUGUI suspectPreviewBadge;
        [SerializeField] private TextMeshProUGUI suspectPreviewClues;
        [SerializeField] private Button btnGoTableroFromMenu;

        [Header("--- Tab 4: Ajustes, Iluminación y FX ---")]
        [SerializeField] private Button btnDwellRapido;      // 1.0s
        [SerializeField] private Button btnDwellEstandar;    // 1.6s
        [SerializeField] private Button btnDwellAccesible;   // 2.4s
        [SerializeField] private TextMeshProUGUI txtDwellActualBadge;
        [SerializeField] private Button btnToggleAudio;
        [SerializeField] private TextMeshProUGUI txtAudioStatus;
        [SerializeField] private Button btnTestVoice;
        [SerializeField] private Button btnLightClara;
        [SerializeField] private Button btnLightCyan;
        [SerializeField] private Button btnLightNocturna;
        [SerializeField] private TextMeshProUGUI txtLightingBadge;
        [SerializeField] private Button btnPreviewVirusFx;

        [Header("--- Audio y Efectos ---")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip tabSwitchSound;
        [SerializeField] private AudioClip modeSwitchSound;
        [SerializeField] private AudioClip startSimWarpSound;

        [Header("--- Teletransporte y Contenedor Flotante ---")]
        [SerializeField] private TeleportPoint teleportDestination;
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private Transform holoFloatingRoot;

        // Propiedades públicas para inyección desde Scene Assembler
        public GameObject[] TabPanels { get => tabPanels; set => tabPanels = value; }
        public Button[] TabButtons { get => tabButtons; set => tabButtons = value; }
        public Image[] TabButtonBgs { get => tabButtonBgs; set => tabButtonBgs = value; }
        public TextMeshProUGUI[] TabButtonLabels { get => tabButtonLabels; set => tabButtonLabels = value; }

        public Button BtnModoAtaque { get => btnModoAtaque; set => btnModoAtaque = value; }
        public Button BtnModoDefensa { get => btnModoDefensa; set => btnModoDefensa = value; }
        public Image ImgModoAtaqueBorder { get => imgModoAtaqueBorder; set => imgModoAtaqueBorder = value; }
        public Image ImgModoDefensaBorder { get => imgModoDefensaBorder; set => imgModoDefensaBorder = value; }
        public TextMeshProUGUI TxtModoSeleccionadoBadge { get => txtModoSeleccionadoBadge; set => txtModoSeleccionadoBadge = value; }
        public TextMeshProUGUI TxtModoDescripcion { get => txtModoDescripcion; set => txtModoDescripcion = value; }
        public Button BtnIniciarSimulacion { get => btnIniciarSimulacion; set => btnIniciarSimulacion = value; }
        public Button BtnTogglePasos { get => btnTogglePasos; set => btnTogglePasos = value; }
        public TextMeshProUGUI TxtBtnTogglePasosLabel { get => txtBtnTogglePasosLabel; set => txtBtnTogglePasosLabel = value; }
        public GameObject PanelVistaModos { get => panelVistaModos; set => panelVistaModos = value; }
        public GameObject PanelVistaPasos { get => panelVistaPasos; set => panelVistaPasos = value; }
        public Button BtnAbrirCreditos { get => btnAbrirCreditos; set => btnAbrirCreditos = value; }

        public Button[] QuickTeleportButtons { get => quickTeleportButtons; set => quickTeleportButtons = value; }
        public string[] QuickTeleportPointNames { get => quickTeleportPointNames; set => quickTeleportPointNames = value; }

        public Button[] SuspectCardsButtons { get => suspectCardsButtons; set => suspectCardsButtons = value; }
        public Image[] SuspectCardBgs { get => suspectCardBgs; set => suspectCardBgs = value; }
        public TextMeshProUGUI SuspectPreviewTitle { get => suspectPreviewTitle; set => suspectPreviewTitle = value; }
        public TextMeshProUGUI SuspectPreviewRole { get => suspectPreviewRole; set => suspectPreviewRole = value; }
        public TextMeshProUGUI SuspectPreviewBadge { get => suspectPreviewBadge; set => suspectPreviewBadge = value; }
        public TextMeshProUGUI SuspectPreviewClues { get => suspectPreviewClues; set => suspectPreviewClues = value; }
        public Button BtnGoTableroFromMenu { get => btnGoTableroFromMenu; set => btnGoTableroFromMenu = value; }

        public Button BtnDwellRapido { get => btnDwellRapido; set => btnDwellRapido = value; }
        public Button BtnDwellEstandar { get => btnDwellEstandar; set => btnDwellEstandar = value; }
        public Button BtnDwellAccesible { get => btnDwellAccesible; set => btnDwellAccesible = value; }
        public TextMeshProUGUI TxtDwellActualBadge { get => txtDwellActualBadge; set => txtDwellActualBadge = value; }
        public Button BtnToggleAudio { get => btnToggleAudio; set => btnToggleAudio = value; }
        public TextMeshProUGUI TxtAudioStatus { get => txtAudioStatus; set => txtAudioStatus = value; }
        public Button BtnTestVoice { get => btnTestVoice; set => btnTestVoice = value; }
        public Button BtnLightClara { get => btnLightClara; set => btnLightClara = value; }
        public Button BtnLightCyan { get => btnLightCyan; set => btnLightCyan = value; }
        public Button BtnLightNocturna { get => btnLightNocturna; set => btnLightNocturna = value; }
        public TextMeshProUGUI TxtLightingBadge { get => txtLightingBadge; set => txtLightingBadge = value; }
        public Button BtnPreviewVirusFx { get => btnPreviewVirusFx; set => btnPreviewVirusFx = value; }

        public CanvasGroup MenuCanvasGroup { get => menuCanvasGroup; set => menuCanvasGroup = value; }
        public TeleportPoint TeleportDestination { get => teleportDestination; set => teleportDestination = value; }
        public Transform HoloFloatingRoot { get => holoFloatingRoot; set => holoFloatingRoot = value; }

        // Paleta oficial
        private static readonly Color TabActiveColor = AndesTypographyTheme.AccentCyan;
        private static readonly Color TabInactiveColor = new Color(0.08f, 0.16f, 0.27f, 0.92f);
        private static readonly Color TabActiveText = new Color(0.03f, 0.08f, 0.14f, 1f);
        private static readonly Color TabInactiveText = new Color(0.78f, 0.90f, 1.00f, 1f);

        private static readonly Color AttackRed = AndesTypographyTheme.AccentRed;
        private static readonly Color DefenseGreen = AndesTypographyTheme.AccentEmerald;

        private MenuTab _currentTab = MenuTab.MisionYModos;
        private float _currentDwellTime = 1.6f;
        private bool _audioMuted = false;
        private bool _isStarting = false;
        private bool _isMenuTransitioning = false;
        private int _selectedSuspectIdx = 0;
        private bool _showingPasosView;
        private Coroutine _previewFxCoroutine;
        private Coroutine _menuTransitionCoroutine;
        private TextMeshProUGUI[] _bottomPhasePillTexts;
        private Image[] _bottomPhasePillBgs;
        private TextMeshProUGUI _menuVoiceCaptionText;

        public bool IsTransitionBusy => _isMenuTransitioning || _isStarting;
        public bool IsMenuVisible => gameObject.activeInHierarchy && (menuCanvasGroup == null || menuCanvasGroup.alpha > 0.05f);

        private struct SuspectQuickProfile
        {
            public string Name;
            public string Role;
            public string Badge;
            public Color BadgeColor;
            public string Clues;
        }

        private static readonly SuspectQuickProfile[] DefaultSuspectProfiles =
        {
            new SuspectQuickProfile
            {
                Name = "ING. SAMUEL TORRES",
                Role = "Jefe de Seguridad TI",
                Badge = "NEGLIGENCIA",
                BadgeColor = new Color(1.0f, 0.35f, 0.31f, 1f),
                Clues = "· Administra red sin VLANs ni bloqueo .exe."
            },
            new SuspectQuickProfile
            {
                Name = "LIC. HUGO BENAVIDES",
                Role = "Gerente de Operaciones",
                Badge = "DESIDIA",
                BadgeColor = new Color(1.0f, 0.66f, 0.25f, 1f),
                Clues = "· Pidio quitar filtros por rapidez comercial."
            },
            new SuspectQuickProfile
            {
                Name = "CARLA MENDOZA",
                Role = "Operadora SWIFT",
                Badge = "VICTIMA",
                BadgeColor = new Color(0.22f, 0.95f, 0.54f, 1f),
                Clues = "· Abrio el phishing y dejo su clave en Post-It."
            },
            new SuspectQuickProfile
            {
                Name = "RENZO ALIAGA",
                Role = "Soporte Externo",
                Badge = "SOSPECHOSO",
                BadgeColor = new Color(0.65f, 0.54f, 0.98f, 1f),
                Clues = "· Cableo bajo PC 1 y entro de noche sin guia."
            }
        };

        private void Awake()
        {
            if (I == null) I = this;
            else if (I != this) { Destroy(gameObject); return; }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            }

            DisableFloatingDecorativeRings();
            DisableAutoPlayOnEntrances();
        }

        private void Start()
        {
            AndesTypographyTheme.ApplyTypographyToTree(transform, true, true);
            SyncMenuGuidanceLabels();
            EnsureBottomPhasesAndCaptionBar();
            SetupButtonListeners();
            UpdateTabVisuals(MenuTab.MisionYModos);
            UpdateModeDisplay();
            UpdateDwellDisplay();
            UpdateLightingDisplay(SocLightingController.I != null ? SocLightingController.I.ActivePreset : SocLightingPreset.OficinaClara);
            SelectSuspectPreview(0, silent: true);

            if (GameManager.I != null)
            {
                GameManager.I.OnModeChanged += OnExternalModeChanged;
                GameManager.I.OnPhaseProgressUpdated += RefreshBottomPhasePills;
            }
            if (AudioManager.I != null)
            {
                AudioManager.I.OnNarrationStarted += HandleMenuNarrationStarted;
                AudioManager.I.OnNarrationStopped += HandleMenuNarrationStopped;
            }
            RefreshBottomPhasePills();
        }

        private void OnDestroy()
        {
            if (I == this) I = null;
            if (GameManager.I != null)
            {
                GameManager.I.OnModeChanged -= OnExternalModeChanged;
                GameManager.I.OnPhaseProgressUpdated -= RefreshBottomPhasePills;
            }
            if (AudioManager.I != null)
            {
                AudioManager.I.OnNarrationStarted -= HandleMenuNarrationStarted;
                AudioManager.I.OnNarrationStopped -= HandleMenuNarrationStopped;
            }
        }

        private void SetupButtonListeners()
        {
            string[] tabHoverVoices =
            {
                "Voice_Btn_MenuTab_Inicio",
                "Voice_Btn_MenuTab_Mapa",
                "Voice_Btn_MenuTab_Sospechosos",
                "Voice_Btn_MenuTab_Guia",
                "Voice_Btn_MenuTab_Ajustes"
            };

            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    int index = i;
                    if (tabButtons[i] != null)
                    {
                        tabButtons[i].onClick.AddListener(() => SwitchTab((MenuTab)index));
                        if (index < tabHoverVoices.Length)
                        {
                            AssignHoverNarration(tabButtons[i].gameObject, tabHoverVoices[index]);
                        }
                    }
                }
            }

            if (btnModoAtaque != null)
            {
                btnModoAtaque.onClick.AddListener(() => SelectMode(SimMode.Ataque));
                AssignHoverNarration(btnModoAtaque.gameObject, "Voice_Hover_ModoAtaque");
            }
            if (btnModoDefensa != null)
            {
                btnModoDefensa.onClick.AddListener(() => SelectMode(SimMode.Defensa));
                AssignHoverNarration(btnModoDefensa.gameObject, "Voice_Hover_ModoDefensa");
            }
            if (btnIniciarSimulacion != null)
            {
                btnIniciarSimulacion.onClick.AddListener(IniciarSimulacion);
                AssignHoverNarration(btnIniciarSimulacion.gameObject, "Voice_Btn_IniciarSim");
            }

            if (btnDwellRapido != null) btnDwellRapido.onClick.AddListener(() => SetDwellTime(1.0f));
            if (btnDwellEstandar != null) btnDwellEstandar.onClick.AddListener(() => SetDwellTime(1.6f));
            if (btnDwellAccesible != null) btnDwellAccesible.onClick.AddListener(() => SetDwellTime(2.4f));

            if (btnToggleAudio != null)
            {
                btnToggleAudio.onClick.AddListener(ToggleAudio);
                AssignHoverNarration(btnToggleAudio.gameObject, "Voice_Btn_AudioToggle");
            }
            if (btnTestVoice != null)
            {
                btnTestVoice.onClick.AddListener(PlayTestVoiceSample);
                AssignHoverNarration(btnTestVoice.gameObject, "Voice_Btn_TestVoice");
            }

            if (btnLightClara != null)
            {
                btnLightClara.onClick.AddListener(() => ApplyLightingPreset(SocLightingPreset.OficinaClara));
                AssignHoverNarration(btnLightClara.gameObject, "Voice_Btn_Iluminacion");
            }
            if (btnLightCyan != null)
            {
                btnLightCyan.onClick.AddListener(() => ApplyLightingPreset(SocLightingPreset.SocCyan));
                AssignHoverNarration(btnLightCyan.gameObject, "Voice_Btn_Iluminacion");
            }
            if (btnLightNocturna != null)
            {
                btnLightNocturna.onClick.AddListener(() => ApplyLightingPreset(SocLightingPreset.CyberNocturno));
                AssignHoverNarration(btnLightNocturna.gameObject, "Voice_Btn_Iluminacion");
            }

            if (btnPreviewVirusFx != null)
            {
                btnPreviewVirusFx.onClick.AddListener(StartVirusPreviewFromMenu);
                AssignHoverNarration(btnPreviewVirusFx.gameObject, "Voice_Btn_DemoVirus");
            }

            if (btnTogglePasos != null)
            {
                btnTogglePasos.onClick.AddListener(TogglePasosView);
                AssignHoverNarration(btnTogglePasos.gameObject, "Voice_04_GuiaPasosMenu");
            }
            if (btnAbrirCreditos != null)
            {
                btnAbrirCreditos.onClick.AddListener(OpenCreditsModal);
                AssignHoverNarration(btnAbrirCreditos.gameObject, "Voice_Btn_CreditosEtica");
            }
            Transform creditsTab4Tr = transform.Find("Holo_MenuFloatFrame/Canvas_MenuInicio_Simple/Tab_4_AjustesYFx/Btn_CreditsTab4");
            if (creditsTab4Tr != null)
            {
                AssignHoverNarration(creditsTab4Tr.gameObject, "Voice_Btn_CreditosEtica");
            }

            string[] tpHoverVoices =
            {
                "Voice_Hover_QuickTp_PC1",
                "Voice_Hover_QuickTp_PC2",
                "Voice_Hover_QuickTp_PC3",
                "Voice_Hover_QuickTp_Tablero"
            };
            if (quickTeleportButtons != null && quickTeleportPointNames != null)
            {
                int count = Mathf.Min(quickTeleportButtons.Length, quickTeleportPointNames.Length);
                for (int i = 0; i < count; i++)
                {
                    string tpName = quickTeleportPointNames[i];
                    if (quickTeleportButtons[i] != null && !string.IsNullOrEmpty(tpName))
                    {
                        quickTeleportButtons[i].onClick.AddListener(() => IniciarSimulacionToPoint(tpName));
                        if (i < tpHoverVoices.Length)
                        {
                            AssignHoverNarration(quickTeleportButtons[i].gameObject, tpHoverVoices[i]);
                        }
                    }
                }
            }

            string[] suspectVoices =
            {
                "Voice_Suspect_SamuelTorres",
                "Voice_Suspect_HugoBenavides",
                "Voice_Suspect_CarlaMendoza",
                "Voice_Suspect_RenzoAliaga"
            };
            if (suspectCardsButtons != null)
            {
                for (int i = 0; i < suspectCardsButtons.Length; i++)
                {
                    int idx = i;
                    if (suspectCardsButtons[i] != null)
                    {
                        suspectCardsButtons[i].onClick.AddListener(() => SelectSuspectPreview(idx, silent: false));
                        if (idx < suspectVoices.Length)
                        {
                            AssignHoverNarration(suspectCardsButtons[i].gameObject, suspectVoices[idx]);
                        }
                    }
                }
            }

            if (btnGoTableroFromMenu != null)
            {
                btnGoTableroFromMenu.onClick.AddListener(() => IniciarSimulacionToPoint("Teleport_TableroSospechosos"));
                AssignHoverNarration(btnGoTableroFromMenu.gameObject, "Voice_Hover_QuickTp_Tablero");
            }

            SetPasosViewVisible(false);
        }

        private static void AssignHoverNarration(GameObject go, string hoverKey)
        {
            if (go == null || string.IsNullOrEmpty(hoverKey)) return;
            GazeInteractable gaze = go.GetComponent<GazeInteractable>();
            if (gaze != null) gaze.ConfigureNarration(hoverKey);
        }

        public void SwitchTab(MenuTab tab)
        {
            if (_isMenuTransitioning || _isStarting || tab == _currentTab) return;
            _currentTab = tab;
            PlayUiSound(tabSwitchSound, 880f);
            AudioManager.I?.SuppressHoverNarrationFor(1.7f);
            string[] tabVoices =
            {
                "Voice_Btn_MenuTab_Inicio",
                "Voice_Btn_MenuTab_Mapa",
                "Voice_Btn_MenuTab_Sospechosos",
                "Voice_Btn_MenuTab_Guia",
                "Voice_Btn_MenuTab_Ajustes"
            };
            int tabIdx = (int)tab;
            if (tabIdx >= 0 && tabIdx < tabVoices.Length)
            {
                AudioManager.I?.PlayNarration(tabVoices[tabIdx], true, 1.2f);
            }

            if (!gameObject.activeInHierarchy || tabPanels == null || tabPanels.Length == 0)
            {
                UpdateTabVisuals(tab);
                return;
            }

            if (_menuTransitionCoroutine != null) StopCoroutine(_menuTransitionCoroutine);
            _menuTransitionCoroutine = StartCoroutine(SwitchTabSequentialRoutine(tab));
        }

        private IEnumerator SwitchTabSequentialRoutine(MenuTab targetTab)
        {
            _isMenuTransitioning = true;
            SetMenuControlsInteractable(false);

            CanvasGroup activeOutGroup = FindFirstActiveTabCanvasGroup();
            if (activeOutGroup != null)
            {
                yield return FadeCanvasGroupRoutine(activeOutGroup, activeOutGroup.alpha, 0f, 0.09f);
            }

            UpdateTabVisuals(targetTab);

            int targetIdx = (int)targetTab;
            CanvasGroup targetInGroup = (tabPanels != null && targetIdx >= 0 && targetIdx < tabPanels.Length && tabPanels[targetIdx] != null)
                ? GetOrAddTabCanvasGroup(tabPanels[targetIdx])
                : null;
            if (targetInGroup != null)
            {
                yield return FadeCanvasGroupRoutine(targetInGroup, 0f, 1f, 0.13f);
            }

            SetMenuControlsInteractable(true);
            _isMenuTransitioning = false;
            _menuTransitionCoroutine = null;
        }

        private CanvasGroup FindFirstActiveTabCanvasGroup()
        {
            if (tabPanels == null) return null;
            for (int i = 0; i < tabPanels.Length; i++)
            {
                if (tabPanels[i] != null && tabPanels[i].activeSelf)
                {
                    return GetOrAddTabCanvasGroup(tabPanels[i]);
                }
            }
            return null;
        }

        private static CanvasGroup GetOrAddTabCanvasGroup(GameObject tabPanel)
        {
            if (tabPanel == null) return null;
            CanvasGroup cg = tabPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = tabPanel.AddComponent<CanvasGroup>();
            return cg;
        }

        private void UpdateTabVisuals(MenuTab activeTab)
        {
            if (tabPanels == null) return;

            for (int i = 0; i < tabPanels.Length; i++)
            {
                bool isActive = (i == (int)activeTab);
                if (tabPanels[i] != null)
                {
                    tabPanels[i].SetActive(isActive);
                    CanvasGroup tabCg = tabPanels[i].GetComponent<CanvasGroup>();
                    if (tabCg != null) tabCg.alpha = isActive ? 1f : 0f;
                }

                if (tabButtonBgs != null && i < tabButtonBgs.Length && tabButtonBgs[i] != null)
                {
                    tabButtonBgs[i].color = isActive ? TabActiveColor : TabInactiveColor;
                }

                if (tabButtonLabels != null && i < tabButtonLabels.Length && tabButtonLabels[i] != null)
                {
                    tabButtonLabels[i].color = isActive ? TabActiveText : TabInactiveText;
                    tabButtonLabels[i].fontStyle = FontStyles.Bold;
                }

                if (tabButtons != null && i < tabButtons.Length && tabButtons[i] != null)
                {
                    GazeInteractable tabGaze = tabButtons[i].GetComponent<GazeInteractable>();
                    if (tabGaze != null && tabButtonBgs != null && i < tabButtonBgs.Length && tabButtonBgs[i] != null)
                    {
                        tabGaze.SetBaseGraphicColor(tabButtonBgs[i].color);
                    }
                }
            }
        }

        public void SelectSuspectPreview(int index, bool silent)
        {
            if (!silent && IsTransitionBusy) return;
            _selectedSuspectIdx = Mathf.Clamp(index, 0, DefaultSuspectProfiles.Length - 1);
            if (!silent)
            {
                PlayUiSound(tabSwitchSound, 760f);
                string[] suspectVoices =
                {
                    "Voice_Suspect_SamuelTorres",
                    "Voice_Suspect_HugoBenavides",
                    "Voice_Suspect_CarlaMendoza",
                    "Voice_Suspect_RenzoAliaga"
                };
                AudioManager.I?.PlayNarration(suspectVoices[_selectedSuspectIdx], true, 1.0f);
            }

            SuspectQuickProfile prof = DefaultSuspectProfiles[_selectedSuspectIdx];
            if (suspectPreviewTitle != null) suspectPreviewTitle.text = prof.Name;
            if (suspectPreviewRole != null) suspectPreviewRole.text = prof.Role;
            if (suspectPreviewBadge != null)
            {
                suspectPreviewBadge.text = prof.Badge;
                suspectPreviewBadge.color = prof.BadgeColor;
            }
            if (suspectPreviewClues != null) suspectPreviewClues.text = prof.Clues;

            if (suspectCardBgs != null)
            {
                for (int i = 0; i < suspectCardBgs.Length; i++)
                {
                    if (suspectCardBgs[i] != null)
                    {
                        suspectCardBgs[i].color = (i == _selectedSuspectIdx)
                            ? new Color(0.11f, 0.34f, 0.45f, 0.98f)
                            : new Color(0.08f, 0.14f, 0.24f, 0.94f);
                        GazeInteractable cardGaze = suspectCardBgs[i].GetComponent<GazeInteractable>();
                        if (cardGaze != null) cardGaze.SetBaseGraphicColor(suspectCardBgs[i].color);
                    }
                }
            }
        }

        public void ApplyLightingPreset(SocLightingPreset preset)
        {
            if (IsTransitionBusy) return;
            PlayUiSound(tabSwitchSound, 940f);
            AudioManager.I?.PlayNarration("Voice_Btn_Iluminacion", true, 1.5f);
            if (SocLightingController.I != null)
            {
                SocLightingController.I.ApplyLightingPreset(preset);
            }
            UpdateLightingDisplay(preset);
        }

        private void UpdateLightingDisplay(SocLightingPreset preset)
        {
            if (txtLightingBadge == null) return;
            switch (preset)
            {
                case SocLightingPreset.SocCyan:
                    txtLightingBadge.text = "AMBIENTE: <b>SOC CYAN NEON</b>";
                    txtLightingBadge.color = AndesTypographyTheme.AccentCyan;
                    break;
                case SocLightingPreset.CyberNocturno:
                    txtLightingBadge.text = "AMBIENTE: <b>CYBER NOCTURNO</b>";
                    txtLightingBadge.color = AndesTypographyTheme.AccentViolet;
                    break;
                default:
                    txtLightingBadge.text = "AMBIENTE: <b>OFICINA CLARA</b>";
                    txtLightingBadge.color = AndesTypographyTheme.AccentEmerald;
                    break;
            }
        }

        public void PlayTestVoiceSample()
        {
            PlayUiSound(tabSwitchSound, 1020f);
            if (AudioManager.I != null)
            {
                AudioManager.I.PlayNarration("Voice_Btn_TestVoice", true, 0f);
            }
        }

        public void StartVirusPreviewFromMenu()
        {
            if (IsTransitionBusy) return;
            AudioManager.I?.PlayNarration("Voice_Btn_DemoVirus", true, 1.5f);
            if (_previewFxCoroutine != null) StopCoroutine(_previewFxCoroutine);
            _previewFxCoroutine = StartCoroutine(PreviewVirusPanoramicRoutine());
        }

        private IEnumerator PreviewVirusPanoramicRoutine()
        {
            _isMenuTransitioning = true;
            SetMenuControlsInteractable(false);
            PlayUiSound(modeSwitchSound, 520f);

            // Mover momentáneamente al centro de observación dentro de la oficina para apreciar toda la animación 3D
            Vector3 savedPos = Vector3.zero;
            Quaternion savedRot = Quaternion.identity;
            Transform playerTf = PlayerTeleportController.I != null ? PlayerTeleportController.I.transform : GameObject.Find("Player")?.transform;
            if (playerTf != null)
            {
                savedPos = playerTf.position;
                savedRot = playerTf.rotation;
            }

            if (menuCanvasGroup != null)
            {
                yield return FadeCanvasGroupRoutine(menuCanvasGroup, menuCanvasGroup.alpha, 0f, 0.16f);
            }
            SetMenuVisualHierarchyActive(false);

            if (PlayerTeleportController.I != null)
            {
                PlayerTeleportController.I.TeleportTo(new Vector3(0.0f, 0f, 0.90f), Quaternion.Euler(0f, 172f, 0f));
                float timeout = 1.2f;
                while (PlayerTeleportController.I.IsTeleporting && timeout > 0f)
                {
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (InfectionSpreadVisualizer.I != null)
            {
                InfectionSpreadVisualizer.I.PlayPreviewDemoSequence();
            }

            yield return new WaitForSecondsRealtime(4.5f);

            if (PlayerTeleportController.I != null && playerTf != null)
            {
                PlayerTeleportController.I.TeleportTo(savedPos, savedRot);
                float timeout = 1.2f;
                while (PlayerTeleportController.I.IsTeleporting && timeout > 0f)
                {
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            _previewFxCoroutine = null;
            _isMenuTransitioning = false;
            SetMenuVisualHierarchyActive(true);
            ShowMenu();
            UpdateTabVisuals(MenuTab.AjustesYFx);
            _currentTab = MenuTab.AjustesYFx;
        }

        public void SelectMode(SimMode mode)
        {
            if (IsTransitionBusy) return;
            PlayUiSound(modeSwitchSound, (mode == SimMode.Ataque) ? 440f : 660f);

            if (GameManager.I != null)
            {
                GameManager.I.SetMode(mode);
            }

            if (AudioManager.I != null)
            {
                AudioManager.I.PlayNarration(mode == SimMode.Ataque ? "Voice_02_ModoAtaqueElegido" : "Voice_03_ModoDefensaElegido", true, 1.5f);
            }

            UpdateModeDisplay();
        }

        private void OnExternalModeChanged(SimMode newMode)
        {
            UpdateModeDisplay();
            RefreshBottomPhasePills();
        }

        private void UpdateModeDisplay()
        {
            SimMode currentMode = (GameManager.I != null) ? GameManager.I.mode : SimMode.Ataque;

            if (currentMode == SimMode.Ataque)
            {
                if (txtModoSeleccionadoBadge != null)
                {
                    txtModoSeleccionadoBadge.text = "ACTIVO · MODO ATAQUE";
                    txtModoSeleccionadoBadge.color = AttackRed;
                }
                if (txtModoDescripcion != null)
                {
                    txtModoDescripcion.text =
                        "Recorrido guiado: PC 1 (Correo) -> PC 2 (SWIFT) -> PC 3 (SIEM)";
                }
                if (imgModoAtaqueBorder != null) imgModoAtaqueBorder.color = AttackRed;
                if (imgModoDefensaBorder != null) imgModoDefensaBorder.color = new Color(0.16f, 0.28f, 0.42f, 0.75f);
            }
            else
            {
                if (txtModoSeleccionadoBadge != null)
                {
                    txtModoSeleccionadoBadge.text = "ACTIVO · MODO DEFENSA";
                    txtModoSeleccionadoBadge.color = DefenseGreen;
                }
                if (txtModoDescripcion != null)
                {
                    txtModoDescripcion.text =
                        "Recorrido guiado: PC 1 (Sandbox) -> PC 2 (MFA) -> PC 3 (Firewall)";
                }
                if (imgModoAtaqueBorder != null) imgModoAtaqueBorder.color = new Color(0.16f, 0.28f, 0.42f, 0.75f);
                if (imgModoDefensaBorder != null) imgModoDefensaBorder.color = DefenseGreen;
            }
        }

        public void TogglePasosView()
        {
            if (IsTransitionBusy) return;
            SetPasosViewVisible(!_showingPasosView);
        }

        public void SetPasosViewVisible(bool showPasos)
        {
            _showingPasosView = showPasos;
            if (panelVistaModos != null) panelVistaModos.SetActive(!showPasos);
            if (panelVistaPasos != null) panelVistaPasos.SetActive(showPasos);
            if (txtBtnTogglePasosLabel != null)
            {
                txtBtnTogglePasosLabel.text = showPasos ? "VER MODOS" : "? GUIA RAPIDA";
            }
            if (showPasos && AudioManager.I != null)
            {
                AudioManager.I.PlayNarration("Voice_04_GuiaPasosMenu", true, 2.0f);
            }
        }

        public void OpenCreditsModal()
        {
            if (IsTransitionBusy) return;
            var modal = CreditsAndEthicsModalUI.I;
            if (modal == null)
            {
                modal = FindFirstObjectByType<CreditsAndEthicsModalUI>(FindObjectsInactive.Include);
            }
            if (modal != null)
            {
                modal.OpenModal();
            }
        }

        public void SetDwellTime(float seconds)
        {
            _currentDwellTime = seconds;
            PlayUiSound(tabSwitchSound, 1000f);

            GazeInteractable[] interactables = FindObjectsByType<GazeInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < interactables.Length; i++)
            {
                if (interactables[i] != null)
                {
                    interactables[i].DwellTime = _currentDwellTime;
                }
            }

            UpdateDwellDisplay();
            Debug.Log($"{LogPrefix} Dwell Time ajustado a {_currentDwellTime:F1}s para {interactables.Length} interactuables.");
        }

        private void DisableFloatingDecorativeRings()
        {
            HideNamedChild("Holo_Emisor_Piso");
            HideNamedChild("Holo_Anillo_Orbital_Exterior");
            HideNamedChild("Holo_Anillo_Orbital_Interior");

            HolographicOrbitRing[] rings = GetComponentsInChildren<HolographicOrbitRing>(true);
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] != null) rings[i].gameObject.SetActive(false);
            }
        }

        private void HideNamedChild(string childName)
        {
            Transform tr = transform.Find(childName);
            if (tr != null) tr.gameObject.SetActive(false);
        }

        private void SyncMenuGuidanceLabels()
        {
            Transform controlsTr = transform.Find("Holo_MenuFloatFrame/Canvas_MenuInicio_Simple/Tab_3_GuiaVR/Card_ControlesVR/Txt_ControlesVR");
            if (controlsTr != null && controlsTr.TryGetComponent(out TextMeshProUGUI ctrlTmp))
            {
                ctrlTmp.text = "<b>CLIC:</b> Selecciona y avanza a tu ritmo  ·  <b>AROS VERDES:</b> Teletransporte";
            }

            string[] stepTitles = { "1 · PC 1", "2 · PC 2", "3 · PC 3", "4 · TABLERO" };
            string[] stepBodies =
            {
                "Lee correo y activa Ataque o Defensa.",
                "Ve salto SWIFT ($81M) o Token MFA.",
                "Revisa logs SIEM y Firewall SOC.",
                "Elige al responsable final."
            };
            for (int i = 0; i < 4; i++)
            {
                Transform titleTr = transform.Find($"Holo_MenuFloatFrame/Canvas_MenuInicio_Simple/Tab_3_GuiaVR/Card_GuiaPaso_{i}/Txt_GuiaTitulo_{i}");
                if (titleTr != null && titleTr.TryGetComponent(out TextMeshProUGUI tt)) tt.text = stepTitles[i];

                Transform bodyTr = transform.Find($"Holo_MenuFloatFrame/Canvas_MenuInicio_Simple/Tab_3_GuiaVR/Card_GuiaPaso_{i}/Txt_GuiaBody_{i}");
                if (bodyTr != null && bodyTr.TryGetComponent(out TextMeshProUGUI bt)) bt.text = stepBodies[i];
            }

            Transform dwellHeader = transform.Find("Holo_MenuFloatFrame/Canvas_MenuInicio_Simple/Tab_4_AjustesYFx/Lbl_DwellHeader");
            if (dwellHeader != null && dwellHeader.TryGetComponent(out TextMeshProUGUI dh))
            {
                dh.text = "CONTROL DE INTERACCIÓN";
            }

            if (btnDwellRapido != null) btnDwellRapido.gameObject.SetActive(false);
            if (btnDwellEstandar != null) btnDwellEstandar.gameObject.SetActive(false);
            if (btnDwellAccesible != null) btnDwellAccesible.gameObject.SetActive(false);
        }

        private void UpdateDwellDisplay()
        {
            if (txtDwellActualBadge != null)
            {
                txtDwellActualBadge.text = "MODO ACTIVO: <b>SOLO CLIC MANUAL (SIN AUTODISPARO)</b>";
            }
        }

        private void EnsureBottomPhasesAndCaptionBar()
        {
            Transform canvasTr = transform.Find("Holo_MenuFloatFrame/Canvas_MenuInicio_Simple");
            Transform tab0Tr = canvasTr != null ? canvasTr.Find("Tab_0_Inicio") : null;
            if (canvasTr == null || tab0Tr == null || tab0Tr.Find("Bottom_3Phases_Bar") != null) return;

            // Ajustar botones inferiores de Tab 0 para dar espacio cómodo y simétrico a las 3 fases + subtítulo dentro del marco
            if (btnIniciarSimulacion != null && btnIniciarSimulacion.transform is RectTransform startRt)
            {
                startRt.anchoredPosition = new Vector2(startRt.anchoredPosition.x, -140f);
                startRt.sizeDelta = new Vector2(startRt.sizeDelta.x, 58f);
            }
            if (btnTogglePasos != null && btnTogglePasos.transform is RectTransform pasosRt)
            {
                pasosRt.anchoredPosition = new Vector2(pasosRt.anchoredPosition.x, -202f);
                pasosRt.sizeDelta = new Vector2(pasosRt.sizeDelta.x, 42f);
            }
            if (btnAbrirCreditos != null && btnAbrirCreditos.transform is RectTransform credRt)
            {
                credRt.anchoredPosition = new Vector2(credRt.anchoredPosition.x, -202f);
                credRt.sizeDelta = new Vector2(credRt.sizeDelta.x, 42f);
            }

            GameObject barGO = new GameObject("Bottom_3Phases_Bar");
            barGO.transform.SetParent(tab0Tr, false);
            RectTransform barRect = barGO.AddComponent<RectTransform>();
            barRect.anchoredPosition = new Vector2(0f, -254f);
            barRect.sizeDelta = new Vector2(930f, 40f);
            Image barBg = barGO.AddComponent<Image>();
            barBg.color = new Color(0.03f, 0.08f, 0.14f, 0.96f);
            barBg.raycastTarget = false;

            _bottomPhasePillBgs = new Image[3];
            _bottomPhasePillTexts = new TextMeshProUGUI[3];

            for (int i = 0; i < 3; i++)
            {
                float px = (i - 1) * 304f;
                GameObject pill = new GameObject($"PhasePill_{i}");
                pill.transform.SetParent(barGO.transform, false);
                RectTransform pr = pill.AddComponent<RectTransform>();
                pr.anchoredPosition = new Vector2(px, 0f);
                pr.sizeDelta = new Vector2(290f, 34f);
                Image pImg = pill.AddComponent<Image>();
                pImg.color = new Color(0.07f, 0.14f, 0.22f, 0.96f);
                pImg.raycastTarget = false;
                _bottomPhasePillBgs[i] = pImg;

                GameObject txtGo = new GameObject("Txt");
                txtGo.transform.SetParent(pill.transform, false);
                RectTransform tr = txtGo.AddComponent<RectTransform>();
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.sizeDelta = new Vector2(-10f, -4f);
                TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
                AndesTypographyTheme.StyleBadge(tmp, AndesTypographyTheme.TextPrimary, 12.5f);
                tmp.raycastTarget = false;
                _bottomPhasePillTexts[i] = tmp;
            }

            // Barra de subtítulo guía integrada limpiamente en la base interna del menú
            GameObject capGo = new GameObject("Menu_VoiceCaptionPill");
            capGo.transform.SetParent(canvasTr, false);
            RectTransform capRect = capGo.AddComponent<RectTransform>();
            capRect.anchoredPosition = new Vector2(0f, -298f);
            capRect.sizeDelta = new Vector2(930f, 36f);
            Image capImg = capGo.AddComponent<Image>();
            capImg.color = new Color(0.015f, 0.045f, 0.09f, 0.96f);
            capImg.raycastTarget = false;

            GameObject capTxtGo = new GameObject("Txt_MenuVoiceCaption");
            capTxtGo.transform.SetParent(capGo.transform, false);
            RectTransform ctr = capTxtGo.AddComponent<RectTransform>();
            ctr.anchorMin = Vector2.zero;
            ctr.anchorMax = Vector2.one;
            ctr.sizeDelta = new Vector2(-20f, -4f);
            _menuVoiceCaptionText = capTxtGo.AddComponent<TextMeshProUGUI>();
            AndesTypographyTheme.StyleBodyCentered(_menuVoiceCaptionText, AndesTypographyTheme.AccentCyan, 13f, 4f);
            _menuVoiceCaptionText.text = "Pulsa o haz clic sobre cualquier botón para activarlo y escuchar qué hace.";
            _menuVoiceCaptionText.raycastTarget = false;

            AndesTypographyTheme.ApplyTypographyToTree(barGO.transform, true, true);
            AndesTypographyTheme.ApplyTypographyToTree(capGo.transform, true, true);
        }

        private void RefreshBottomPhasePills()
        {
            if (_bottomPhasePillTexts == null || _bottomPhasePillBgs == null) return;
            SimMode mode = GameManager.I != null ? GameManager.I.mode : SimMode.Ataque;
            string[] names = mode == SimMode.Defensa
                ? new[] { "1. SANDBOX (PC 1)", "2. MFA/VLAN (PC 2)", "3. FIREWALL (PC 3)" }
                : new[] { "1. CORREO (PC 1)", "2. SWIFT (PC 2)", "3. SIEM (PC 3)" };

            for (int i = 0; i < 3; i++)
            {
                bool done = GameManager.I != null && GameManager.I.IsPhaseCompleted(mode, i);
                if (_bottomPhasePillBgs[i] != null)
                {
                    _bottomPhasePillBgs[i].color = done
                        ? new Color(0.07f, 0.30f, 0.18f, 0.98f)
                        : new Color(0.07f, 0.14f, 0.22f, 0.96f);
                }
                if (_bottomPhasePillTexts[i] != null)
                {
                    _bottomPhasePillTexts[i].text = done
                        ? $"<color=#38F28A><b>[✓] {names[i]}</b></color>"
                        : $"<color=#ADC4DD>[○] {names[i]}</color>";
                }
            }
        }

        private void HandleMenuNarrationStarted(string _, string caption)
        {
            if (_menuVoiceCaptionText != null && !string.IsNullOrEmpty(caption))
            {
                _menuVoiceCaptionText.text = $"<color=#00E5FF><b>GUIA:</b></color> <color=#E8F1FC>{caption}</color>";
            }
        }

        private void HandleMenuNarrationStopped()
        {
            if (_menuVoiceCaptionText != null)
            {
                SimMode mode = GameManager.I != null ? GameManager.I.mode : SimMode.Ataque;
                int done = GameManager.I != null ? GameManager.I.GetCompletedPhaseCount(mode) : 0;
                _menuVoiceCaptionText.text = $"<color=#94A3B8>Fases completadas ({mode}): <b>{done}/3</b> · Pulsa cualquier botón para activarlo y escuchar qué hace.</color>";
            }
        }

        public void ToggleAudio()
        {
            _audioMuted = !_audioMuted;
            AudioListener.volume = _audioMuted ? 0f : 1f;

            if (txtAudioStatus != null)
            {
                txtAudioStatus.text = _audioMuted ? "AUDIO: OFF" : "AUDIO: ON";
            }

            PlayUiSound(tabSwitchSound, _audioMuted ? 300f : 800f);
            if (!_audioMuted && AudioManager.I != null)
            {
                AudioManager.I.PlayNarration("Voice_Btn_AudioToggle", true, 0.5f);
            }
        }

        private void DisableAutoPlayOnEntrances()
        {
            HolographicPanelEntrance[] entrances = GetComponentsInChildren<HolographicPanelEntrance>(true);
            for (int i = 0; i < entrances.Length; i++)
            {
                if (entrances[i] != null) entrances[i].SetPlayOnEnable(false);
            }
        }

        private void SetMenuControlsInteractable(bool interactable)
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                buttons[i].interactable = interactable;
                CanvasGroup cg = buttons[i].GetComponent<CanvasGroup>();
                if (cg == null) cg = buttons[i].gameObject.AddComponent<CanvasGroup>();
                cg.alpha = interactable ? 1f : 0.46f;
                cg.interactable = interactable;
            }

            GazeInteractable[] gazes = GetComponentsInChildren<GazeInteractable>(true);
            for (int i = 0; i < gazes.Length; i++)
            {
                if (gazes[i] != null) gazes[i].SetInteractable(interactable);
            }
        }

        private static IEnumerator FadeCanvasGroupRoutine(CanvasGroup group, float fromAlpha, float toAlpha, float duration)
        {
            if (group == null) yield break;
            group.alpha = fromAlpha;
            float safeDuration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;
            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / safeDuration));
                yield return null;
            }
            group.alpha = toAlpha;
        }

        private void SetMenuVisualHierarchyActive(bool active)
        {
            if (holoFloatingRoot != null)
            {
                holoFloatingRoot.gameObject.SetActive(active);
                return;
            }
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child != null) child.gameObject.SetActive(active);
            }
        }

        public void IniciarSimulacion()
        {
            if (IsTransitionBusy) return;
            if (_previewFxCoroutine != null)
            {
                StopCoroutine(_previewFxCoroutine);
                _previewFxCoroutine = null;
            }
            StartCoroutine(IniciarSimulacionRoutine(null));
        }

        public void IniciarSimulacionToPoint(string teleportObjectName)
        {
            if (IsTransitionBusy) return;
            if (_previewFxCoroutine != null)
            {
                StopCoroutine(_previewFxCoroutine);
                _previewFxCoroutine = null;
            }
            StartCoroutine(IniciarSimulacionRoutine(teleportObjectName));
        }

        private IEnumerator IniciarSimulacionRoutine(string overrideTeleportName)
        {
            _isStarting = true;
            _isMenuTransitioning = true;
            SetMenuControlsInteractable(false);
            Debug.Log($"{LogPrefix} <color=#00F2FE><b>Iniciando simulacion forense...</b></color>");

            if (startSimWarpSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(startSimWarpSound);
            }
            else if (AudioManager.I != null)
            {
                AudioManager.I.PlayGazeClick();
            }
            else
            {
                PlayUiSound(null, 1200f);
            }

            if (AudioManager.I != null)
            {
                AudioManager.I.PlayMusicTrack(MusicTheme.CyberInvestigation, 1.5f);
            }

            if (menuCanvasGroup != null)
            {
                yield return FadeCanvasGroupRoutine(menuCanvasGroup, menuCanvasGroup.alpha, 0f, 0.20f);
            }
            SetMenuVisualHierarchyActive(false);

            if (GameManager.I != null)
            {
                GameManager.I.StartSimulationTimer();
            }

            TeleportPoint targetPoint = null;
            if (!string.IsNullOrEmpty(overrideTeleportName))
            {
                GameObject overrideObj = GameObject.Find(overrideTeleportName);
                if (overrideObj != null) targetPoint = overrideObj.GetComponent<TeleportPoint>();
            }
            if (targetPoint == null)
            {
                ResolveTeleportDestination();
                targetPoint = teleportDestination;
            }

            if (PlayerTeleportController.I != null)
            {
                if (targetPoint != null)
                {
                    PlayerTeleportController.I.TeleportToPoint(targetPoint);
                }
                else
                {
                    PlayerTeleportController.I.TeleportTo(new Vector3(1.40f, 0f, -2.50f), Quaternion.identity);
                }

                float timeout = 1.2f;
                while (PlayerTeleportController.I.IsTeleporting && timeout > 0f)
                {
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return null;
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.20f);
            }

            if (ScenarioFlowController.I != null)
            {
                ScenarioFlowController.I.SetStep(ScenarioStep.Step2_Oficina3D);
            }

            _isStarting = false;
            _isMenuTransitioning = false;

            // Abrir automáticamente la interfaz guiada de la estación inicial después de terminar el teletransporte
            bool openedStationOverlay = false;
            if (VrInspectionOverlayManager.I != null)
            {
                string destName = targetPoint != null ? targetPoint.gameObject.name : string.Empty;
                if (destName.IndexOf("Puesto2", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    openedStationOverlay = true;
                    if (GameManager.I != null && GameManager.I.mode == SimMode.Defensa)
                        VrInspectionOverlayManager.I.OpenQuarantineInspection(1);
                    else
                        VrInspectionOverlayManager.I.OpenSwiftInspection();
                }
                else if (destName.IndexOf("Puesto3", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         destName.IndexOf("Logs", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    openedStationOverlay = true;
                    if (GameManager.I != null && GameManager.I.mode == SimMode.Defensa)
                        VrInspectionOverlayManager.I.OpenQuarantineInspection(2);
                    else
                        VrInspectionOverlayManager.I.OpenSiemLogInspection();
                }
                else if (destName.IndexOf("Tablero", StringComparison.OrdinalIgnoreCase) < 0 &&
                         destName.IndexOf("ConsolaDefensa", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    openedStationOverlay = true;
                    if (GameManager.I != null && GameManager.I.mode == SimMode.Defensa)
                        VrInspectionOverlayManager.I.OpenQuarantineInspection(0);
                    else
                        VrInspectionOverlayManager.I.OpenEmailInspection(0);
                }
            }

            if (!openedStationOverlay && AudioManager.I != null)
            {
                AudioManager.I.PlayNarration("Voice_05_InicioOficina", true, 2.0f);
            }

            HideMenu();
        }

        public void HideMenu()
        {
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.alpha = 0f;
                menuCanvasGroup.interactable = false;
                menuCanvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }

        public void ShowMenu()
        {
            _isStarting = false;
            _isMenuTransitioning = false;
            gameObject.SetActive(true);
            SetMenuVisualHierarchyActive(true);
            DisableFloatingDecorativeRings();
            DisableAutoPlayOnEntrances();

            if (_menuTransitionCoroutine != null) StopCoroutine(_menuTransitionCoroutine);
            _menuTransitionCoroutine = StartCoroutine(ShowMenuFadeInRoutine());
        }

        private IEnumerator ShowMenuFadeInRoutine()
        {
            _isMenuTransitioning = true;
            SetMenuControlsInteractable(false);

            SetPasosViewVisible(false);
            _currentTab = MenuTab.MisionYModos;
            UpdateTabVisuals(MenuTab.MisionYModos);
            UpdateModeDisplay();
            UpdateDwellDisplay();
            UpdateLightingDisplay(SocLightingController.I != null ? SocLightingController.I.ActivePreset : SocLightingPreset.OficinaClara);

            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.interactable = true;
                menuCanvasGroup.blocksRaycasts = true;
                yield return FadeCanvasGroupRoutine(menuCanvasGroup, 0f, 1f, 0.20f);
            }

            SetMenuControlsInteractable(true);
            _isMenuTransitioning = false;
            _menuTransitionCoroutine = null;

            if (AudioManager.I != null)
            {
                AudioManager.I.PlayNarration("Voice_01_Bienvenida", true, 3.0f);
            }
        }

        private void ResolveTeleportDestination()
        {
            if (teleportDestination != null) return;

            TeleportPoint[] points = FindObjectsByType<TeleportPoint>(FindObjectsSortMode.None);
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].gameObject.name.IndexOf("01", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    points[i].PointName.IndexOf("Carla", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    teleportDestination = points[i];
                    break;
                }
            }
        }

        private void PlayUiSound(AudioClip clip, float proceduralFreq = 600f)
        {
            if (_audioMuted || audioSource == null) return;

            if (clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
            else
            {
                AudioClip synth = CreateToneClip($"UiTone_{proceduralFreq}", proceduralFreq, 0.08f);
                audioSource.PlayOneShot(synth, 0.35f);
            }
        }

        private AudioClip CreateToneClip(string name, float freq, float duration)
        {
            int sampleRate = 44100;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = 1f - (float)i / samples;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
