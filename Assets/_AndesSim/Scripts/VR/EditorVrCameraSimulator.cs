using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AndesSim.VR
{
    /// <summary>
    /// Simulador de cámara VR para pruebas en el Editor de Unity y fallback de giroscopio en Android.
    /// Simulación VR ANDES-SIM (BANCO ANDINO) - Escenario 1: "Oficina de pagos".
    /// Se adjunta al objeto 'Player' o directamente a la 'Main Camera'.
    /// 
    /// Comportamiento:
    /// - En UNITY_EDITOR:
    ///   * Clic derecho o tecla 'Alt' + movimiento del mouse: Rota la cabeza en 360 grados (Pitch y Yaw).
    ///   * Tecla 'Ctrl' + movimiento horizontal del mouse: Inclina el cuello (Roll).
    ///   * Tecla 'M': Alterna rápidamente entre SimMode.Ataque y SimMode.Defensa para pruebas ágiles.
    /// - En UNITY_ANDROID (Build real):
    ///   * Cede el control a Google Cardboard XR cuando el tracking de XR está activo.
    ///   * Activa Input.gyro como fallback si la simulación corre en modo ventana antes de ingresar a VR.
    /// </summary>
    public class EditorVrCameraSimulator : MonoBehaviour
    {
        private const string LogPrefix = "[ANDES-SIM - VR Simulator]";

        [Header("--- Sensibilidad en Editor (Mouse / Alt / Ctrl) ---")]
        [Tooltip("Velocidad de giro horizontal y vertical.")]
        [Range(0.5f, 10f)]
        [SerializeField] private float mouseSensitivity = 2.8f;

        [Tooltip("Sensibilidad para la inclinación del cuello con tecla Ctrl.")]
        [Range(0.5f, 5f)]
        [SerializeField] private float rollSensitivity = 2.0f;

        [Tooltip("Invierte el eje vertical (Pitch).")]
        [SerializeField] private bool invertPitch = false;

        [Header("--- Controles Táctiles Móviles (Android) ---")]
        [Tooltip("Permite girar la cámara 360° deslizando el dedo por la pantalla en Android.")]
        [SerializeField] private bool enableTouchLook = true;

        [Tooltip("Sensibilidad de giro al arrastrar el dedo sobre la pantalla táctil.")]
        [Range(0.4f, 4f)]
        [SerializeField] private float touchLookSensitivity = 1.6f;

        [Header("--- Sensor de Orientación Android (Giroscopio Incremental) ---")]
        [Tooltip("Aplica movimiento suave por giroscopio/actitud del dispositivo sin bloquear el control táctil.")]
        [SerializeField] private bool enableGyroFallback = true;

        // Ángulos de rotación en espacio local
        private float _yaw = 0f;
        private float _pitch = 0f;
        private float _roll = 0f;

        // Estado del control táctil en Android
        private bool _isTouchDragging = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        private bool _hasActiveTouch = false;
        private Vector2 _touchDownPos;
        private Vector2 _lastTouchPos;
        private const float TouchDragThresholdPx = 10f;

        // Estado del giroscopio Android (incremental sin forzar bloqueo de cámara)
        private bool _hasGyroSample = false;
        private Quaternion _prevGyroWorldRot = Quaternion.identity;
#endif
        private bool _gyroInitialized = false;

        public float MouseSensitivity => mouseSensitivity;
        public float RollSensitivity => rollSensitivity;
        public bool EnableTouchLook => enableTouchLook;
        public float TouchLookSensitivity => touchLookSensitivity;
        public bool InvertPitch => invertPitch;
        public bool EnableGyroFallback => enableGyroFallback;
        public bool IsGyroInitialized => _gyroInitialized;
        public bool IsTouchDragging => _isTouchDragging;

        /// <summary>
        /// Restablece los ángulos locales de cámara al teletransportarse a una estación o recentrar vista.
        /// </summary>
        public void ResetViewAngles(float yaw = 0f, float pitch = 0f, float roll = 0f)
        {
            _yaw = NormalizeAngle(yaw);
            _pitch = Mathf.Clamp(NormalizeAngle(pitch), -85f, 85f);
            _roll = Mathf.Clamp(NormalizeAngle(roll), -45f, 45f);
            _isTouchDragging = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            _hasActiveTouch = false;
            _hasGyroSample = false;
#endif
            transform.localRotation = Quaternion.Euler(_pitch, _yaw, _roll);
        }

        private void Start()
        {
            // Inicializar ángulos locales a partir de la orientación actual de la cámara
            Vector3 currentAngles = transform.localEulerAngles;
            _pitch = NormalizeAngle(currentAngles.x);
            _yaw = NormalizeAngle(currentAngles.y);
            _roll = NormalizeAngle(currentAngles.z);

#if UNITY_ANDROID && !UNITY_EDITOR
            InitializeAndroidGyroscope();
#endif
        }

        private void Update()
        {
#if UNITY_EDITOR
            HandleEditorCameraRotation();
            HandleEditorModeSwitchShortcut();
            HandleEditorZoomShortcut();
            HandleEditorInteractShortcut();
#elif UNITY_ANDROID && !UNITY_EDITOR
            HandleAndroidGyroFallback();
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Control de rotación de cabeza para el Editor de Unity (Mouse Right-Click, Alt, Ctrl).
        /// Compatible tanto con el New Input System como con el Input Manager legacy.
        /// </summary>
        private void HandleEditorCameraRotation()
        {
            bool isRotating = IsRightMouseButtonPressed() || IsAltKeyPressed();
            bool isTiltingRoll = IsCtrlKeyPressed();

            if (isRotating)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                Vector2 delta = GetMouseDelta();
                float mouseX = delta.x;
                float mouseY = delta.y;

                if (isTiltingRoll)
                {
                    // Inclinación lateral de la cabeza (Roll)
                    _roll -= mouseX * rollSensitivity;
                    _roll = Mathf.Clamp(_roll, -45f, 45f);
                }
                else
                {
                    // Giro 360 grados (Yaw) e inclinación vertical (Pitch)
                    _yaw += mouseX * mouseSensitivity;

                    float pitchDelta = mouseY * mouseSensitivity * (invertPitch ? 1f : -1f);
                    _pitch = Mathf.Clamp(_pitch - pitchDelta, -85f, 85f);
                }

                transform.localRotation = Quaternion.Euler(_pitch, _yaw, _roll);
            }
            else
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
        }

        private bool IsRightMouseButtonPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { return Input.GetMouseButton(1); } catch { return false; }
#else
            return false;
#endif
        }

        private bool IsAltKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt); } catch { return false; }
