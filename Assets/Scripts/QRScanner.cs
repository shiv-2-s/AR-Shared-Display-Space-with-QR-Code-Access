using Mirror;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using ZXing;

public class QRScanner : MonoBehaviour
{
    public TMP_Text statusText;
    public GameObject scanFrame;
    public ARCameraManager cameraManager;

    private BarcodeReader reader;
    private Texture2D cameraTexture;
    private bool hasScanned;
    private bool clientShown;
    private float nextScanTime;

    void Awake() { reader = new BarcodeReader(); }
    void OnEnable() { cameraManager.frameReceived += OnFrame; }
    void OnDisable() { cameraManager.frameReceived -= OnFrame; }

    void Update()
    {
        bool isClientOnly = NetworkClient.isConnected && !NetworkServer.active;
        if (isClientOnly && !clientShown)
        {
            scanFrame.SetActive(false);
            statusText.text = "Connected to Host";
        }
        clientShown = isClientOnly;
    }

    void OnFrame(ARCameraFrameEventArgs args)
    {
        if (!NetworkServer.active || hasScanned || NetworkClient.localPlayer == null) return;
        if (Time.time < nextScanTime) return;
        nextScanTime = Time.time + 0.25f; // decoding every frame is slow

        if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image)) return;

        using (image)
        {
            var p = new XRCpuImage.ConversionParams(image, TextureFormat.RGBA32, XRCpuImage.Transformation.MirrorY);
            if (cameraTexture == null || cameraTexture.width != image.width || cameraTexture.height != image.height)
                cameraTexture = new Texture2D(image.width, image.height, TextureFormat.RGBA32, false);

            using (var buffer = new NativeArray<byte>(image.GetConvertedDataSize(p), Allocator.Temp))
            {
                image.Convert(p, buffer);
                cameraTexture.LoadRawTextureData(buffer);
                cameraTexture.Apply();
            }
        }

        var result = reader.Decode(cameraTexture.GetPixels32(), cameraTexture.width, cameraTexture.height);
        if (result == null) return;

        QRModelManager models = NetworkClient.localPlayer.GetComponent<QRModelManager>();
        if (models == null || !models.SelectModel(result.Text))
        {
            statusText.text = "No model for QR: " + result.Text;
            return;
        }

        hasScanned = true;
        scanFrame.SetActive(false);
        statusText.text = "Loaded: " + models.selectedModelName + " - tap a plane";
    }

    public void ResetScanner()
    {
        hasScanned = false;
        bool isClientOnly = NetworkClient.isConnected && !NetworkServer.active;
        scanFrame.SetActive(!isClientOnly);
        statusText.text = isClientOnly ? "Connected to Host" : "Scan QR Code";
    }
}
