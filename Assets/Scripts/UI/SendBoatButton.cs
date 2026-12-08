using UnityEngine;
using UnityEngine.EventSystems;
using Boat;

/// <summary>
/// Attach this to a UI Button (or any GameObject) and wire its public methods
/// to the Button's OnClick event in the Inspector to send the boat across the river.
/// </summary>
public class SendBoatButton : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Require at least 1 passenger before the boat can leave.")]
    public bool requirePassenger = true;

    [Tooltip("Optional message shown when the boat can't depart.")]
    public UnityEngine.UI.Text errorMessageText;

    private float errorDisplayTime;

    public Boat.Boat boat;

    void Awake()
    {
        if (boat == null)
        {
            boat = Boat.Boat.Instance;
        }
    }

    void Update()
    {
        // Clear timed error message
        if (errorMessageText != null && Time.time > errorDisplayTime)
        {
            errorMessageText.text = string.Empty;
        }
    }

    /// <summary>
    /// Wire this to a Unity UI Button's OnClick event in the Inspector.
    /// </summary>
    public void OnSendBoatClicked()
    {
        if (boat == null)
        {
            Debug.LogError("SendBoatButton: No boat reference assigned.");
            return;
        }

        if (boat.IsMoving)
        {
            ShowError("Boat is already moving.");
            return;
        }

        if (boat.IsBoarding)
        {
            ShowError("Wait for passengers to board.");
            return;
        }

        if (requirePassenger && boat.IsEmpty)
        {
            ShowError("Boat needs at least 1 passenger.");
            return;
        }

        boat.SendBoat();
        ShowError(string.Empty); // clear any previous error
    }

    private void ShowError(string message)
    {
        if (errorMessageText != null)
        {
            errorMessageText.text = message;
            errorDisplayTime = Time.time + 3f; // show for 3 seconds
        }
        Debug.Log(message);
    }
}
