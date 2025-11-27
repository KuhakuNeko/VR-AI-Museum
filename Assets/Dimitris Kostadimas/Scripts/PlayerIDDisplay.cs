using UnityEngine;
using TMPro;
using System.IO;

public class PlayerIDDisplay : MonoBehaviour
{
    public string relativeFolder = "Dimitris Kostadimas/Logs";
    public string fileName = "PlayerID.txt";
    public TMP_Text TextMeshObject;
    public string UIText = "Last Visitors ID:";

    void Start()
    {
        string filePath = Path.Combine(Application.dataPath, relativeFolder, fileName);

        if (File.Exists(filePath))
        {
            string idText = File.ReadAllText(filePath);
            TextMeshObject.text = $"{UIText} {idText}";
        }
        else
        {
            TextMeshObject.text = $"{UIText} (not found)";
        }
    }

    void Update()
    {

    }
}
