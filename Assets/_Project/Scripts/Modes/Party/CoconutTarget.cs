using UnityEngine;

namespace GasSafari.Modes
{
    // Tiro al Coco (docs/06 §1, M10-02): un coco sobre un poste. Derribado sale volando, cae y se esconde hasta que el
    // juego lo repone; el dorado va y viene sobre su boya.
    public class CoconutTarget : MonoBehaviour
    {
        private const float FALL_GRAVITY = 14f;
        private const float FALL_SECONDS = 0.9f;
        private const float POP_SECONDS = 0.25f;

        [SerializeField] private Transform shell;
        [SerializeField] private int points = 1;
        [Tooltip("Dorado: recorrido en X a cada lado de su punto de partida (m) y velocidad (m/s); 0 = quieto")]
        [SerializeField] private float travel;
        [SerializeField] private float travelSpeed = 2.5f;

        private Vector3 home;
        private Vector3 shellHome;
        private Vector3 shellScale;
        private Vector3 flyVelocity;
        private float fallTimer;
        private float popTimer;
        private float phase;

        public bool IsStanding { get; private set; } = true;
        public int Points => points;
        public bool IsGolden => travel > 0f;
        public Vector3 Center => shell.position;
        // Velocidad horizontal actual (los bots se adelantan al dorado).
        public Vector3 Velocity { get; private set; }

        public void Configure(Transform coconut, int value, float travelHalf, float speed)
        {
            shell = coconut;
            points = value;
            travel = travelHalf;
            travelSpeed = speed;
        }

        private void Awake()
        {
            home = transform.position;
            shellHome = shell.localPosition;
            shellScale = shell.localScale;
        }

        private void Update()
        {
            if (travel > 0f)
            {
                phase += Time.deltaTime * travelSpeed / travel;
                float x = Mathf.Sin(phase) * travel;
                Velocity = new Vector3(Mathf.Cos(phase) * travelSpeed, 0f, 0f);
                transform.position = home + new Vector3(x, 0f, 0f);
            }
            if (fallTimer > 0f)
            {
                fallTimer -= Time.deltaTime;
                flyVelocity.y -= FALL_GRAVITY * Time.deltaTime;
                shell.position += flyVelocity * Time.deltaTime;
                shell.Rotate(720f * Time.deltaTime, 0f, 360f * Time.deltaTime, Space.Self);
                if (fallTimer <= 0f)
                    shell.gameObject.SetActive(false);
            }
            else if (popTimer > 0f)
            {
                popTimer -= Time.deltaTime;
                shell.localScale = shellScale * Mathf.Clamp01(1f - popTimer / POP_SECONDS);
            }
        }

        // Derribado por un coco que venía en 'direction'.
        public void Knock(Vector3 direction)
        {
            if (!IsStanding)
                return;
            IsStanding = false;
            direction.y = 0f;
            flyVelocity = direction.normalized * 4f + Vector3.up * 4f;
            fallTimer = FALL_SECONDS;
        }

        public void Restore()
        {
            IsStanding = true;
            fallTimer = 0f;
            shell.gameObject.SetActive(true);
            shell.localPosition = shellHome;
            shell.localRotation = Quaternion.identity;
            shell.localScale = Vector3.zero;
            popTimer = POP_SECONDS;
        }
    }
}
