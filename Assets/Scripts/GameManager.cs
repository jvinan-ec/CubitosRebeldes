using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Prototipo «movil contra el jefe VR» (1 Quest + 1 movil, misma WiFi).
///
/// Rol segun compilacion:
///   - APK de Quest  -> simbolo JEFE_QUEST  (jefe, anfitrion LAN)
///   - APK de movil  -> simbolo JEFE_MOVIL  (heroe, cliente LAN)
///   - En el Editor sin simbolo: botones para elegir rol y probar
///     con dos instancias (o una instancia + un dispositivo).
///
/// El jefe es la autoridad: lleva las vidas y decide el fin.
/// Todo el escenario se crea por codigo para que la escena sea
/// un solo objeto vacio con este script (Bootstrap).
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum Role { None, Boss, Hero }
    public enum Phase { Waiting, Playing, Finished }

    public const float BossMaxHp = 300f;
    public const float HeroMaxHp = 100f;
    public const float ShotDamage = 10f;
    public const float SmashDamage = 20f;
    public const float SmashRadius = 4f;
    public const float ArenaHalf = 9f;

    public Role MyRole { get; private set; } = Role.None;
    public Phase CurrentPhase { get; private set; } = Phase.Waiting;
    public float BossHp { get; private set; } = BossMaxHp;
    public float HeroHp { get; private set; } = HeroMaxHp;
    public string Winner { get; private set; } = "";

    private LanLink _link;
    private BossController _boss;
    private HeroController _hero;
    private GameObject _bossAvatar;   // lo que ve el heroe
    private GameObject _heroAvatar;   // lo que ve el jefe
    private Transform _bossBody, _bossHead, _bossHandL, _bossHandR;
    private TextMesh _banner;
    private float _nextStateSync;
    private float _nextPosSync;
    private float _smashCooldownUntil;
    private float _shotCooldownUntil;

    private void Start()
    {
        BuildArena();
        _link = gameObject.AddComponent<LanLink>();
        _link.OnMessage += HandleMessage;

#if JEFE_QUEST
        ChooseRole(Role.Boss);
#elif JEFE_MOVIL
        ChooseRole(Role.Hero);
#else
        if (XRSettings.isDeviceActive) ChooseRole(Role.Boss);
        // Sin simbolo y sin XR (Editor): se elige con los botones.
#endif
    }

    public void ChooseRole(Role role)
    {
        if (MyRole != Role.None) return;
        MyRole = role;
        if (role == Role.Boss)
        {
            _boss = gameObject.AddComponent<BossController>();
            _boss.Init(this);
            _heroAvatar = MakeCapsule("HeroeAvatar", new Vector3(0, 0.9f, 5),
                0.35f, 1.8f, new Color(0.2f, 0.6f, 1f));
            _link.StartHost();
        }
        else
        {
            _hero = gameObject.AddComponent<HeroController>();
            _hero.Init(this);
            BuildBossAvatar();
            _link.StartClient();
        }
    }

    // ---------- Escenario (todo por codigo, sin prefabs) ----------

    private void BuildArena()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Suelo";
        ground.transform.localScale = new Vector3(2f, 1f, 2f); // 20x20 m
        ground.GetComponent<Renderer>().material.color =
            new Color(0.16f, 0.18f, 0.22f);

        // Muros bajos para ver los limites de la arena.
        for (int i = 0; i < 4; i++)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Muro" + i;
            float d = ArenaHalf + 0.5f;
            wall.transform.position = i switch
            {
                0 => new Vector3(0, 0.5f, d),
                1 => new Vector3(0, 0.5f, -d),
                2 => new Vector3(d, 0.5f, 0),
                _ => new Vector3(-d, 0.5f, 0),
            };
            wall.transform.localScale = i < 2
                ? new Vector3(20f, 1f, 0.5f)
                : new Vector3(0.5f, 1f, 20f);
            wall.GetComponent<Renderer>().material.color =
                new Color(0.85f, 0.3f, 0.25f);
        }

        var lightGo = new GameObject("Sol");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.45f);

        var bannerGo = new GameObject("Banner");
        bannerGo.transform.position = new Vector3(0, 5.2f, ArenaHalf);
        bannerGo.transform.rotation = Quaternion.Euler(0, 180f, 0);
        _banner = bannerGo.AddComponent<TextMesh>();
        _banner.anchor = TextAnchor.MiddleCenter;
        _banner.alignment = TextAlignment.Center;
        _banner.characterSize = 0.22f;
        _banner.fontSize = 64;
        _banner.color = Color.white;
        _banner.text = "JEFE VR";
    }

    private void BuildBossAvatar()
    {
        _bossAvatar = new GameObject("JefeAvatar");
        var red = new Color(0.85f, 0.2f, 0.2f);
        _bossBody = MakeCapsule("Cuerpo", new Vector3(0, 1.7f, 0),
            0.85f, 3.4f, red).transform;
        _bossBody.SetParent(_bossAvatar.transform, false);
        _bossHead = MakeSphere("Cabeza", new Vector3(0, 3.7f, 0), 0.55f,
            new Color(0.95f, 0.75f, 0.6f)).transform;
        _bossHead.SetParent(_bossAvatar.transform, false);
        _bossHandL = MakeSphere("ManoIzq", new Vector3(-1.2f, 1.6f, 0),
            0.42f, red).transform;
        _bossHandL.SetParent(_bossAvatar.transform, false);
        _bossHandR = MakeSphere("ManoDer", new Vector3(1.2f, 1.6f, 0),
            0.42f, red).transform;
        _bossHandR.SetParent(_bossAvatar.transform, false);
    }

    private static GameObject MakeCapsule(string name, Vector3 pos,
        float radius, float height, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(radius * 2f, height / 2f,
            radius * 2f);
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    private static GameObject MakeSphere(string name, Vector3 pos,
        float radius, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * (radius * 2f);
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    // ---------- Bucle ----------

    private void Update()
    {
        if (MyRole == Role.None) return;

        if (CurrentPhase == Phase.Waiting && _link.Connected)
            CurrentPhase = Phase.Playing;

        // Sincronizar posiciones 15 veces por segundo.
        if (_link.Connected && Time.time >= _nextPosSync)
        {
            _nextPosSync = Time.time + 1f / 15f;
            if (MyRole == Role.Boss && _boss != null)
            {
                _link.Send("BOSS|" + NetUtil.V(_boss.HeadPos) + "|" +
                           NetUtil.V(_boss.HandLPos) + "|" +
                           NetUtil.V(_boss.HandRPos));
            }
            else if (MyRole == Role.Hero && _hero != null)
            {
                _link.Send("HERO|" + NetUtil.V(_hero.Position) + "|" +
                           NetUtil.F(_hero.Yaw));
            }
        }

        // El anfitrion reparte el estado autoritativo 4 veces/s.
        if (MyRole == Role.Boss && _link.Connected &&
            Time.time >= _nextStateSync)
        {
            _nextStateSync = Time.time + 0.25f;
            _link.Send(StateMessage());
        }

        UpdateBanner();

        if (CurrentPhase == Phase.Finished &&
            (Input.GetKeyDown(KeyCode.R) ||
             (MyRole == Role.Boss && _boss != null && _boss.TriggerPressed)))
        {
            if (MyRole == Role.Boss) Restart();
            else _link.Send("RESTART");
        }
    }

    private string StateMessage() =>
        "STATE|" + NetUtil.F(BossHp) + "|" + NetUtil.F(HeroHp) + "|" +
        (int)CurrentPhase + "|" + Winner;

    private void UpdateBanner()
    {
        if (_banner == null) return;
        _banner.text = CurrentPhase switch
        {
            Phase.Waiting => _link != null ? _link.Status : "JEFE VR",
            Phase.Playing => $"JEFE {BossHp:0}   HEROE {HeroHp:0}",
            _ => Winner == "Heroe"
                ? "¡EL HEROE GANA!\n(R / gatillo para revancha)"
                : "¡EL JEFE GANA!\n(R / gatillo para revancha)",
        };
    }

    // ---------- Acciones de juego ----------

    /// <summary>El heroe disparo y su rayo toco al jefe (vista local).</summary>
    public void HeroShotBoss()
    {
        if (CurrentPhase != Phase.Playing) return;
        if (Time.time < _shotCooldownUntil) return;
        _shotCooldownUntil = Time.time + 0.25f;
        _link.Send("SHOOT");
    }

    /// <summary>El jefe aplasta con una mano en esta posicion.</summary>
    public void BossSmash(Vector3 handPos)
    {
        if (MyRole != Role.Boss || CurrentPhase != Phase.Playing) return;
        if (Time.time < _smashCooldownUntil) return;
        _smashCooldownUntil = Time.time + 1.2f;
        _link.Send("SMASH|" + NetUtil.V(handPos));
        if (_heroAvatar != null)
        {
            Vector3 heroPos = _heroAvatar.transform.position;
            float dist = Vector2.Distance(
                new Vector2(handPos.x, handPos.z),
                new Vector2(heroPos.x, heroPos.z));
            if (dist <= SmashRadius) DamageHero(SmashDamage);
        }
    }

    private void DamageBoss(float dmg)
    {
        if (CurrentPhase != Phase.Playing) return;
        BossHp = Mathf.Max(0f, BossHp - dmg);
        if (BossHp <= 0f) Finish("Heroe");
    }

    private void DamageHero(float dmg)
    {
        if (CurrentPhase != Phase.Playing) return;
        HeroHp = Mathf.Max(0f, HeroHp - dmg);
        if (HeroHp <= 0f) Finish("Jefe");
    }

    private void Finish(string winner)
    {
        CurrentPhase = Phase.Finished;
        Winner = winner;
        if (MyRole == Role.Boss) _link.Send(StateMessage());
    }

    private void Restart()
    {
        BossHp = BossMaxHp;
        HeroHp = HeroMaxHp;
        Winner = "";
        CurrentPhase = _link.Connected ? Phase.Playing : Phase.Waiting;
        if (MyRole == Role.Boss) _link.Send(StateMessage());
    }

    // ---------- Mensajes LAN ----------

    private void HandleMessage(string msg)
    {
        string[] p = msg.Split('|');
        switch (p[0])
        {
            case "BOSS" when MyRole == Role.Hero && p.Length == 4:
            {
                Vector3 head = NetUtil.ParseV(p[1]);
                Vector3 handL = NetUtil.ParseV(p[2]);
                Vector3 handR = NetUtil.ParseV(p[3]);
                if (_bossAvatar != null)
                {
                    _bossAvatar.transform.position =
                        new Vector3(head.x, 0f, head.z);
                    _bossHead.position = new Vector3(head.x,
                        Mathf.Max(head.y * 1.9f, 3.2f), head.z);
                    _bossHandL.position = handL;
                    _bossHandR.position = handR;
                }
                break;
            }
            case "HERO" when MyRole == Role.Boss && p.Length == 3:
            {
                if (_heroAvatar != null)
                {
                    Vector3 pos = NetUtil.ParseV(p[1]);
                    _heroAvatar.transform.position =
                        new Vector3(pos.x, 0.9f, pos.z);
                    _heroAvatar.transform.rotation =
                        Quaternion.Euler(0f, NetUtil.ParseF(p[2]), 0f);
                }
                break;
            }
            case "SHOOT" when MyRole == Role.Boss:
                DamageBoss(ShotDamage);
                break;
            case "SMASH" when MyRole == Role.Hero && p.Length == 2:
                _hero?.ShowSmash(NetUtil.ParseV(p[1]));
                break;
            case "STATE" when MyRole == Role.Hero && p.Length == 5:
                BossHp = NetUtil.ParseF(p[1]);
                HeroHp = NetUtil.ParseF(p[2]);
                CurrentPhase = (Phase)int.Parse(p[3]);
                Winner = p[4];
                break;
            case "RESTART" when MyRole == Role.Boss:
                if (CurrentPhase == Phase.Finished) Restart();
                break;
        }
    }

    // ---------- HUD minimo (movil / Editor) ----------

    private void OnGUI()
    {
        if (MyRole == Role.None)
        {
            GUI.Label(new Rect(20, 20, 500, 30),
                "Prototipo Jefe VR - elige rol (solo Editor):");
            if (GUI.Button(new Rect(20, 60, 220, 50), "Soy el JEFE (Quest)"))
                ChooseRole(Role.Boss);
            if (GUI.Button(new Rect(20, 120, 220, 50), "Soy el HEROE (movil)"))
                ChooseRole(Role.Hero);
            return;
        }
        if (MyRole == Role.Hero)
        {
            GUI.Label(new Rect(20, 20, 600, 30),
                $"{_link.Status}   JEFE {BossHp:0}/{BossMaxHp:0}   " +
                $"TU VIDA {HeroHp:0}/{HeroMaxHp:0}");
            if (CurrentPhase == Phase.Finished)
                GUI.Label(new Rect(20, 50, 600, 30),
                    Winner == "Heroe" ? "¡Has ganado!" : "El jefe te ha ganado");
        }
    }
}
