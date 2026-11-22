using System;
using System.Collections.Generic;
using UnityEngine;
using AndesSim.Environment;
using AndesSim.Scenario01;
using AndesSim.VR;

namespace AndesSim.UI
{
    /// <summary>
    /// Helper centralizado y apilable (stack) para ocultar temporalmente monitores 3D,
    /// mobiliario en el corredor visual y paneles en segundo plano mientras cualquier vista modal VR está abierta.
    /// Evita superposiciones visuales y clics accidentales sobre objetos detrás del panel activo.
    /// </summary>
    public static class VrSceneObstructionHelper
    {
        private struct ModalScope
        {
            public Transform OwnerRoot;
            public Transform CameraTransform;
            public Vector3 PanelPosition;
            public Vector3 Forward;
        }

        private static readonly List<ModalScope> ScopeStack = new List<ModalScope>();
        private static readonly List<Renderer> SuppressedRenderers = new List<Renderer>();
        private static readonly List<Canvas> SuppressedCanvases = new List<Canvas>();
        private static readonly List<Collider> SuppressedColliders = new List<Collider>();
        private static readonly List<Collider2D> SuppressedColliders2D = new List<Collider2D>();
        private static readonly List<Light> SuppressedLights = new List<Light>();
        private static readonly HashSet<int> SuppressedIds = new HashSet<int>();

        private static readonly string[] DeskPropKeywords =
        {
            "monitor", "screen", "pantalla", "desk", "escritorio", "chair", "silla",
            "keyboard", "teclado", "mouse", "phone", "telefono", "postit", "token",
            "lever", "palanca", "cajon", "drawer", "consola", "partition", "mampara",
            "cubicle", "lamp", "mug", "cup", "pc_", "cpu", "book", "paper", "plant", "table"
        };

        /// <summary>
        /// Registra o actualiza un panel modal activo en la cima de la pila visual y oculta lo que quede detrás.
        /// </summary>
        public static void PushScope(Transform ownerRoot, Transform cameraTransform, Vector3 panelPosition, Vector3 forward)
        {
            if (ownerRoot == null) return;

            for (int i = ScopeStack.Count - 1; i >= 0; i--)
            {
                if (ScopeStack[i].OwnerRoot == ownerRoot)
                {
                    ScopeStack.RemoveAt(i);
                }
            }

            ScopeStack.Add(new ModalScope
            {
                OwnerRoot = ownerRoot,
                CameraTransform = cameraTransform,
                PanelPosition = panelPosition,
                Forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward
            });

            ApplyTopScope();
        }

        /// <summary>
        /// Actualiza el corredor de supresión del propietario actual (por ejemplo, tras hacer zoom).
        /// </summary>
        public static void RefreshCorridor(Transform ownerRoot, Transform cameraTransform, Vector3 panelPosition, Vector3 forward)
        {
            if (ownerRoot == null) return;
            for (int i = 0; i < ScopeStack.Count; i++)
            {
                if (ScopeStack[i].OwnerRoot == ownerRoot)
                {
                    ScopeStack[i] = new ModalScope
                    {
                        OwnerRoot = ownerRoot,
                        CameraTransform = cameraTransform,
                        PanelPosition = panelPosition,
                        Forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward
                    };
                    break;
                }
            }

            if (ScopeStack.Count > 0 && ScopeStack[ScopeStack.Count - 1].OwnerRoot == ownerRoot)
            {
                ModalScope top = ScopeStack[ScopeStack.Count - 1];
                SuppressNearbyInCorridor(top);
            }
        }

        /// <summary>
        /// Libera la supresión del panel indicado; si otro modal sigue debajo en la pila, restaura solo su vista limpia.
        /// </summary>
        public static void PopScope(Transform ownerRoot)
        {
            if (ownerRoot == null) return;

            bool removed = false;
            for (int i = ScopeStack.Count - 1; i >= 0; i--)
            {
                if (ScopeStack[i].OwnerRoot == ownerRoot || ScopeStack[i].OwnerRoot == null)
                {
                    ScopeStack.RemoveAt(i);
                    removed = true;
                }
            }

            if (!removed && ScopeStack.Count == 0) return;

            if (ScopeStack.Count > 0)
            {
                ApplyTopScope();
            }
            else
            {
                RestoreAllSuppressed();
            }
        }

        /// <summary>
        /// Restaura todo de inmediato (por ejemplo, al reiniciar escena).
        /// </summary>
        public static void ClearAllScopes()
        {
            ScopeStack.Clear();
            RestoreAllSuppressed();
        }

