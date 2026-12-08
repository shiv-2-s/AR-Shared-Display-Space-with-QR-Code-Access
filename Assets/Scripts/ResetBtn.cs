using Mirror;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class UIManager : MonoBehaviour
{
    public ARSession arSession;
    public GameObject scanFrame;
    public QRScanner scanner;
    public ARObjectInteraction interaction;

    public void SetSpawnedObject(GameObject obj)
    {
        if (scanFrame != null) scanFrame.SetActive(false);
    }

    public void ResetScene()
    {
        if (interaction != null) interaction.ClearObject();

        // use the live network player, not the prefab asset
        if (NetworkClient.localPlayer != null)
        {
            QRModelManager models = NetworkClient.localPlayer.GetComponent<QRModelManager>();
            QRNetworkSync net = NetworkClient.localPlayer.GetComponent<QRNetworkSync>();
            if (models != null) models.ResetTracking();
            if (net != null) net.ClearHostObject();
        }

        if (scanner != null) scanner.ResetScanner();
    }
}