#else
            return false;
#endif
        }

        private bool IsCtrlKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); } catch { return false; }
#else
            return false;
#endif
        }

        private Vector2 GetMouseDelta()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                Vector2 d = Mouse.current.delta.ReadValue();
                return new Vector2(d.x * 0.1f, d.y * 0.1f);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")); } catch { return Vector2.zero; }
#else
            return Vector2.zero;
#endif
        }

        /// <summary>
        /// Atajo de desarrollo: Tecla 'M' conmuta entre Modo Ataque y Modo Defensa.
        /// </summary>
        private void HandleEditorModeSwitchShortcut()
        {
            bool mPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) mPressed = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!mPressed)
            {
                try { if (Input.GetKeyDown(KeyCode.M)) mPressed = true; } catch { }
            }
#endif

            if (mPressed)
            {
                if (GameManager.I != null)
                {
                    SimMode nextMode = (GameManager.I.mode == SimMode.Ataque) ? SimMode.Defensa : SimMode.Ataque;
                    GameManager.I.SetMode(nextMode);
                    Debug.Log($"{LogPrefix} <color=#FCE762>Atajo [M] pulsado: Modo conmutado a <b>{nextMode}</b></color>");
                }
                else
                {
                    Debug.LogWarning($"{LogPrefix} No se encontró instancia de GameManager para alternar el modo.");
                }
            }
        }

        private Camera _cachedCam;
        private float _targetFov = 60f;
        private float _normalFov = 60f;
        private bool _isCameraZoomed = false;

        /// <summary>
        /// Atajo [Q]: Aumenta el tamaño / zoom para leer texto pequeño y detallado.
        /// Si hay un panel de inspección abierto, amplía el panel; si no, aplica zoom óptico a la cámara.
        /// </summary>
        private void HandleEditorZoomShortcut()
        {
            bool qPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) qPressed = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!qPressed)
            {
                try { if (Input.GetKeyDown(KeyCode.Q)) qPressed = true; } catch { }
            }
