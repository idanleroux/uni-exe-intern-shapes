using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Shapes;

/// <summary>
/// Orchestrates the Cannibals & Missionaries game.
/// Shapes are assigned to individual landing spots on each bank so they never pile up.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References")]
    [Tooltip("The boat in the scene.")]
    public Boat.Boat boat;

    [Header("Win Condition")]
    [Tooltip("Total cannibals that must reach the right bank.")]
    public int totalCannibals = 3;
    [Tooltip("Total missionaries that must reach the right bank.")]
    public int totalMissionaries = 3;

    [Header("Landing Spots")]
    [Tooltip("Empty GameObjects placed inland on the LEFT bank where shapes land/start.")]
    public Transform[] leftBankSpots;
    [Tooltip("Empty GameObjects placed inland on the RIGHT bank where shapes land/start.")]
    public Transform[] rightBankSpots;

    [Header("Character Animation")]
    public Sprite[] cannibalAnimationFrames;
    public Sprite[] missionaryAnimationFrames;
    public float animationFps = 6f;

    [Header("State")]
    [Tooltip("Whether the game is currently active.")]
    public bool isGameActive = true;

    private List<Shape> allShapes = new List<Shape>();
    private Shape selectedShape;

    // Tracks which spots are taken and which shape owns which spot
    private Dictionary<Transform, bool> leftSpotOccupied = new();
    private Dictionary<Transform, bool> rightSpotOccupied = new();
    private Dictionary<Shape, Transform> shapeSpot = new();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (boat == null)
        {
            boat = FindObjectOfType<Boat.Boat>();
        }
    }

    void Start()
    {
        allShapes = FindObjectsByType<Shape>().ToList();

        // Initialize all spots as unoccupied
        foreach (var spot in leftBankSpots)
            if (spot != null) leftSpotOccupied[spot] = false;
        foreach (var spot in rightBankSpots)
            if (spot != null) rightSpotOccupied[spot] = false;

        // Place each shape at its starting spot based on which bank it's on
        foreach (var shape in allShapes)
        {
            PlaceShapeAtStartingSpot(shape);
        }

        UpdateUI();
    }

    void Update()
    {
        if (!isGameActive) return;
    }

    public void SelectShape(Shape shape)
    {
        if (!isGameActive) return;
        if (boat.IsMoving) return;

        if (selectedShape == shape)
        {
            Deselect();
            return;
        }

        Deselect();
        selectedShape = shape;
        shape.SetSelected(true);

        if (boat.EmptySeats > 0 && boat.IsOnLeftBank == shape.isOnLeftBank)
        {
            LoadShapeOntoBoat(shape);
        }
    }

    private void LoadShapeOntoBoat(Shape shape)
    {
        if (!boat.TryReserveSeat(shape, out Vector3 boardingPosition))
        {
            Deselect();
            return;
        }

        Deselect();

        // Free up this shape's landing spot so another shape can use it later
        FreeShapeSpot(shape);

        shape.MoveToBoat(boardingPosition);
    }

    public void Deselect()
    {
        if (selectedShape != null)
        {
            selectedShape.SetSelected(false);
            selectedShape = null;
        }
    }

    /// <summary>
    /// Disembarks a shape from the boat back to its current bank before launch.
    /// </summary>
    public void DisembarkShape(Shape shape)
    {
        if (!shape.isOnBoat) return;

        bool leftBank = boat.IsOnLeftBank;
        boat.RemovePassenger(shape); // unparents from boat

        Transform spot = FindFreeSpot(leftBank);
        Vector3 spotPos = spot != null ? spot.position
            : boat.transform.position + (leftBank ? new Vector3(-1.2f, 0f, 0f) : new Vector3(1.2f, 0f, 0f));

        shape.MoveToBank(spotPos, leftBank);

        if (spot != null)
        {
            shapeSpot[shape] = spot;
            if (leftBank) leftSpotOccupied[spot] = true;
            else rightSpotOccupied[spot] = true;
        }

        UpdateUI();
        if (boat.IsEmpty)
        {
            CheckWinLose();
        }
    }

    public void OnBoatArrived()
    {
        UpdateUI();
        CheckWinLose(includeDockedPassengers: true);
    }

    public bool CanBoatDepart()
    {
        if (!isGameActive) return false;

        CheckWinLose();
        return isGameActive;
    }

    /// <summary>
    /// Frees a shape's landing spot when it boards the boat.
    /// </summary>
    private void FreeShapeSpot(Shape shape)
    {
        if (!shapeSpot.TryGetValue(shape, out Transform spot)) return;

        if (shape.isOnLeftBank && leftSpotOccupied.ContainsKey(spot))
            leftSpotOccupied[spot] = false;
        else if (!shape.isOnLeftBank && rightSpotOccupied.ContainsKey(spot))
            rightSpotOccupied[spot] = false;

        shapeSpot.Remove(shape);
    }

    /// <summary>
    /// Returns the first unoccupied spot on the given bank, or null if full.
    /// </summary>
    private Transform FindFreeSpot(bool leftBank)
    {
        var spots = leftBank ? leftBankSpots : rightBankSpots;
        var occupied = leftBank ? leftSpotOccupied : rightSpotOccupied;

        foreach (var spot in spots)
        {
            if (spot != null && occupied.ContainsKey(spot) && !occupied[spot])
                return spot;
        }
        return null;
    }

    /// <summary>
    /// Places a shape at its starting landing spot on the correct bank.
    /// </summary>
    private void PlaceShapeAtStartingSpot(Shape shape)
    {
        Transform spot = FindFreeSpot(shape.isOnLeftBank);
        if (spot != null)
        {
            shape.transform.SetParent(null);
            shape.transform.position = spot.position;
            shape.isOnBoat = false;
            shapeSpot[shape] = spot;

            if (shape.isOnLeftBank) leftSpotOccupied[spot] = true;
            else rightSpotOccupied[spot] = true;
        }
    }

    private void CheckWinLose(bool includeDockedPassengers = false)
    {
        int leftCannibals = 0, leftMissionaries = 0;
        int rightCannibals = 0, rightMissionaries = 0;
        bool countDockedPassengers = includeDockedPassengers && boat.IsUnloading && !boat.IsMoving;

        foreach (var shape in allShapes)
        {
            bool passengerAtDock = shape.isOnBoat && countDockedPassengers;
            if (shape.isOnBoat && !passengerAtDock) continue;

            bool leftBank = passengerAtDock ? boat.IsOnLeftBank : shape.isOnLeftBank;
            if (leftBank)
            {
                if (shape.isCannibal) leftCannibals++;
                else leftMissionaries++;
            }
            else
            {
                if (shape.isCannibal) rightCannibals++;
                else rightMissionaries++;
            }
        }

        // LOSE: cannibals outnumber missionaries on a bank (if any missionaries present)
        if ((leftMissionaries > 0 && leftCannibals > leftMissionaries) ||
            (rightMissionaries > 0 && rightCannibals > rightMissionaries))
        {
            TriggerLevelFail();
            return;
        }

        // WIN: everyone on left bank and boat is empty
        if (leftCannibals == totalCannibals &&
            leftMissionaries == totalMissionaries &&
            boat.IsEmpty)
        {
            TriggerLevelWin();
        }
    }

    public void TriggerLevelFail()
    {
        isGameActive = false;
        Debug.Log("LEVEL FAIL: Cannibals outnumbered missionaries on a bank!");
        UpdateUI();
        LevelUI.Instance?.ShowGameOver(false);
    }

    public void TriggerLevelWin()
    {
        isGameActive = false;
        Debug.Log("LEVEL WIN: Everyone crossed safely!");
        UpdateUI();
        LevelUI.Instance?.ShowGameOver(true);
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void UpdateUI()
    {
        LevelUI.Instance?.Refresh();
    }

    // Exposed counts for UI / debugging
    public int LeftCannibals => allShapes.Count(s => s.isOnLeftBank && s.isCannibal && !s.isOnBoat);
    public int LeftMissionaries => allShapes.Count(s => s.isOnLeftBank && !s.isCannibal && !s.isOnBoat);
    public int RightCannibals => allShapes.Count(s => !s.isOnLeftBank && s.isCannibal && !s.isOnBoat);
    public int RightMissionaries => allShapes.Count(s => !s.isOnLeftBank && !s.isCannibal && !s.isOnBoat);
    public int OnBoat => allShapes.Count(s => s.isOnBoat);
}
