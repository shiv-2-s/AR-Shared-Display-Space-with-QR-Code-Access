using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARObjectInteraction : MonoBehaviour
{
    public enum RotationMode { YAxis, XAxis }

    [Header("References")]
    public UIManager uiManager;
    public Image rotationIcon;
    public Sprite yAxisSprite;
    public Sprite xAxisSprite;
    public RotationMode rotationMode = RotationMode.YAxis;

    private ARRaycastManager raycastManager;
    private GameObject pivotObject;
    private readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private float initialDistance;
    private Vector3 initialScale;
    private bool canDrag;

    void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
    }

    public void ToggleRotationMode()
    {
        rotationMode = rotationMode == RotationMode.YAxis ? RotationMode.XAxis : RotationMode.YAxis;
        Sprite s = rotationMode == RotationMode.YAxis ? yAxisSprite : xAxisSprite;
        if (rotationIcon != null && s != null) rotationIcon.sprite = s;
    }

    void Update()
    {
        if (Input.touchCount == 1) HandleOneFinger(Input.GetTouch(0));
        else if (Input.touchCount == 2 && pivotObject != null) HandleTwoFingers(Input.GetTouch(0), Input.GetTouch(1));
    }

    void HandleOneFinger(Touch touch)
    {
        if (touch.phase == TouchPhase.Began)
        {
            canDrag = !IsOverButton(touch.position);
            if (canDrag && pivotObject == null) TryPlace(touch.position);
        }
        else if (touch.phase == TouchPhase.Moved && canDrag && pivotObject != null)
        {
            if (raycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon))
                pivotObject.transform.position = hits[0].pose.position;
        }
    }

    // Each failure is shown on screen, so you can see why a tap did nothing.
    void TryPlace(Vector2 screenPos)
    {
        if (!NetworkServer.active) { Show(NetworkClient.isConnected ? "Waiting for host to place" : "Press Host or Client first"); return; }
        if (NetworkClient.localPlayer == null) { Show("No network player yet"); return; }

        QRModelManager models = NetworkClient.localPlayer.GetComponent<QRModelManager>();
        QRNetworkSync net = NetworkClient.localPlayer.GetComponent<QRNetworkSync>();
        if (models == null || net == null) { Show("Player prefab is missing scripts"); return; }
        if (models.selectedModel == null) { Show("Scan a QR code first"); return; }
        if (raycastManager == null) { Show("ARRaycastManager missing on XR Origin"); return; }
        if (!raycastManager.Raycast(screenPos, hits, TrackableType.PlaneWithinPolygon)) { Show("Tap on a detected plane"); return; }

        pivotObject = QRNetworkSync.CreatePivot(models.selectedModel, hits[0].pose.position, hits[0].pose.rotation);
        net.SetHostObject(pivotObject, models.selectedModelName);
        if (uiManager != null) uiManager.SetSpawnedObject(pivotObject);
        Show("Placed: " + models.selectedModelName);
    }

    void HandleTwoFingers(Touch a, Touch b)
    {
        canDrag = false;
        if (!NetworkServer.active) return;

        float distance = Vector2.Distance(a.position, b.position);
        if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began)
        {
            initialDistance = distance;
            initialScale = pivotObject.transform.localScale;
            return;
        }

        if (initialDistance > 0)
            pivotObject.transform.localScale = initialScale * Mathf.Clamp(distance / initialDistance, 0.2f, 5f);

        Vector2 delta = a.deltaPosition + b.deltaPosition;
        if (rotationMode == RotationMode.YAxis)
            pivotObject.transform.Rotate(0f, -delta.x * 0.2f, 0f, Space.World);
        else
            pivotObject.transform.Rotate(delta.y * 0.2f, 0f, 0f, Space.World);
    }

    // Only real buttons block a tap (plain texts and panels do not).
    bool IsOverButton(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = screenPos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        foreach (var r in results)
            if (r.gameObject.GetComponentInParent<Selectable>() != null) return true;
        return false;
    }

    void Show(string message)
    {
        Debug.Log(message);
        if (uiManager != null && uiManager.scanner != null && uiManager.scanner.statusText != null)
            uiManager.scanner.statusText.text = message;
    }

    public void ClearObject()
    {
        if (pivotObject != null) Destroy(pivotObject);
        pivotObject = null;
    }
}
