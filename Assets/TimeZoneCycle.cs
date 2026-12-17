using UnityEngine;
using UnityEngine.Rendering;

public class TimeZoneCycle : MonoBehaviour
{
    public Rigidbody player;
    public Light sun;
    public Camera view;
    int phase;
    bool inside;
    void Start() => Apply();
    void OnTriggerEnter(Collider other)
    {
        if (inside || other.attachedRigidbody != player) return;
        inside = true;
        phase = (phase + 1) % 3;
        Apply();
    }
    void OnTriggerExit(Collider other)
    {
        if (other.attachedRigidbody == player) inside = false;
    }
    void Apply()
    {
        view.clearFlags = CameraClearFlags.SolidColor;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.reflectionIntensity = phase == 2 ? .1f : .6f;
        switch (phase)
        {
            case 0:
                Set(new Color(.45f,.77f,1), Color.white, 1.2f, 55, new Color(.65f,.7f,.8f));
                break;
            case 1:
                Set(new Color(1,.4f,.23f), new Color(1,.48f,.19f), 1.6f, 17, new Color(.55f,.34f,.45f));
                break;
            default:
                Set(new Color(.025f,.045f,.14f), new Color(.36f,.51f,1), .55f, 38, new Color(.19f,.24f,.43f));
                break;
        }
    }
    void Set(Color sky, Color lightColor, float power, float angle, Color ambient)
    {
        view.backgroundColor = sky;
        sun.color = lightColor;
        sun.intensity = power;
        sun.transform.rotation = Quaternion.Euler(angle,-35,0);
        RenderSettings.ambientLight = ambient;
    }
}