#endif

            if (qPressed)
            {
                // 1. Si el overlay de inspección VR está abierto, delegar a la ampliación del canvas
                if (AndesSim.UI.VrInspectionOverlayManager.I != null && AndesSim.UI.VrInspectionOverlayManager.I.IsOpen)
                {
                    AndesSim.UI.VrInspectionOverlayManager.I.ToggleEnlargeZoom();
                    return;
                }

                // 2. Si no hay overlay, aplicar zoom óptico de cámara para leer monitores físicos en el escritorio
                if (_cachedCam == null)
                {
                    _cachedCam = GetComponent<Camera>();
                    if (_cachedCam == null) _cachedCam = GetComponentInChildren<Camera>();
                    if (_cachedCam != null) _normalFov = _cachedCam.fieldOfView;
                }

                if (_cachedCam != null)
                {
                    _isCameraZoomed = !_isCameraZoomed;
                    _targetFov = _isCameraZoomed ? 28f : _normalFov;
                    Debug.Log($"{LogPrefix} <color=#38BDF8>Atajo [Q] pulsado: Zoom óptico {(_isCameraZoomed ? "ACTIVADO (28° FOV)" : "DESACTIVADO")}</color>");
                }
            }

            if (_cachedCam != null && Mathf.Abs(_cachedCam.fieldOfView - _targetFov) > 0.05f)
            {
                _cachedCam.fieldOfView = Mathf.Lerp(_cachedCam.fieldOfView, _targetFov, Time.deltaTime * 12f);
            }
        }

        /// <summary>
        /// Atajo [E] / [Espacio]: Abre la pantalla grande del monitor frontal o la minimiza si ya está abierta.
        /// </summary>
        private void HandleEditorInteractShortcut()
        {
            bool ePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)) ePressed = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!ePressed)
            {
                try { if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) ePressed = true; } catch { }
            }
#endif

            if (ePressed)
            {
                // Si el panel de inspección VR ya está abierto, cerrarlo / minimizarlo
                if (AndesSim.UI.VrInspectionOverlayManager.I != null && AndesSim.UI.VrInspectionOverlayManager.I.IsOpen)
                {
                    AndesSim.UI.VrInspectionOverlayManager.I.CloseOverlay();
                    return;
                }

                // Si está cerrado, buscar el monitor al que el jugador está mirando y abrirlo
                if (_cachedCam == null)
                {
                    _cachedCam = GetComponent<Camera>();
                    if (_cachedCam == null) _cachedCam = GetComponentInChildren<Camera>();
                }
                if (_cachedCam != null)
                {
                    var monitors = FindObjectsByType<AndesSim.Scenario01.InteractiveMonitorController>(FindObjectsSortMode.None);
                    AndesSim.Scenario01.InteractiveMonitorController bestMon = null;
                    float bestScore = 0.50f;

                    for (int i = 0; i < monitors.Length; i++)
                    {
                        Vector3 toMon = (monitors[i].transform.position - _cachedCam.transform.position).normalized;
                        float dot = Vector3.Dot(_cachedCam.transform.forward, toMon);
                        float dist = Vector3.Distance(_cachedCam.transform.position, monitors[i].transform.position);

                        if (dist < 3.5f && dot > bestScore)
                        {
                            bestScore = dot;
                            bestMon = monitors[i];
                        }
                    }

                    if (bestMon != null)
                    {
                        bestMon.ToggleInspectionModal();
                    }
                }
            }
        }

