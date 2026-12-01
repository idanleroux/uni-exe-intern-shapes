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

        [Header("Capacity")]
        [Tooltip("Maximum number of shapes the boat can carry.")]
        public int maxCapacity = 2;

        [Header("Spawn Offsets")]
        [Tooltip("Local offset where shapes sit inside the boat.")]
        public Vector3 shapeSpawnOffset = new Vector3(0f, 0.3f, 0f);

        private List<Shape> passengers = new List<Shape>();
        private Vector3 targetPosition;
        private bool isMoving = false;
        private bool isOnLeftBank = true;

        public bool IsMoving => isMoving;
        public List<Shape> Passengers => passengers;

        void Awake()
        {
            Instance = this;
            isOnLeftBank = transform.position.x < 0f;
            targetPosition = transform.position;
        }

        void Update()
        {
            if (isMoving)
            {
                MoveBoat();
            }
        }

        /// <summary>
        /// Called by GameManager / UI button when the player wants to send the boat across.
        /// </summary>
        public void SendBoat()
        {
            if (isMoving) return;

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

                // Children (passengers) follow automatically via parenting
                GameManager.Instance?.OnBoatArrived();
            }
        }

        /// <summary>
        /// Called by a Shape when it arrives at the boat. Parents it to the boat for smooth movement.
        /// </summary>
        public void OnShapeArrived(Shape shape)
        {
            if (!passengers.Contains(shape))
            {
                passengers.Add(shape);
            }

            // Parent to boat so it moves smoothly with the boat (no jumping)
            shape.transform.SetParent(transform);

            // Stagger passengers side-by-side so they don't overlap on the boat
            int index = passengers.Count - 1; // zero-based index of just-added passenger
            float xOffset = (index == 0) ? -0.35f : 0.35f;
            shape.transform.localPosition = new Vector3(xOffset, shapeSpawnOffset.y, 0f);

            shape.isOnBoat = true;

            GameManager.Instance?.UpdateUI();
        }

        /// <summary>
        /// Removes a shape from the boat and unparents it so it can move independently on the bank.
        /// </summary>
        public void RemovePassenger(Shape shape)
        {
            if (passengers.Contains(shape))
            {
                passengers.Remove(shape);
            }

            // Unparent so the shape stays in world space when the boat moves away
            shape.transform.SetParent(null);
        }

        public int EmptySeats => maxCapacity - passengers.Count;
        public bool IsFull => passengers.Count >= maxCapacity;
        public bool IsEmpty => passengers.Count == 0;
        public bool IsOnLeftBank => isOnLeftBank;
        public int PassengerCount => passengers.Count;
    }
}
