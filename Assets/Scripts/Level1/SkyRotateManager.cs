using UnityEngine;

public class SkyRotateManager : MonoBehaviour
{
    public float skyRotationSpeed;

    // Update is called once per frame
    void Update()
    {
        RenderSettings.skybox.SetFloat("_Rotation", Time.time * skyRotationSpeed);
    }
}
