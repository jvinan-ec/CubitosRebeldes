using UnityEngine;

/// <summary>
/// Heroe en movil: joystick tactil en la mitad izquierda,
/// arrastrar en la mitad derecha para mirar, boton DISPARO
/// abajo a la derecha. En el Editor: WASD + raton + clic.
/// El disparo es un rayo desde el centro de la camara; si toca
/// al jefe, avisa al anfitrion (Quest), que resta la vida.
/// </summary>
public class HeroController : MonoBehaviour
{
    public Vector3 Position => _body != null ? _body.position : Vector3.zero;
    public float Yaw => _yaw;

    private GameManager _game;
    private Transform _body, _camera;
    private float _yaw = 180f, _pitch;
    private Vector2 _joyOrigin, _joyValue;
    private int _joyTouchId = -1, _lookTouchId = -1;
    private Vector2 _lookLast;
    private LineRenderer _tracer;
    private float _tracerUntil;

    public void Init(GameManager game)
    {
        _game = game;
        _body = new GameObject("Heroe").transform;
        _body.position = new Vector3(0f, 0f, 5f);

        var camGo = new GameObject("HeroeCamara");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        camGo.AddComponent<AudioListener>();
        _camera = camGo.transform;
        _camera.SetParent(_body, false);
        _camera.localPosition = new Vector3(0f, 1.6f, 0f);

        var tracerGo = new GameObject("Disparo");
        _tracer = tracerGo.AddComponent<LineRenderer>();
        _tracer.positionCount = 2;
        _tracer.startWidth = 0.03f;
        _tracer.endWidth = 0.01f;
        _tracer.material = new Material(Shader.Find("Sprites/Default"));
        _tracer.startColor = Color.yellow;
        _tracer.endColor = Color.yellow;
        _tracer.enabled = false;
    }

    private void Update()
    {
        Vector2 moveInput = Vector2.zero;

        if (Input.touchCount > 0) moveInput = UpdateTouch();
        else moveInput = UpdateEditor();

        Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
        Vector3 move = (forward * moveInput.y + right * moveInput.x) *
                       (4f * Time.deltaTime);
        _body.position = new Vector3(
            Mathf.Clamp(_body.position.x + move.x,
                -GameManager.ArenaHalf, GameManager.ArenaHalf),
            0f,
            Mathf.Clamp(_body.position.z + move.z,
                -GameManager.ArenaHalf, GameManager.ArenaHalf));
        _camera.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);

        if (_tracer.enabled && Time.time > _tracerUntil)
            _tracer.enabled = false;
    }

    private Vector2 UpdateTouch()
    {
        foreach (Touch t in Input.touches)
        {
            bool leftHalf = t.position.x < Screen.width * 0.5f;
            bool fireZone = t.position.x > Screen.width * 0.72f &&
                            t.position.y < Screen.height * 0.35f;
            switch (t.phase)
            {
                case TouchPhase.Began:
                    if (fireZone) Shoot();
                    else if (leftHalf && _joyTouchId < 0)
                    {
                        _joyTouchId = t.fingerId;
                        _joyOrigin = t.position;
                        _joyValue = Vector2.zero;
                    }
                    else if (_lookTouchId < 0)
                    {
                        _lookTouchId = t.fingerId;
                        _lookLast = t.position;
                    }
                    break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (t.fingerId == _joyTouchId)
                    {
                        Vector2 delta = (t.position - _joyOrigin) /
                                        (Screen.height * 0.18f);
                        _joyValue = Vector2.ClampMagnitude(delta, 1f);
                    }
                    else if (t.fingerId == _lookTouchId)
                    {
                        Vector2 d = t.position - _lookLast;
                        _lookLast = t.position;
                        _yaw += d.x * 0.25f;
                        _pitch = Mathf.Clamp(_pitch - d.y * 0.25f,
                            -60f, 60f);
                    }
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (t.fingerId == _joyTouchId)
                    {
                        _joyTouchId = -1;
                        _joyValue = Vector2.zero;
                    }
                    if (t.fingerId == _lookTouchId) _lookTouchId = -1;
                    break;
            }
        }
        return _joyValue;
    }

    private Vector2 UpdateEditor()
    {
        _yaw += Input.GetAxis("Mouse X") * 2.5f;
        _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 2.5f,
            -60f, 60f);
        if (Input.GetMouseButtonDown(0)) Shoot();
        return new Vector2(Input.GetAxis("Horizontal"),
            Input.GetAxis("Vertical"));
    }

    private void Shoot()
    {
        Ray ray = new Ray(_camera.position, _camera.forward);
        Vector3 end = ray.origin + ray.direction * 30f;
        if (Physics.Raycast(ray, out RaycastHit hit, 30f))
        {
            end = hit.point;
            if (hit.transform.root.name == "JefeAvatar")
                _game.HeroShotBoss();
        }
        _tracer.SetPosition(0, ray.origin + ray.direction * 0.5f +
                               Vector3.down * 0.15f);
        _tracer.SetPosition(1, end);
        _tracer.enabled = true;
        _tracerUntil = Time.time + 0.08f;
    }

    /// <summary>Anillo de choque donde el jefe aplasto (aviso visual).</summary>
    public void ShowSmash(Vector3 pos)
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Aplaston";
        ring.transform.position = new Vector3(pos.x, 0.06f, pos.z);
        ring.transform.localScale = new Vector3(
            GameManager.SmashRadius * 2f, 0.06f,
            GameManager.SmashRadius * 2f);
        ring.GetComponent<Renderer>().material.color =
            new Color(1f, 0.45f, 0.1f);
        Destroy(ring.GetComponent<Collider>());
        Destroy(ring, 0.45f);
    }

    private void OnGUI()
    {
        // Boton de disparo visible y mira central (solo heroe).
        GUI.Button(new Rect(Screen.width * 0.78f, Screen.height * 0.68f,
            Screen.width * 0.18f, Screen.height * 0.22f), "DISPARO");
        GUI.Label(new Rect(Screen.width / 2f - 10f,
            Screen.height / 2f - 10f, 20f, 20f), "+");
        if (_joyTouchId >= 0)
            GUI.Label(new Rect(_joyOrigin.x - 30f,
                Screen.height - _joyOrigin.y - 15f, 60f, 30f), "(  o  )");
    }
}
