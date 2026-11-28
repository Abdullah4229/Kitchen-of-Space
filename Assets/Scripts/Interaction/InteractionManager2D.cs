using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SpaceKitchen.Interaction
{
    /// <summary>
    /// Handles 2D multi-touch and mouse interaction using Unity Input System.
    /// Uses invariant slot-indexed touch tracking on mobile so drags never drop or lock up on Android.
    /// </summary>
    [DisallowMultipleComponent]
    public class InteractionManager2D : MonoBehaviour
    {
        [Header("Camera & Detection")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private LayerMask interactableLayer = ~0;
        [SerializeField] private float touchGrabRadius = 0.85f;

        [Header("Throw Mechanics")]
        [Tooltip("Multiplier applied to the fling release velocity.")]
        [SerializeField] private float throwForceMultiplier = 1.1f;

        [Tooltip("Maximum allowed throw velocity.")]
        [SerializeField] private float maxThrowSpeed = 9f;

        [Tooltip("Number of recent pointer samples used to calculate average throw velocity.")]
        [SerializeField] private int velocitySampleCount = 4;

        private class DragSession
        {
            public int SlotId;
            public DraggableItem2D Item;
            public Vector2 PreviousWorldPos;
            public readonly Queue<Vector2> RecentVelocities = new Queue<Vector2>();
        }

        private readonly Dictionary<int, DragSession> activeSessions = new Dictionary<int, DragSession>();
        private const int MouseSlotId = -999;
        private float lastTableTapTime = -999f;

        // Pointer slots that started on top of a UI element; they are ignored until released.
        private readonly HashSet<int> uiBlockedSlots = new HashSet<int>();
        private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>(8);
        private PointerEventData uiPointerData;
        private readonly List<int> releaseBuffer = new List<int>(4);

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            // Main Menu / Settings overlay is open: drop every active drag and ignore world input.
            if (Managers.GameManager2D.IsGamePaused)
            {
                ReleaseAllSessions();
                return;
            }

            bool anyTouchActive = false;

            if (Touchscreen.current != null)
            {
                anyTouchActive = ProcessTouchesBySlot();
            }

            if (!Application.isMobilePlatform && !anyTouchActive && Mouse.current != null)
            {
                ProcessMouse();
            }
        }

        private bool ProcessTouchesBySlot()
        {
            var touches = Touchscreen.current.touches;
            int count = touches.Count;
            bool anyPressed = false;

            for (int slotIndex = 0; slotIndex < count; slotIndex++)
            {
                var touch = touches[slotIndex];
                bool isPressed = touch.press.isPressed;

                if (isPressed)
                {
                    anyPressed = true;
                    Vector2 screenPos = touch.position.ReadValue();

                    if (uiBlockedSlots.Contains(slotIndex)) continue;

                    Vector2 worldPos = ScreenToWorld(screenPos);

                    if (!activeSessions.ContainsKey(slotIndex))
                    {
                        if (IsScreenPointOverUI(screenPos))
                        {
                            uiBlockedSlots.Add(slotIndex);
                            continue;
                        }
                        TryStartDrag(slotIndex, worldPos);
                    }
                    else
                    {
                        UpdateDrag(slotIndex, worldPos);
                    }
                }
                else
                {
                    uiBlockedSlots.Remove(slotIndex);
                    if (activeSessions.ContainsKey(slotIndex))
                    {
                        EndDrag(slotIndex);
                    }
                }
            }

            return anyPressed;
        }

        private void ProcessMouse()
        {
            var mouse = Mouse.current;
            Vector2 screenPos = mouse.position.ReadValue();
            Vector2 worldPos = ScreenToWorld(screenPos);

            if (mouse.leftButton.isPressed)
            {
                if (uiBlockedSlots.Contains(MouseSlotId)) return;

                if (!activeSessions.ContainsKey(MouseSlotId))
                {
                    if (IsScreenPointOverUI(screenPos))
                    {
                        uiBlockedSlots.Add(MouseSlotId);
                        return;
                    }
                    TryStartDrag(MouseSlotId, worldPos);
                }
                else
                {
                    UpdateDrag(MouseSlotId, worldPos);
                }
            }
            else
            {
                uiBlockedSlots.Remove(MouseSlotId);
                if (activeSessions.ContainsKey(MouseSlotId))
                {
                    EndDrag(MouseSlotId);
                }
            }
        }

        /// <summary>
        /// Returns true when a screen point hits a raycast-target UI element (HUD buttons, menu panels).
        /// Reuses cached buffers, so it is allocation free after the first call.
        /// </summary>
        private bool IsScreenPointOverUI(Vector2 screenPos)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            if (uiPointerData == null)
            {
                uiPointerData = new PointerEventData(eventSystem);
            }

            uiPointerData.position = screenPos;
            uiRaycastResults.Clear();
            eventSystem.RaycastAll(uiPointerData, uiRaycastResults);
            return uiRaycastResults.Count > 0;
        }

        /// <summary>
        /// Gently releases every held item (zero throw velocity), used when the game gets paused.
        /// </summary>
        private void ReleaseAllSessions()
        {
            if (activeSessions.Count == 0) return;

            releaseBuffer.Clear();
            foreach (var kvp in activeSessions)
            {
                releaseBuffer.Add(kvp.Key);
            }

            for (int i = 0; i < releaseBuffer.Count; i++)
            {
                if (activeSessions.TryGetValue(releaseBuffer[i], out var session))
                {
                    activeSessions.Remove(releaseBuffer[i]);
                    if (session.Item != null && session.Item.gameObject.activeInHierarchy)
                    {
                        session.Item.OnGrabEnded(Vector2.zero);
                    }
                }
            }
        }

        private Vector2 ScreenToWorld(Vector2 screenPos)
        {
            Vector3 world3D = targetCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -targetCamera.transform.position.z));
            return new Vector2(world3D.x, world3D.y);
        }

        private bool IsItemHeldByActiveSession(DraggableItem2D item)
        {
            foreach (var kvp in activeSessions)
            {
                if (kvp.Value.Item == item) return true;
            }
            return false;
        }

        private void TryStartDrag(int slotId, Vector2 worldPos)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, touchGrabRadius, interactableLayer);
            DraggableItem2D bestItem = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].TryGetComponent<DraggableItem2D>(out var candidate))
                {
                    if (!candidate.gameObject.activeInHierarchy) continue;
                    if (IsItemHeldByActiveSession(candidate)) continue;

                    float dist = Vector2.Distance(worldPos, candidate.transform.position);
                    int order = 0;
                    if (candidate.TryGetComponent<SpriteRenderer>(out var sr))
                    {
                        order = sr.sortingOrder;
                    }

                    float score = dist - order * 0.01f;
                    if (bestItem == null || score < bestScore)
                    {
                        bestItem = candidate;
                        bestScore = score;
                    }
                }
            }

            if (bestItem != null)
            {
                var session = new DragSession
                {
                    SlotId = slotId,
                    Item = bestItem,
                    PreviousWorldPos = worldPos
                };

                activeSessions[slotId] = session;
                bestItem.OnGrabStarted();
                bestItem.UpdateDragPosition(worldPos);
            }
            else if (Time.time - lastTableTapTime >= 0.35f)
            {
                // 1. Check if player tapped the broken Robot Waiter in the Service Room to pay 150 Gold and repair it
                bool handledTap = false;
                if (Entities.WaiterController2D.Instance != null && Entities.WaiterController2D.Instance.IsBroken)
                {
                    var waiter = Entities.WaiterController2D.Instance;
                    bool hitWaiter = Vector2.Distance(worldPos, waiter.transform.position) <= 1.35f;
                    if (!hitWaiter)
                    {
                        for (int i = 0; i < hits.Length; i++)
                        {
                            if (hits[i] != null && hits[i].GetComponentInParent<Entities.WaiterController2D>() != null)
                            {
                                hitWaiter = true;
                                break;
                            }
                        }
                    }

                    if (hitWaiter)
                    {
                        lastTableTapTime = Time.time;
                        waiter.TryRepairWithCreditsFromTap();
                        handledTap = true;
                    }
                }

                // 2. Check if player tapped a Table Decor buy badge
                for (int i = 0; !handledTap && i < hits.Length; i++)
                {
                    if (hits[i] != null && hits[i].gameObject.name == "TableDecorBuySign")
                    {
                        var parentCustomer = hits[i].GetComponentInParent<Entities.Customer2D>();
                        if (parentCustomer != null && parentCustomer.IsTableUnlocked && !parentCustomer.IsDecorPurchased)
                        {
                            lastTableTapTime = Time.time;
                            parentCustomer.TryPurchaseTableDecor();
                            handledTap = true;
                            break;
                        }
                    }
                }

                // 2. Check if player tapped the Interplanetary Portal at Table 4's spot in the Service Room
                if (!handledTap)
                {
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (hits[i] != null && hits[i].TryGetComponent<Stations.PlanetPortalStation2D>(out var portal))
                        {
                            lastTableTapTime = Time.time;
                            portal.HandlePortalTapped();
                            handledTap = true;
                            break;
                        }
                    }
                }

                // 3. Check if player tapped a locked CookingPotStation2D (Menemen 200 CR / Stew 600 CR)
                if (!handledTap)
                {
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (hits[i] != null && hits[i].TryGetComponent<Stations.CookingPotStation2D>(out var pot))
                        {
                            if (!pot.IsStationUnlocked)
                            {
                                lastTableTapTime = Time.time;
                                pot.TryUnlockStation();
                                handledTap = true;
                                break;
                            }
                        }
                    }
                }

                // 3. Check if player tapped on a locked customer table or a customer waiting to order in the Service Room
                if (!handledTap)
                {
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (hits[i] != null && hits[i].TryGetComponent<Entities.Customer2D>(out var customer))
                        {
                            if (!customer.IsTableUnlocked)
                            {
                                lastTableTapTime = Time.time;
                                customer.TryUnlockTable();
                                break;
                            }
                            else if (customer.IsWaitingToOrder)
                            {
                                lastTableTapTime = Time.time;
                                customer.TryTakeOrder(false);
                                break;
                            }
                        }
                    }
                }
            }
        }

        private void UpdateDrag(int slotId, Vector2 worldPos)
        {
            if (!activeSessions.TryGetValue(slotId, out var session)) return;
            if (session.Item == null || !session.Item.gameObject.activeInHierarchy)
            {
                activeSessions.Remove(slotId);
                return;
            }

            if (Time.deltaTime > 0f)
            {
                Vector2 velocity = (worldPos - session.PreviousWorldPos) / Time.deltaTime;
                session.RecentVelocities.Enqueue(velocity);

                while (session.RecentVelocities.Count > velocitySampleCount)
                {
                    session.RecentVelocities.Dequeue();
                }
            }

            session.PreviousWorldPos = worldPos;
            session.Item.UpdateDragPosition(worldPos);
        }

        private void EndDrag(int slotId)
        {
            if (!activeSessions.TryGetValue(slotId, out var session)) return;
            activeSessions.Remove(slotId);

            if (session.Item == null || !session.Item.gameObject.activeInHierarchy)
            {
                return;
            }

            Vector2 averageVelocity = Vector2.zero;
            if (session.RecentVelocities.Count > 0)
            {
                foreach (Vector2 vel in session.RecentVelocities)
                {
                    averageVelocity += vel;
                }
                averageVelocity /= session.RecentVelocities.Count;
            }

            Vector2 throwVelocity = Vector2.ClampMagnitude(averageVelocity * throwForceMultiplier, maxThrowSpeed);
            session.Item.OnGrabEnded(throwVelocity);
        }
    }
}