#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>
        /// Inicializa el sensor de orientación del smartphone de forma no intrusiva.
        /// Compatible con New Input System (AttitudeSensor) y Legacy Input Manager (Input.gyro).
        /// </summary>
        private void InitializeAndroidGyroscope()
        {
            if (!enableGyroFallback) return;

#if ENABLE_INPUT_SYSTEM
            if (AttitudeSensor.current != null)
            {
                InputSystem.EnableDevice(AttitudeSensor.current);
                _gyroInitialized = true;
                Debug.Log($"{LogPrefix} Sensor de orientación (AttitudeSensor - New Input System) inicializado.");
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_gyroInitialized && SystemInfo.supportsGyroscope)
            {
                try
                {
                    Input.gyro.enabled = true;
                    _gyroInitialized = true;
                    Debug.Log($"{LogPrefix} Giroscopio nativo de Android (Legacy Input) inicializado correctamente.");
                }
                catch { }
            }
#endif
        }

        /// <summary>
        /// Gestiona la movilidad completa de la cámara en Android:
        /// 1. Arrastrar un dedo sobre la pantalla gira la vista 360° en horizontal y vertical.
        /// 2. El giroscopio aporta rotación incremental suave sin anular el arrastre táctil.
        /// </summary>
        private void HandleAndroidGyroFallback()
        {
            // Solo ceder la rotación si un visor estéreo XR activo controla la cámara.
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;

            if (enableTouchLook)
            {
                HandleAndroidTouchLook();
            }

            if (!_isTouchDragging)
            {
                HandleAndroidGyroDelta();
            }
            else
            {
                // Al terminar de deslizar el dedo, recalibrar línea base del giroscopio para evitar saltos.
                _hasGyroSample = false;
            }

            transform.localRotation = Quaternion.Euler(_pitch, _yaw, _roll);
        }

        private void HandleAndroidTouchLook()
        {
            if (TryGetPrimaryTouch(out bool pressed, out bool justBegan, out bool justEnded, out Vector2 touchPos))
            {
                if (justBegan)
                {
                    _hasActiveTouch = true;
                    _isTouchDragging = false;
                    _touchDownPos = touchPos;
                    _lastTouchPos = touchPos;
                    return;
                }

                if (_hasActiveTouch && pressed)
                {
                    Vector2 delta = touchPos - _lastTouchPos;
                    _lastTouchPos = touchPos;

                    // Ignorar saltos anómalos de multitouch al cambiar de dedo.
                    if (Mathf.Abs(delta.x) > 280f || Mathf.Abs(delta.y) > 280f)
                    {
                        return;
                    }

                    if (!_isTouchDragging)
                    {
                        if (Vector2.Distance(touchPos, _touchDownPos) >= TouchDragThresholdPx)
                        {
                            _isTouchDragging = true;
                        }
                        else
                        {
                            return;
                        }
                    }

                    float degPerPx = (touchLookSensitivity * 115f) / Mathf.Max(600f, Screen.height);
                    float pitchSign = invertPitch ? 1f : -1f;

                    _yaw = NormalizeAngle(_yaw + delta.x * degPerPx);
                    _pitch = Mathf.Clamp(_pitch + delta.y * degPerPx * pitchSign, -85f, 85f);
                }

                if (justEnded || !pressed)
                {
                    _hasActiveTouch = false;
                    _isTouchDragging = false;
                }
            }
            else
            {
                _hasActiveTouch = false;
                _isTouchDragging = false;
            }
        }

        private static bool TryGetPrimaryTouch(out bool isPressed, out bool justBegan, out bool justEnded, out Vector2 position)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null)
            {
                var primary = Touchscreen.current.primaryTouch;
                var phase = primary.phase.ReadValue();
                isPressed = primary.press.isPressed ||
                            phase == UnityEngine.InputSystem.TouchPhase.Began ||
                            phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                            phase == UnityEngine.InputSystem.TouchPhase.Stationary;
                justBegan = primary.press.wasPressedThisFrame || phase == UnityEngine.InputSystem.TouchPhase.Began;
                justEnded = primary.press.wasReleasedThisFrame ||
                            phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                            phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                position = primary.position.ReadValue();
                return isPressed || justBegan || justEnded;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.touchCount > 0)
                {
                    Touch t = Input.GetTouch(0);
                    isPressed = t.phase == UnityEngine.TouchPhase.Began || t.phase == UnityEngine.TouchPhase.Moved || t.phase == UnityEngine.TouchPhase.Stationary;
                    justBegan = t.phase == UnityEngine.TouchPhase.Began;
                    justEnded = t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled;
                    position = t.position;
                    return true;
                }
            }
            catch { }