        private static void ApplyTopScope()
        {
            RestoreAllSuppressed();
            if (ScopeStack.Count == 0) return;

            ModalScope top = ScopeStack[ScopeStack.Count - 1];
            if (top.OwnerRoot == null)
            {
                ScopeStack.RemoveAt(ScopeStack.Count - 1);
                if (ScopeStack.Count > 0) ApplyTopScope();
                return;
            }

            InfectionSpreadVisualizer.I?.SetVisualsSuppressedForInspection(true);

            SuppressAllRootsOfType<InteractiveMonitorController>(top);
            SuppressAllRootsOfType<PhysicalDefenseSwitchLever>(top);
            SuppressAllRootsOfType<AccessLogTerminal>(top);
            SuppressAllRootsOfType<DefenseControl>(top);
            SuppressAllRootsOfType<EvidenceItem>(top);
            SuppressAllRootsOfType<PhishingSignalHotspot>(top);
            SuppressAllRootsOfType<HolographicDataBeacon>(top);
            SuppressAllRootsOfType<PostItCredenciales>(top);
            SuppressAllRootsOfType<TokenMfaBoveda>(top);
            SuppressAllRootsOfType<TelefonoAnexoSoc>(top);
            SuppressAllRootsOfType<CredencialesDeskDrawer>(top);
            SuppressAllRootsOfType<DefenseTerminalController>(top);
            SuppressAllRootsOfType<TeleportPoint>(top);
            SuppressAllRootsOfType<SuspectBoardVR>(top);
            SuppressAllRootsOfType<VrStartMenuController>(top);
            SuppressAllRootsOfType<EndScenarioPanelUI>(top);
            SuppressAllRootsOfType<CreditsAndEthicsModalUI>(top);

            if (VrInspectionOverlayManager.I != null)
            {
                Canvas[] overlayCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < overlayCanvases.Length; i++)
                {
                    Canvas c = overlayCanvases[i];
                    if (c != null && VrInspectionOverlayManager.I.IsOverlayTransform(c.transform))
                    {
                        SuppressHierarchyComponents(c.gameObject, top);
                    }
                }
            }

            SuppressNearbyInCorridor(top);
        }

