using Mirror;
using UnityEngine;

public class QRModelManager : NetworkBehaviour
{
    public GameObject model1;
    public GameObject model2;
    public GameObject selectedModel;
    public string selectedModelName;

    // Called on the host. Returns false if the QR text is unknown or a prefab slot is empty.
    public bool SelectModel(string qrText)
    {
        string name = qrText.Trim();
        GameObject prefab = name == "Student_Model_1" ? model1
                          : name == "Student_Model_2" ? model2 : null;
        if (prefab == null) return false;

        selectedModel = prefab;
        selectedModelName = name;
        return true;
    }

    public void ResetTracking()
    {
        selectedModel = null;
        selectedModelName = "";
    }
}
