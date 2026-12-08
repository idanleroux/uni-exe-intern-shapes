using UnityEngine;

namespace Shapes
{
    /// <summary>
    /// Represents a single shape (cannibal or missionary) that can be clicked,
    /// selected, and moved to the boat.
    /// </summary>
    public class Shape : MonoBehaviour
    {
        [Header("Type")]
        [Tooltip("True = cannibal (scary/red), False = missionary (friend/blue)")]
        public bool isCannibal = false;

        [Header("Movement")]
        [Tooltip("Speed at which the shape moves toward the boat (units per second). Tune this.")]
        public float moveSpeed = 4.5f;

        [Header("State")]
        [Tooltip("Whether this shape is currently selected by the player.")]
        public bool isSelected = false;
        [Tooltip("Whether this shape is currently on the boat.")]
        public bool isOnBoat = false;
        [Tooltip("Whether this shape is on the left bank (true) or right bank (false).")]
        public bool isOnLeftBank = true;

        private Vector3 targetPosition;
        private bool movingToBoat = false;
        private bool arrivingAtBoat = false;
        private int currentAnimationFrame;
        private float animationTimer;

        private SpriteRenderer spriteRenderer;
        private Color originalColor;
        private Color selectedColor = Color.yellow;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }

            // Determine bank by X position (left side of screen = left bank)
            isOnLeftBank = transform.position.x < 0f;
        }

        void Start()
        {
            ApplyAnimationFrame();
        }

        void Update()
        {
            UpdateAnimation();

            if (movingToBoat)
            {
                MoveTowardTarget();
            }
        }

        private void UpdateAnimation()
        {
            if (spriteRenderer == null || GameManager.Instance == null || GameManager.Instance.animationFps <= 0f) return;

            Sprite[] frames = isCannibal
                ? GameManager.Instance.cannibalAnimationFrames
                : GameManager.Instance.missionaryAnimationFrames;
            if (frames == null || frames.Length == 0) return;

            float frameDuration = 1f / GameManager.Instance.animationFps;
            animationTimer += Time.deltaTime;
            if (animationTimer < frameDuration) return;

            animationTimer %= frameDuration;
            currentAnimationFrame = (currentAnimationFrame + 1) % frames.Length;
            ApplyAnimationFrame();
        }

        private void ApplyAnimationFrame()
        {
            if (spriteRenderer == null || GameManager.Instance == null) return;

            Sprite[] frames = isCannibal
                ? GameManager.Instance.cannibalAnimationFrames
                : GameManager.Instance.missionaryAnimationFrames;
            if (frames != null && frames.Length > 0)
            {
                spriteRenderer.sprite = frames[currentAnimationFrame % frames.Length];
            }
        }

        void OnMouseDown()
        {
            // Can't click while traveling to the boat
            if (movingToBoat) return;

            if (isOnBoat)
            {
                // Disembark back to the bank before the boat launches
                if (!Boat.Boat.Instance.IsMoving)
                {
                    GameManager.Instance?.DisembarkShape(this);
                }
                return;
            }

            GameManager.Instance?.SelectShape(this);
        }

        /// <summary>
        /// Called by GameManager when this shape is selected/deselected.
        /// </summary>
        public void SetSelected(bool selected)
        {
            isSelected = selected;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = selected ? selectedColor : originalColor;
            }
        }

        /// <summary>
        /// Called by GameManager/Boat to move this shape to the boat.
        /// </summary>
        public void MoveToBoat(Vector3 boatPosition)
        {
            targetPosition = boatPosition;
            movingToBoat = true;
            arrivingAtBoat = true;
            isOnBoat = false; // will be set true once arrived
        }

        private void MoveTowardTarget()
        {
            float step = moveSpeed * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, step);

            if (Vector3.Distance(transform.position, targetPosition) < 0.05f)
            {
                transform.position = targetPosition;
                movingToBoat = false;
                isSelected = false;
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = originalColor;
                }

                if (arrivingAtBoat)
                {
                    isOnBoat = true;
                    // Notify the boat that a shape has arrived
                    Boat.Boat.Instance?.OnShapeArrived(this);
                }
            }
        }

        /// <summary>
        /// Move the shape from the boat to a bank position.
        /// </summary>
        public void MoveToBank(Vector3 bankPosition, bool leftBank)
        {
            targetPosition = bankPosition;
            isOnLeftBank = leftBank;
            isOnBoat = false;
            movingToBoat = true;
            arrivingAtBoat = false;
        }
    }
}
