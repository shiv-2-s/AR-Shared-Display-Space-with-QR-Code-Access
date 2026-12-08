using Mirror;
using UnityEngine;

public struct Placement
{
    public bool active;
    public string model;
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 scale;
}

public class QRNetworkSync : NetworkBehaviour
{
    // A SyncVar (not an RPC) so that phones joining late also receive the model.
    [SyncVar(hook = nameof(OnPlacementChanged))]
    private Placement placement;

    private GameObject hostObject;
    private GameObject clientObject;
    private string clientModel;

    public static GameObject CreatePivot(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        GameObject pivot = new GameObject("Pivot");
        pivot.transform.SetPositionAndRotation(position, rotation);

        GameObject model = Instantiate(prefab, pivot.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

            // centre horizontally and rest the bottom on the plane
            model.transform.position += new Vector3(
                position.x - b.center.x, position.y - b.min.y, position.z - b.center.z);
        }
        return pivot;
    }

    public void SetHostObject(GameObject pivot, string modelName)
    {
        hostObject = pivot;
        Publish(modelName);
    }

    public void ClearHostObject()
    {
        hostObject = null;
        if (isServer) placement = default;
    }

    void Update()
    {
        if (isServer && hostObject != null) Publish(placement.model);
    }

    void Publish(string modelName)
    {
        if (!isServer) return;
        Transform t = hostObject.transform;
        placement = new Placement
        {
            active = true, model = modelName,
            position = t.position, rotation = t.rotation, scale = t.localScale
        };
    }

    void OnPlacementChanged(Placement oldValue, Placement value)
    {
        if (isServer) return; // the host already has its own object

        if (!value.active || value.model != clientModel) DestroyClientObject();
        if (!value.active) return;

        if (clientObject == null)
        {
            GameObject prefab = Resources.Load<GameObject>(value.model);
            if (prefab == null) { Debug.LogError("Model not found in Resources: " + value.model); return; }
            clientObject = CreatePivot(prefab, value.position, value.rotation);
            clientModel = value.model;
        }

        clientObject.transform.SetPositionAndRotation(value.position, value.rotation);
        clientObject.transform.localScale = value.scale;
    }

    void DestroyClientObject()
    {
        if (clientObject != null) Destroy(clientObject);
        clientObject = null;
        clientModel = null;
    }

    public override void OnStopClient()
    {
        DestroyClientObject();
    }
}
