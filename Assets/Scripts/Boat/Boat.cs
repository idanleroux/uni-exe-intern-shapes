using System.Collections.Generic;
using UnityEngine;
using Shapes;

namespace Boat
{
    /// <summary>
    /// Controls the boat: holds up to 2 shapes, moves between left and right banks.
    /// Ships are parented to the boat while on board so they move smoothly without jumping.
    /// </summary>
    public class Boat : MonoBehaviour
    {
        public static Boat Instance { get; private set; }

        [Header("Bank Positions")]
        [Tooltip("World position of the boat on the left bank.")]
        public Vector3 leftBankPosition = new Vector3(-5f, -1.5f, 0f);
        [Tooltip("World position of the boat on the right bank.")]
        public Vector3 rightBankPosition = new Vector3(5f, -1.5f, 0f);

        [Header("Movement")]
        [Tooltip("Speed at which the boat travels between banks (units per second). Tune this.")]
        public float moveSpeed = 4f;
        [Tooltip("Speed at which remaining passengers move into their new boat positions.")]
        public float passengerRepositionSpeed = 3f;

        [Header("Capacity")]
        [Tooltip("Maximum number of shapes the boat can carry.")]
        public int maxCapacity = 2;

        [Header("Spawn Offsets")]
        [Tooltip("Local offset where shapes sit inside the boat.")]
        public Vector3 shapeSpawnOffset = new Vector3(0f, 0.5f, 0f);

        private List<Shape> passengers = new List<Shape>();
        private List<Shape> boardingPassengers = new List<Shape>();
        private Dictionary<Shape, int> passengerSlots = new Dictionary<Shape, int>();
        private Vector3 targetPosition;
        private bool isMoving = false;
        private bool isOnLeftBank = true;
        private bool isUnloading = false;

        [Header("Animation")]
        [Tooltip("Frames displayed while the boat is docked.")]
        public Sprite[] idleFrames;
        [Tooltip("Frames displayed while the boat is travelling.")]
        public Sprite[] movingFrames;
        [Tooltip("Boat animation speed in frames per second.")]
        public float animationFps = 6f;

        private SpriteRenderer spriteRenderer;
        private int currentAnimationFrame;
        private float animationTimer;
        private bool previousMovingState;

        public bool IsMoving => isMoving;
        public bool IsUnloading => isUnloading;
        public bool IsBoarding => boardingPassengers.Count > 0;
        public List<Shape> Passengers => passengers;

        void Awake()
        {
            Instance = this;
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            previousMovingState = isMoving;
            isOnLeftBank = transform.position.x < 0f;
            targetPosition = transform.position;
            ApplyCurrentAnimationFrame();
        }

        void Update()
        {
            if (isMoving)
            {
                MoveBoat();
            }

            MovePassengersToSlots();
            UpdateAnimation();
        }

        private void UpdateAnimation()
        {
            if (spriteRenderer == null) return;

            Sprite[] frames = isMoving ? movingFrames : idleFrames;
            if (frames == null || frames.Length == 0) return;

            if (previousMovingState != isMoving)
            {
                previousMovingState = isMoving;
                currentAnimationFrame = 0;
                animationTimer = 0f;
                ApplyCurrentAnimationFrame();
                return;
            }

            if (animationFps <= 0f) return;

            float frameDuration = 1f / animationFps;
            animationTimer += Time.deltaTime;
            if (animationTimer < frameDuration) return;

            animationTimer %= frameDuration;
            currentAnimationFrame = (currentAnimationFrame + 1) % frames.Length;
            ApplyCurrentAnimationFrame();
        }

        private void ApplyCurrentAnimationFrame()
        {
            if (spriteRenderer == null) return;

            Sprite[] frames = isMoving ? movingFrames : idleFrames;
            if (frames != null && frames.Length > 0)
            {
                spriteRenderer.sprite = frames[currentAnimationFrame % frames.Length];
            }
        }

