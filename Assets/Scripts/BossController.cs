using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Jefe en Quest: camara y manos desde XR (OpenXR) sin depender
/// del XR Interaction Toolkit. Ataque: gatillo de cualquier mando
/// o golpe rapido de la mano hacia abajo cerca del suelo.
/// En el Editor sin XR: raton para mirar, WASD para moverse,
/// Espacio para aplastar (para probar la logica sin gafas).
/// </summary>
public class BossController : MonoBehaviour
{
    public Vector3 HeadPos { get; private set; } = new Vector3(0, 1.7f, -4);
    public Vector3 HandLPos { get; private set; } = new Vector3(-0.4f, 1.2f, -3.6f);
    public Vector3 HandRPos { get; private set; } = new Vector3(0.4f, 1.2f, -3.6f);
    public bool TriggerPressed { get; private set; }

    private GameManager _game;
    private Transform _rig, _camera, _handL, _handR;
    private Vector3 _prevHandL, _prevHandR;
    private float _editorYaw;
    private readonly List<InputDevice> _devices = new List<InputDevice>();

    public void Init(GameManager game)
    {
        _game = game;

        _rig = new GameObject("JefeRig").transform;
        _rig.position = new Vector3(0f, 0f, -4f);

        var camGo = new GameObject("JefeCamara");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        camGo.AddComponent<AudioListener>();
        _camera = camGo.transform;
        _camera.SetParent(_rig, false);
        _camera.localPosition = new Vector3(0f, 1.7f, 0f);

        _handL = MakeHand("ManoIzqLocal", new Color(0.85f, 0.2f, 0.2f));
        _handR = MakeHand("ManoDerLocal", new Color(0.85f, 0.2f, 0.2f));
        _prevHandL = HandLPos;
        _prevHandR = HandRPos;
    }

    private Transform MakeHand(string name, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.localScale = Vector3.one * 0.28f;
        go.GetComponent<Renderer>().material.color = color;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(_rig, false);
        return go.transform;
    }

    private void Update()
    {
        TriggerPressed = false;
        if (XRSettings.isDeviceActive) UpdateXr();
        else UpdateEditorFallback();
        DetectSmash();
    }

    private void UpdateXr()
    {
        // Cabeza
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (head.TryGetFeatureValue(CommonUsages.devicePosition, out var hp))
            _camera.localPosition = hp;
        if (head.TryGetFeatureValue(CommonUsages.deviceRotation, out var hr))
            _camera.localRotation = hr;

        HandLPos = UpdateHand(XRNode.LeftHand, _handL, HandLPos);
        HandRPos = UpdateHand(XRNode.RightHand, _handR, HandRPos);
        HeadPos = _camera.position;
    }

    private Vector3 UpdateHand(XRNode node, Transform hand, Vector3 fallback)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.TryGetFeatureValue(CommonUsages.devicePosition, out var pos))
            hand.localPosition = pos;
        if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rot))
            hand.localRotation = rot;
        if (device.TryGetFeatureValue(CommonUsages.triggerButton, out bool t)
            && t)
        {
            TriggerPressed = true;
            _game.BossSmash(hand.position);
        }
        return hand.position;
    }

    private void UpdateEditorFallback()
    {
        _editorYaw += Input.GetAxis("Mouse X") * 2.5f;
        Vector3 move = new Vector3(Input.GetAxis("Horizontal"), 0f,
            Input.GetAxis("Vertical"));
        _rig.position += Quaternion.Euler(0f, _editorYaw, 0f) * move *
                         (3f * Time.deltaTime);
        _rig.position = new Vector3(
            Mathf.Clamp(_rig.position.x, -GameManager.ArenaHalf,
                GameManager.ArenaHalf),
            0f,
            Mathf.Clamp(_rig.position.z, -GameManager.ArenaHalf,
                GameManager.ArenaHalf));
        _camera.localRotation = Quaternion.Euler(0f, _editorYaw, 0f);
        _handL.localPosition = new Vector3(-0.4f, 1.1f, 0.5f);
        _handR.localPosition = new Vector3(0.4f, 1.1f, 0.5f);
        HeadPos = _camera.position;
        HandLPos = _handL.position;
        HandRPos = _handR.position;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TriggerPressed = true;
            _game.BossSmash(HandRPos);
        }
    }

    private void DetectSmash()
    {
        if (!XRSettings.isDeviceActive) return;
        CheckHandSmash(HandLPos, ref _prevHandL);
        CheckHandSmash(HandRPos, ref _prevHandR);
    }

    private void CheckHandSmash(Vector3 pos, ref Vector3 prev)
    {
        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        float vy = (pos.y - prev.y) / dt;
        // Golpe hacia abajo rapido y mano baja = aplaston.
        if (vy < -2.2f && pos.y < 1.1f)
            _game.BossSmash(pos);
        prev = pos;
    }
}