        private static void SuppressAllRootsOfType<T>(ModalScope top) where T : Component
        {
            T[] items = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null)
                {
                    SuppressHierarchyComponents(items[i].gameObject, top);
                }
            }
        }

        private static void SuppressNearbyInCorridor(ModalScope top)
        {
            Transform cam = top.CameraTransform != null
                ? top.CameraTransform
                : (Camera.main != null ? Camera.main.transform : null);
            if (cam == null) return;

            Vector3 camPos = cam.position;
            Vector3 panelCenter = top.PanelPosition;
            Vector3 forward = top.Forward;
            Vector3 corridorEnd = panelCenter + (forward * 1.45f);

            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || ShouldSkipTransform(r.transform, top)) continue;
                if (IsBoundsObstructingModal(r.bounds, r.transform, camPos, panelCenter, forward, corridorEnd))
                {
                    SuppressComponent(r, SuppressedRenderers, c => c.enabled, (c, v) => c.enabled = v, top);
                }
            }

            Collider[] colliders = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider col = colliders[i];
                if (col == null || !col.enabled || ShouldSkipTransform(col.transform, top)) continue;
                if (IsBoundsObstructingModal(col.bounds, col.transform, camPos, panelCenter, forward, corridorEnd))
                {
                    SuppressComponent(col, SuppressedColliders, c => c.enabled, (c, v) => c.enabled = v, top);
                }
            }
        }

        private static void SuppressHierarchyComponents(GameObject root, ModalScope top)
        {
            if (root == null || ShouldSkipTransform(root.transform, top)) return;

            SuppressComponentsInChildren(root, SuppressedRenderers, c => c.enabled, (c, v) => c.enabled = v, top);
            SuppressComponentsInChildren(root, SuppressedCanvases, c => c.enabled, (c, v) => c.enabled = v, top);
            SuppressComponentsInChildren(root, SuppressedColliders, c => c.enabled, (c, v) => c.enabled = v, top);
            SuppressComponentsInChildren(root, SuppressedColliders2D, c => c.enabled, (c, v) => c.enabled = v, top);
            SuppressComponentsInChildren(root, SuppressedLights, c => c.enabled, (c, v) => c.enabled = v, top);
        }

        private static void SuppressComponentsInChildren<T>(
            GameObject root,
            List<T> restoreList,
            Func<T, bool> isEnabled,
            Action<T, bool> setEnabled,
            ModalScope top) where T : Component
        {
            if (root == null) return;
            T[] items = root.GetComponentsInChildren<T>(false);
            for (int i = 0; i < items.Length; i++)
            {
                SuppressComponent(items[i], restoreList, isEnabled, setEnabled, top);
            }
        }

        private static void SuppressComponent<T>(
            T component,
            List<T> restoreList,
            Func<T, bool> isEnabled,
            Action<T, bool> setEnabled,
            ModalScope top) where T : Component
        {
            if (component == null || !isEnabled(component) || ShouldSkipTransform(component.transform, top))
            {
                return;
            }

            if (!SuppressedIds.Add(component.GetInstanceID()))
            {
                return;
            }

            setEnabled(component, false);
            restoreList.Add(component);
        }

        private static void RestoreAllSuppressed()
        {
            InfectionSpreadVisualizer.I?.SetVisualsSuppressedForInspection(false);

            RestoreList(SuppressedRenderers, (c, v) => c.enabled = v);
            RestoreList(SuppressedCanvases, (c, v) => c.enabled = v);
            RestoreList(SuppressedColliders, (c, v) => c.enabled = v);
            RestoreList(SuppressedColliders2D, (c, v) => c.enabled = v);
            RestoreList(SuppressedLights, (c, v) => c.enabled = v);

            SuppressedIds.Clear();
        }

        private static void RestoreList<T>(List<T> restoreList, Action<T, bool> setEnabled) where T : Component
        {
            for (int i = 0; i < restoreList.Count; i++)
            {
                T item = restoreList[i];
                if (item != null)
                {
                    setEnabled(item, true);
                }
            }
            restoreList.Clear();
        }

        private static bool ShouldSkipTransform(Transform t, ModalScope top)
        {
            if (t == null) return true;
            if (top.OwnerRoot != null && (t == top.OwnerRoot || t.IsChildOf(top.OwnerRoot))) return true;
            if (PlayerTeleportController.I != null && (t == PlayerTeleportController.I.transform || t.IsChildOf(PlayerTeleportController.I.transform))) return true;
            if (top.CameraTransform != null && (t == top.CameraTransform || t.IsChildOf(top.CameraTransform))) return true;
            if (t.GetComponentInParent<CardboardReticleAdapter>() != null) return true;

            string n = t.name;
            return n.IndexOf("CardboardReticle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("PlayerBlinkFader", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsBoundsObstructingModal(
            Bounds bounds,
            Transform objTransform,
            Vector3 camPos,
            Vector3 panelCenter,
            Vector3 forward,
            Vector3 corridorEnd)
        {
            bool isFloorOrCeilingLike = (bounds.max.y < 0.25f || bounds.min.y > 2.35f) && bounds.size.x > 2.5f && bounds.size.z > 2.5f;
            if (isFloorOrCeilingLike) return false;

            Vector3 closestToPanel = bounds.ClosestPoint(panelCenter);
            if (bounds.Contains(panelCenter) || Vector3.Distance(closestToPanel, panelCenter) <= 0.52f)
            {
                return true;
            }

            bool isNamedProp = IsWorkstationOrFurniturePropName(objTransform);
            if (bounds.size.magnitude > 7.5f || (bounds.size.magnitude > 4.2f && !isNamedProp))
            {
                return false;
            }

            if (Vector3.Distance(closestToPanel, panelCenter) <= 0.88f) return true;

            if (isNamedProp)
            {
                Vector3 toProp = bounds.center - camPos;
                float distToCam = toProp.magnitude;
                if (distToCam <= 2.35f && distToCam > 0.01f && Vector3.Dot(forward, toProp / distToCam) > 0.12f)
                {
                    return true;
                }
            }

            Vector3 seg = corridorEnd - camPos;
            float segLenSq = seg.sqrMagnitude;
            if (segLenSq <= 0.0001f) return false;

            Vector3 closestToCam = bounds.ClosestPoint(camPos);
            float tCam = Mathf.Clamp01(Vector3.Dot(closestToCam - camPos, seg) / segLenSq);
            if (Vector3.Distance(closestToCam, camPos + seg * tCam) <= 0.85f) return true;

            float tPanel = Mathf.Clamp01(Vector3.Dot(closestToPanel - camPos, seg) / segLenSq);
            return Vector3.Distance(closestToPanel, camPos + seg * tPanel) <= 0.85f;
        }

        private static bool IsWorkstationOrFurniturePropName(Transform t)
        {
            Transform cur = t;
            for (int depth = 0; depth < 3 && cur != null; depth++)
            {
                string n = cur.name;
                for (int k = 0; k < DeskPropKeywords.Length; k++)
                {
                    if (n.IndexOf(DeskPropKeywords[k], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
                cur = cur.parent;
            }
            return false;
        }
    }
}