        /// <summary>
        /// Called by GameManager / UI button when the player wants to send the boat across.
        /// </summary>
        public void SendBoat()
        {
            if (isMoving || IsBoarding) return;
            if (GameManager.Instance != null && !GameManager.Instance.CanBoatDepart()) return;

            isUnloading = false;
            isOnLeftBank = !isOnLeftBank;
            targetPosition = isOnLeftBank ? leftBankPosition : rightBankPosition;
            isMoving = true;
        }

        private void MoveBoat()
        {
            float step = moveSpeed * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, step);

            if (Vector3.Distance(transform.position, targetPosition) < 0.05f)
            {
                isMoving = false;
                transform.position = targetPosition;
                isUnloading = passengers.Count > 0;

                // Children (passengers) follow automatically via parenting
                GameManager.Instance?.OnBoatArrived();
            }
        }

        /// <summary>
        /// Called by a Shape when it arrives at the boat. Parents it to the boat for smooth movement.
        /// </summary>
        public void OnShapeArrived(Shape shape)
        {
            boardingPassengers.Remove(shape);
            if (!passengers.Contains(shape))
            {
                passengers.Add(shape);
            }

            // Parent to boat so it moves smoothly with the boat (no jumping)
            shape.transform.SetParent(transform, true);

            shape.isOnBoat = true;

            GameManager.Instance?.UpdateUI();
        }

        public bool TryReserveSeat(Shape shape, out Vector3 boardingPosition)
        {
            boardingPosition = Vector3.zero;
            if (shape == null || isMoving || IsFull || passengerSlots.ContainsKey(shape))
            {
                return false;
            }

            int slot = passengerSlots.Count;
            passengerSlots.Add(shape, slot);
            boardingPassengers.Add(shape);
            boardingPosition = transform.TransformPoint(GetPassengerLocalPosition(slot));
            return true;
        }

        /// <summary>
        /// Removes a shape from the boat and unparents it so it can move independently on the bank.
        /// </summary>
        public void RemovePassenger(Shape shape)
        {
            bool removed = passengers.Remove(shape);
            removed |= boardingPassengers.Remove(shape);
            if (removed)
            {
                passengerSlots.Remove(shape);
                ReassignPassengerSlots();
                if (passengers.Count == 0 && boardingPassengers.Count == 0)
                {
                    isUnloading = false;
                }
            }

            // Unparent so the shape stays in world space when the boat moves away
            shape.transform.SetParent(null);
        }

        private void ReassignPassengerSlots()
        {
            var assignedShapes = new List<Shape>(passengers);
            assignedShapes.AddRange(boardingPassengers);
            assignedShapes.Sort((a, b) => passengerSlots[a].CompareTo(passengerSlots[b]));

            for (int i = 0; i < assignedShapes.Count; i++)
            {
                Shape assignedShape = assignedShapes[i];
                passengerSlots[assignedShape] = i;
                if (boardingPassengers.Contains(assignedShape))
                {
                    assignedShape.MoveToBoat(transform.TransformPoint(GetPassengerLocalPosition(i)));
                }
            }
        }

        private void MovePassengersToSlots()
        {
            if (passengerRepositionSpeed <= 0f) return;

            foreach (var passenger in passengers)
            {
                if (!passengerSlots.TryGetValue(passenger, out int slot)) continue;

                Vector3 targetPosition = GetPassengerLocalPosition(slot);
                passenger.transform.localPosition = Vector3.MoveTowards(
                    passenger.transform.localPosition,
                    targetPosition,
                    passengerRepositionSpeed * Time.deltaTime);
            }
        }

        private Vector3 GetPassengerLocalPosition(int slot)
        {
            float xOffset = slot == 0 ? -0.6f : 0.6f;
            return new Vector3(shapeSpawnOffset.x + xOffset, shapeSpawnOffset.y, shapeSpawnOffset.z);
        }

        public int EmptySeats => maxCapacity - passengerSlots.Count;
        public bool IsFull => passengerSlots.Count >= maxCapacity;
        public bool IsEmpty => passengerSlots.Count == 0;
        public bool IsOnLeftBank => isOnLeftBank;
        public int PassengerCount => passengers.Count;
    }
}