#endif
            isPressed = false;
            justBegan = false;
            justEnded = false;
            position = Vector2.zero;
            return false;
        }

        private void HandleAndroidGyroDelta()
        {
            if (!_gyroInitialized || !enableGyroFallback) return;
            if (!TryReadAndroidWorldAttitude(out Quaternion currentWorldRot)) return;

            if (!_hasGyroSample)
            {
                _prevGyroWorldRot = currentWorldRot;
                _hasGyroSample = true;
                return;
            }

            Vector3 prevFwd = _prevGyroWorldRot * Vector3.forward;
            Vector3 currFwd = currentWorldRot * Vector3.forward;
            _prevGyroWorldRot = currentWorldRot;

            // Evitar singularidad cuando el teléfono está totalmente horizontal sobre la mesa.
            Vector3 prevXZ = new Vector3(prevFwd.x, 0f, prevFwd.z);
            Vector3 currXZ = new Vector3(currFwd.x, 0f, currFwd.z);

            float dYaw = 0f;
            if (prevXZ.sqrMagnitude > 0.08f && currXZ.sqrMagnitude > 0.08f)
            {
                dYaw = Vector3.SignedAngle(prevXZ.normalized, currXZ.normalized, Vector3.up);
            }

            float prevPitch = -Mathf.Asin(Mathf.Clamp(prevFwd.y, -1f, 1f)) * Mathf.Rad2Deg;
            float currPitch = -Mathf.Asin(Mathf.Clamp(currFwd.y, -1f, 1f)) * Mathf.Rad2Deg;
            float dPitch = currPitch - prevPitch;

            float totalDelta = Mathf.Abs(dYaw) + Mathf.Abs(dPitch);
            if (totalDelta < 0.05f || totalDelta > 15f) return;

            _yaw = NormalizeAngle(_yaw + dYaw);
            _pitch = Mathf.Clamp(_pitch + dPitch, -85f, 85f);
        }

        private static bool TryReadAndroidWorldAttitude(out Quaternion worldRotation)
        {
            Quaternion raw = Quaternion.identity;
            bool hasSample = false;

#if ENABLE_INPUT_SYSTEM
            if (AttitudeSensor.current != null && AttitudeSensor.current.enabled)
            {
                raw = AttitudeSensor.current.attitude.ReadValue();
                hasSample = true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!hasSample)
            {
                try
                {
                    raw = Input.gyro.attitude;
                    hasSample = true;
                }
                catch { }
            }
#endif
            if (!hasSample)
            {
                worldRotation = Quaternion.identity;
                return false;
            }

            float lenSq = raw.x * raw.x + raw.y * raw.y + raw.z * raw.z + raw.w * raw.w;
            if (lenSq < 0.5f)
            {
                worldRotation = Quaternion.identity;
                return false;
            }

            Quaternion converted = new Quaternion(raw.x, raw.y, -raw.z, -raw.w);
            worldRotation = Quaternion.Euler(90f, 0f, 0f) * converted;
            return true;
        }
#endif

        private float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }
    }
}
