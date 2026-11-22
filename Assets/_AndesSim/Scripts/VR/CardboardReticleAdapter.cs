using System;
using AndesSim.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AndesSim.VR
{
    /// <summary>
    /// Adaptador y controlador de retícula central para visores VR (Google Cardboard XR / Mobile VR).
    /// Simulación VR ANDES-SIM (BANCO ANDINO) - Escenario 1: "Oficina de pagos".
    /// Se adjunta a la 'Main Camera' del Player.
    /// - Emite un Raycast central continuo (Viewport 0.5, 0.5) hasta 15m sobre la capa "Interactive".
    /// - Detecta componentes GazeInteractable y gestiona OnPointerEnter / OnPointerExit / OnPointerClick.
    /// - Soporta pulsación por toque de pantalla (TouchPhase.Began / Clic) o por permanencia (Dwell Time).
    /// - Proyecta una retícula flotante con anillo de progreso radial y etiqueta descriptiva del objeto enfocado.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CardboardReticleAdapter : MonoBehaviour
    {
        private const string LogPrefix = "[ANDES-SIM - ReticleAdapter]";
        private const string InteractiveLayerName = "Interactive";
        private const int InteractiveLayerIndex = 8;

        [Header("--- Parámetros del Raycast de Mirada ---")]
        [Tooltip("Distancia máxima de interacción por mirada (15 metros según especificación).")]
        [Range(1f, 30f)]
        [SerializeField] private float maxDistance = 15f;

        [Tooltip("Distancia default de la retícula en reposo cuando no colisiona con ningún objeto interactivo.")]
        [SerializeField] private float defaultDistance = 2.5f;

        [Tooltip("Máscara de capas para la interacción (capa 'Interactive').")]
        [SerializeField] private LayerMask interactiveMask;

        [Header("--- Elementos Visuales de la Retícula (World Space) ---")]
        [Tooltip("Transform raíz del canvas flotante de la retícula.")]
        [SerializeField] private Transform reticleRoot;

        [Tooltip("Punto o círculo estático central de la retícula.")]
        [SerializeField] private Image reticleCenterDot;

        [Tooltip("Anillo circular de progreso de mirada (Image Type: Filled - Radial 360).")]
        [SerializeField] private Image reticleProgressRing;

        [Tooltip("Etiqueta flotante para mostrar el nombre del interactable enfocado.")]
        [SerializeField] private TMP_Text reticleLabelText;

        [Header("--- Estilo y Colores ---")]
        [SerializeField] private Color defaultReticleColor = new Color(1f, 1f, 1f, 0.72f);
        [SerializeField] private Color activeHoverColor = new Color(0f, 0.96f, 1.0f, 1.0f);
        [SerializeField] private Color progressFillColor = new Color(0.22f, 0.96f, 0.56f, 1.0f);
        [SerializeField] private Color trackRingColor = new Color(0f, 0.90f, 1.0f, 0.58f);

        [Tooltip("Anillo de pista tenue que sirve de guía al progreso radial.")]
        [SerializeField] private Image reticleTrackRing;

        // Componentes y estado interno
        private static CardboardReticleAdapter _activeInstance;
        private Camera _playerCamera;
        private GazeInteractable _currentInteractable;
        private RaycastHit _currentHit;
        private bool _isHittingInteractable;
        private GameObject _labelContainerGO;
        private readonly RaycastHit[] _raycastHitBuffer = new RaycastHit[24];
        private float _clickPulseTimer = 0f;
        private const float ClickPulseDuration = 0.24f;
        private bool _trackingTouchTap = false;
        private Vector2 _touchTapDownPos;
        private float _touchTapMaxDrag = 0f;
        private const float TouchTapMaxDragPx = 28f;

        public GazeInteractable CurrentTarget => _currentInteractable;
        public bool IsHittingInteractable => _isHittingInteractable;

        /// <summary>
        /// Dispara la animación visual de confirmación en la retícula únicamente al ejecutar un clic explícito.
        /// </summary>
        public static void NotifyClickExecuted()
        {
            if (_activeInstance != null)
            {
                _activeInstance._clickPulseTimer = ClickPulseDuration;
            }
        }

        private void Awake()
        {
            _activeInstance = this;
            _playerCamera = GetComponent<Camera>();
            if (_playerCamera != null && !UnityEngine.XR.XRSettings.isDeviceActive)
            {
                _playerCamera.rect = new Rect(0f, 0f, 1f, 1f);
            }

            // Configurar máscara de capa "Interactive"
            int layerId = LayerMask.NameToLayer(InteractiveLayerName);
            if (layerId != -1)
            {
                interactiveMask = 1 << layerId;
            }
            else
            {
                interactiveMask = 1 << InteractiveLayerIndex;
            }

            // Construir o validar la UI flotante de la retícula
            EnsureReticleVisuals();
            EnsureEventSystemExists();
        }

        private void EnsureEventSystemExists()
        {
            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                esObj.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        private void Update()
        {
            PerformCentralGazeRaycast();
            HandleInputTrigger();
            UpdateReticleVisuals();
        }

        /// <summary>
        /// Emite un raycast sin asignaciones de memoria y resuelve el objetivo GazeInteractable válido más cercano,
        /// ignorando colisionadores contenedores sin GazeInteractable (ej. chasis de monitor) y respetando oclusores.
        /// </summary>
        private bool TryRaycastInteractive(Ray ray, out RaycastHit bestHit, out GazeInteractable bestInteractable)
        {
            bestHit = default;
            bestInteractable = null;

            int interactiveLayer = LayerMask.NameToLayer(InteractiveLayerName);
            int occluderMask = LayerMask.GetMask("Default", "Environment", "Obstacle");
            int combinedMask = (interactiveMask.value != 0) ? (interactiveMask.value | occluderMask) : ~0;

            int hitCount = Physics.RaycastNonAlloc(ray, _raycastHitBuffer, maxDistance, combinedMask, QueryTriggerInteraction.Collide);
            if (hitCount <= 0) return false;

            // Ordenamiento por inserción por distancia (0 GC)
            for (int i = 1; i < hitCount; i++)
            {
                RaycastHit key = _raycastHitBuffer[i];
                int j = i - 1;
                while (j >= 0 && _raycastHitBuffer[j].distance > key.distance)
                {
                    _raycastHitBuffer[j + 1] = _raycastHitBuffer[j];
                    j--;
                }
                _raycastHitBuffer[j + 1] = key;
            }

            bool restrictToCredits = CreditsAndEthicsModalUI.I != null && CreditsAndEthicsModalUI.I.IsOpen;
            bool restrictToEndPanel = !restrictToCredits && EndScenarioPanelUI.I != null && EndScenarioPanelUI.I.IsOpen;
            bool overlayOnly = !restrictToCredits && !restrictToEndPanel && VrInspectionOverlayManager.I != null && VrInspectionOverlayManager.I.IsOpen;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidate = _raycastHitBuffer[i];
                if (candidate.collider == null) continue;

                if (restrictToCredits && !CreditsAndEthicsModalUI.I.IsModalTransform(candidate.collider.transform))
                {
                    continue;
                }
                if (restrictToEndPanel && !EndScenarioPanelUI.I.IsPanelTransform(candidate.collider.transform))
                {
                    continue;
                }
                if (overlayOnly && !VrInspectionOverlayManager.I.IsOverlayTransform(candidate.collider.transform))
                {
                    // Cuando un modal/HUD está abierto, ignorar por completo colisionadores detrás del panel.
                    continue;
                }

                int hitLayer = candidate.collider.gameObject.layer;
                if (hitLayer == interactiveLayer)
                {
                    GazeInteractable interactable = candidate.collider.GetComponentInParent<GazeInteractable>();
                    if (interactable != null && interactable.isActiveAndEnabled && interactable.IsInteractable)
                    {
                        bestHit = candidate;
                        bestInteractable = interactable;
                        return true;
                    }
                    // Colisionador contenedor sin GazeInteractable o botón temporalmente bloqueado
                    continue;
                }

                // Oclusor opaco (pared, puerta, escritorio): detener el rayo
                return false;
            }

            return false;
        }

        /// <summary>
        /// Ejecuta el raycast continuo desde el centro de la cámara hacia la capa Interactive.
        /// </summary>
        private void PerformCentralGazeRaycast()
        {
            if (_currentInteractable != null && !_currentInteractable.IsInteractable)
            {
                _currentInteractable.OnPointerExit();
                _currentInteractable = null;
                _isHittingInteractable = false;
            }

            Ray centerRay = _playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (TryRaycastInteractive(centerRay, out RaycastHit hit, out GazeInteractable interactable))
            {
                _currentHit = hit;
                _isHittingInteractable = true;

                if (interactable != _currentInteractable)
                {
                    if (_currentInteractable != null)
                    {
                        _currentInteractable.OnPointerExit();
                    }

                    _currentInteractable = interactable;
                    if (_currentInteractable != null)
                    {
                        _currentInteractable.OnPointerEnter();
                    }
                }
                return;
            }

            // Si no impactó un objeto interactivo o fue ocluido por una pared/columna:
            _isHittingInteractable = false;

            if (_currentInteractable != null)
            {
                _currentInteractable.OnPointerExit();
                _currentInteractable = null;
            }
        }

        /// <summary>
        /// Detecta clics de mouse, toque limpio (tap sin arrastre de cámara) o tecla Enter.
        /// En pantalla táctil diferencia entre deslizar el dedo para mirar alrededor y tocar para interactuar.
        /// </summary>
        private void HandleInputTrigger()
        {
            bool isTriggered = false;
            bool isTouchTap = false;
            Vector2 screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            bool hasPointerPos = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                isTriggered = true;
                screenPos = Mouse.current.position.ReadValue();
                hasPointerPos = true;
            }
            if (Touchscreen.current != null)
            {
                var primary = Touchscreen.current.primaryTouch;
                var phase = primary.phase.ReadValue();
                Vector2 touchPos = primary.position.ReadValue();

                if (primary.press.wasPressedThisFrame || phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    _trackingTouchTap = true;
                    _touchTapDownPos = touchPos;
                    _touchTapMaxDrag = 0f;
                }

                if (_trackingTouchTap && primary.press.isPressed)
                {
                    float dragDist = Vector2.Distance(touchPos, _touchTapDownPos);
                    if (dragDist > _touchTapMaxDrag) _touchTapMaxDrag = dragDist;
                }

                if (_trackingTouchTap && (primary.press.wasReleasedThisFrame || phase == UnityEngine.InputSystem.TouchPhase.Ended))
                {
                    float finalDist = Vector2.Distance(touchPos, _touchTapDownPos);
                    if (finalDist > _touchTapMaxDrag) _touchTapMaxDrag = finalDist;

                    if (_touchTapMaxDrag <= TouchTapMaxDragPx)
                    {
                        isTriggered = true;
                        isTouchTap = true;
                        screenPos = touchPos;
                        hasPointerPos = true;
                    }
                    _trackingTouchTap = false;
                }
                else if (phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    _trackingTouchTap = false;
                }
            }
            if (Pointer.current != null &&
                !(Pointer.current is Touchscreen) &&
                !(Pointer.current is Mouse) &&
                Pointer.current.press.wasPressedThisFrame)
            {
                isTriggered = true;
                screenPos = Pointer.current.position.ReadValue();
                hasPointerPos = true;
            }
            if (Keyboard.current != null &&
                (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            {
                isTriggered = true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetMouseButtonDown(0))
                {
                    isTriggered = true;
                    screenPos = Input.mousePosition;
                    hasPointerPos = true;
                }
                if (Input.touchCount > 0)
                {
                    Touch t = Input.GetTouch(0);
                    if (t.phase == UnityEngine.TouchPhase.Began)
                    {
                        _trackingTouchTap = true;
                        _touchTapDownPos = t.position;
                        _touchTapMaxDrag = 0f;
                    }
                    else if (_trackingTouchTap && (t.phase == UnityEngine.TouchPhase.Moved || t.phase == UnityEngine.TouchPhase.Stationary))
                    {
                        float dragDist = Vector2.Distance(t.position, _touchTapDownPos);
                        if (dragDist > _touchTapMaxDrag) _touchTapMaxDrag = dragDist;
                    }
                    else if (_trackingTouchTap && t.phase == UnityEngine.TouchPhase.Ended)
                    {
                        float finalDist = Vector2.Distance(t.position, _touchTapDownPos);
                        if (finalDist > _touchTapMaxDrag) _touchTapMaxDrag = finalDist;

                        if (_touchTapMaxDrag <= TouchTapMaxDragPx)
                        {
                            isTriggered = true;
                            isTouchTap = true;
                            screenPos = t.position;
                            hasPointerPos = true;
                        }
                        _trackingTouchTap = false;
                    }
                    else if (t.phase == UnityEngine.TouchPhase.Canceled)
                    {
                        _trackingTouchTap = false;
                    }
                }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    isTriggered = true;
                }
            }
            catch { }
#endif

            if (!isTriggered) return;

            // En toque móvil: si tocó directamente un botón/objeto en pantalla, activarlo; si tocó espacio libre, activar la retícula central.
            if (isTouchTap && hasPointerPos && _playerCamera != null)
            {
                Ray tapRay = _playerCamera.ScreenPointToRay(screenPos);
                if (TryRaycastInteractive(tapRay, out _, out GazeInteractable directTarget) && directTarget != null)
                {
                    Debug.Log($"{LogPrefix} Tap directo sobre '{directTarget.InteractableLabel}'.");
                    directTarget.OnPointerClick();
                    return;
                }
            }

            // 1. Si la retícula central enfoca un interactuable:
            if (_currentInteractable != null)
            {
                Debug.Log($"{LogPrefix} Input manual detectado sobre '{_currentInteractable.InteractableLabel}'.");
                _currentInteractable.OnPointerClick();
                return;
            }

            // 2. Fallback por clic en otra posición de pantalla (Editor):
            if (hasPointerPos && _playerCamera != null)
            {
                Ray pointerRay = _playerCamera.ScreenPointToRay(screenPos);
                if (TryRaycastInteractive(pointerRay, out RaycastHit hit, out GazeInteractable interactable) && interactable != null)
                {
                    Debug.Log($"{LogPrefix} Clic directo sobre '{interactable.InteractableLabel}'.");
                    interactable.OnPointerClick();
                }
            }
        }

        /// <summary>
        /// <summary>
        /// Posiciona la retícula en el espacio 3D y actualiza el anillo de progreso y la etiqueta.
        /// </summary>
        private void UpdateReticleVisuals()
        {
            if (reticleRoot == null) return;

            float clickAnimProgress = 0f;
            if (_clickPulseTimer > 0f)
            {
                _clickPulseTimer = Mathf.Max(0f, _clickPulseTimer - Time.unscaledDeltaTime);
                clickAnimProgress = _clickPulseTimer / ClickPulseDuration;
            }

            Ray centerRay = _playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (_isHittingInteractable && _currentInteractable != null && _currentInteractable.IsInteractable)
            {
                // Posicionar ligeramente separada de la superficie impactada
                reticleRoot.position = _currentHit.point - (centerRay.direction * 0.04f);
                reticleRoot.rotation = Quaternion.LookRotation(centerRay.direction);

                // Escalar ergonómicamente con la distancia + respuesta inmediata al apuntar un elemento clicable
                float distance = Vector3.Distance(_playerCamera.transform.position, _currentHit.point);
                float scaleFactor = Mathf.Clamp(distance * 0.00175f, 0.0009f, 0.0085f);

                if (clickAnimProgress > 0f)
                {
                    scaleFactor *= (1f + 0.18f * clickAnimProgress);
                }
                reticleRoot.localScale = Vector3.one * scaleFactor;

                // Actualizar textos y colores con etiqueta limpia y píldora adaptativa
                string cleanLabel = StripRichTextTags(_currentInteractable.InteractableLabel);
                bool hasLabel = !string.IsNullOrEmpty(cleanLabel);
                if (reticleLabelText != null)
                {
                    reticleLabelText.text = cleanLabel;
                }

                if (_labelContainerGO != null)
                {
                    _labelContainerGO.SetActive(hasLabel);
                    if (hasLabel && reticleLabelText != null)
                    {
                        RectTransform pillRect = _labelContainerGO.GetComponent<RectTransform>();
                        if (pillRect != null)
                        {
                            float w = Mathf.Clamp(reticleLabelText.preferredWidth + 24f, 115f, 320f);
                            pillRect.sizeDelta = new Vector2(w, 24f);
                        }
                    }
                }
                else if (reticleLabelText != null)
                {
                    reticleLabelText.gameObject.SetActive(hasLabel);
                }

                if (reticleTrackRing != null)
                {
                    reticleTrackRing.gameObject.SetActive(true);
                    reticleTrackRing.color = trackRingColor;
                    reticleTrackRing.rectTransform.localScale = Vector3.one * (clickAnimProgress > 0f ? 1.15f : 1.0f);
                }

                if (reticleProgressRing != null)
                {
                    // Solo se ilumina al hacer clic explícito (0f mientras solo se mira)
                    reticleProgressRing.fillAmount = clickAnimProgress;
                    reticleProgressRing.color = progressFillColor;
                }

                if (reticleCenterDot != null)
                {
                    reticleCenterDot.color = activeHoverColor;
                    reticleCenterDot.rectTransform.localScale = Vector3.one * 1.25f;
                }
            }
            else
            {
                // Posición de reposo: proyectar sobre el panel modal activo si está abierto para no desaparecer detrás
                float idleDistance = defaultDistance;
                if (CreditsAndEthicsModalUI.I != null &&
                    CreditsAndEthicsModalUI.I.TryRaycastModalPlane(centerRay, out float creditsDist))
                {
                    idleDistance = Mathf.Max(0.12f, creditsDist - 0.03f);
                }
                else if (EndScenarioPanelUI.I != null &&
                         EndScenarioPanelUI.I.TryRaycastPanelPlane(centerRay, out float endDist))
                {
                    idleDistance = Mathf.Max(0.12f, endDist - 0.03f);
                }
                else if (VrInspectionOverlayManager.I != null &&
                         VrInspectionOverlayManager.I.TryRaycastOverlayPlane(centerRay, out float overlayDist))
                {
                    idleDistance = Mathf.Max(0.12f, overlayDist - 0.03f);
                }

                reticleRoot.position = centerRay.origin + (centerRay.direction * idleDistance);
                reticleRoot.rotation = Quaternion.LookRotation(centerRay.direction);

                float scaleFactor = Mathf.Clamp(idleDistance * 0.0016f, 0.00085f, 0.008f);
                reticleRoot.localScale = Vector3.one * scaleFactor;

                if (_labelContainerGO != null)
                {
                    _labelContainerGO.SetActive(false);
                }
                else if (reticleLabelText != null)
                {
                    reticleLabelText.text = string.Empty;
                    reticleLabelText.gameObject.SetActive(false);
                }

                if (reticleTrackRing != null)
                {
                    reticleTrackRing.gameObject.SetActive(false);
                }

                if (reticleProgressRing != null)
                {
                    reticleProgressRing.fillAmount = 0f;
                }

                if (reticleCenterDot != null)
                {
                    reticleCenterDot.color = defaultReticleColor;
                    reticleCenterDot.rectTransform.localScale = Vector3.one;
                }
            }
        }

        private static string StripRichTextTags(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            int lineBreak = raw.IndexOf('\n');
            string singleLine = lineBreak >= 0 ? raw.Substring(0, lineBreak) : raw;
            if (singleLine.IndexOf('<') < 0) return singleLine.Trim();

            System.Text.StringBuilder sb = new System.Text.StringBuilder(singleLine.Length);
            bool insideTag = false;
            for (int i = 0; i < singleLine.Length; i++)
            {
                char ch = singleLine[i];
                if (ch == '<') { insideTag = true; continue; }
                if (ch == '>') { insideTag = false; continue; }
                if (!insideTag) sb.Append(ch);
            }
            return sb.ToString().Trim();
        }

        #region Generación Procedural y Resiliente de la Retícula

        /// <summary>
        /// Asegura que existan los objetos y componentes de la retícula en la escena; los crea automáticamente si no existen.
        /// </summary>
        private void EnsureReticleVisuals()
        {
            if (reticleRoot != null) return;

            // 1. Crear Canvas en World Space
            GameObject canvasGO = new GameObject("CardboardReticleCanvas");
            canvasGO.transform.SetParent(transform, false);

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10000;

            RectTransform canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(200, 200);
            reticleRoot = canvasGO.transform;

            // 2. Sprite procedural de anillo fino de alta precisión y punto suave
            Sprite circleSprite = GenerateCircleSprite(64, isRing: false, innerRatio: 0f);
            Sprite ringSprite = GenerateCircleSprite(64, isRing: true, innerRatio: 0.86f);

            // 3. Crear Punto Central
            GameObject dotGO = new GameObject("ReticleCenterDot");
            dotGO.transform.SetParent(reticleRoot, false);
            reticleCenterDot = dotGO.AddComponent<Image>();
            reticleCenterDot.sprite = circleSprite;
            reticleCenterDot.color = defaultReticleColor;
            RectTransform dotRect = dotGO.GetComponent<RectTransform>();
            dotRect.sizeDelta = new Vector2(5, 5);

            // 4. Crear Pista Guía de Fondo (Track Ring)
            GameObject trackGO = new GameObject("ReticleTrackRing");
            trackGO.transform.SetParent(reticleRoot, false);
            reticleTrackRing = trackGO.AddComponent<Image>();
            reticleTrackRing.sprite = ringSprite;
            reticleTrackRing.color = trackRingColor;
            RectTransform trackRect = trackGO.GetComponent<RectTransform>();
            trackRect.sizeDelta = new Vector2(22, 22);
            reticleTrackRing.gameObject.SetActive(false);

            // 5. Crear Anillo de Progreso Radial Fino (Holo Cyan)
            GameObject ringGO = new GameObject("ReticleProgressRing");
            ringGO.transform.SetParent(reticleRoot, false);
            reticleProgressRing = ringGO.AddComponent<Image>();
            reticleProgressRing.sprite = ringSprite;
            reticleProgressRing.type = Image.Type.Filled;
            reticleProgressRing.fillMethod = Image.FillMethod.Radial360;
            reticleProgressRing.fillOrigin = (int)Image.Origin360.Top;
            reticleProgressRing.fillClockwise = true;
            reticleProgressRing.fillAmount = 0f;
            reticleProgressRing.color = progressFillColor;
            RectTransform ringRect = ringGO.GetComponent<RectTransform>();
            ringRect.sizeDelta = new Vector2(22, 22);

            // 6. Crear Etiqueta TextMeshPro Elegante y Proporcionada con Píldora de Fondo
            _labelContainerGO = new GameObject("ReticleLabelPill");
            _labelContainerGO.transform.SetParent(reticleRoot, false);
            RectTransform pillRect = _labelContainerGO.AddComponent<RectTransform>();
            pillRect.sizeDelta = new Vector2(170, 22);
            pillRect.anchoredPosition = new Vector2(0, -18);

            Image pillBg = _labelContainerGO.AddComponent<Image>();
            pillBg.color = new Color(0.03f, 0.07f, 0.13f, 0.94f);
            Outline pillOutline = _labelContainerGO.AddComponent<Outline>();
            pillOutline.effectColor = new Color(0f, 0.90f, 1.0f, 0.55f);
            pillOutline.effectDistance = new Vector2(1.2f, -1.2f);

            GameObject textGO = new GameObject("LabelText");
            textGO.transform.SetParent(_labelContainerGO.transform, false);
            RectTransform textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            reticleLabelText = textGO.AddComponent<TextMeshProUGUI>();
            reticleLabelText.fontSize = 9.5f;
            reticleLabelText.alignment = TextAlignmentOptions.Center;
            reticleLabelText.color = new Color(0.9f, 0.96f, 1f, 0.95f);
            reticleLabelText.outlineWidth = 0.15f;
            reticleLabelText.outlineColor = new Color(0f, 0f, 0f, 0.8f);

            reticleLabelText.text = string.Empty;
            _labelContainerGO.SetActive(false);

            Debug.Log($"{LogPrefix} Canvas de retícula World Space generado proceduralmente con estética holo-cyan.");
        }

        /// <summary>
        /// Genera en memoria un Sprite circular suave y anti-aliasing sin requerir archivos externos de texturas.
        /// </summary>
        private Sprite GenerateCircleSprite(int size, bool isRing, float innerRatio = 0.86f)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] colors = new Color[size * size];
            float radius = size * 0.5f;
            float innerRadius = isRing ? radius * innerRatio : 0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));

                    if (dist <= radius && dist >= innerRadius)
                    {
                        float alpha = Mathf.Clamp01((radius - dist) * 2.0f);
                        if (isRing)
                        {
                            alpha *= Mathf.Clamp01((dist - innerRadius) * 2.0f);
                        }
                        colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        colors[y * size + x] = Color.clear;
                    }
                }
            }

            texture.SetPixels(colors);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        #endregion
    }
}
