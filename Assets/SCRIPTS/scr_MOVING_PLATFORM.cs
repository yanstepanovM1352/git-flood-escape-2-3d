using UnityEngine;

// Платформа, що перевозить гравця. Скрипт вішається на БАТЬКІВСЬКИЙ об'єкт moving_platform,
// у якого два дочірні об'єкти:
//   platform - те, що їздить (меш + колайдер, шар lyr_GROUND);
//   target   - порожній об'єкт, лише його позиція = кінцева точка (колайдера не потрібно).
// Стартова точка = позиція platform на момент запуску гри (де залишили в редакторі).
// Платформа їздить по прямій туди-назад з постійною швидкістю і паузою на кінцях, не обертається.
//
// Гравець (scr_PLAYER) бере FrameDelta - зсув платформи за цей кадр - і додає до свого руху, поки стоїть на ній.
// Тому гравця НЕ зносить інерцією при зупинці чи розвороті, а після зіскоку він нічого не успадковує.
// Порядок виконання -100: платформа рухається РАНІШЕ за гравця в тому ж кадрі, тож вони синхронні.
[DefaultExecutionOrder(-100)]
public class scr_MOVING_PLATFORM : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ОБ'ЄКТИ")]
    [Tooltip("Дочірній об'єкт, що їздить (меш + колайдер). Порожньо = береться дочірній об'єкт з назвою 'platform'.")]
    public Transform platform;
    [Tooltip("Дочірній порожній об'єкт - кінцева точка. Порожньо = береться дочірній об'єкт з назвою 'target'.")]
    public Transform target;

    [Header("РУХ")]
    [Tooltip("Чи рухається платформа взагалі. Вимкнено = стоїть на місці (гравця все одно можна возити нульовим зсувом).")]
    public bool is_active = true;
    [Tooltip("Постійна швидкість, юнітів/сек (без розгону і гальмування).")]
    public float speed_platform = 3f;
    [Tooltip("Пауза (сек) на кожному кінці маршруту (і на старті, і на цілі) перед розворотом.")]
    public float timer_end_point = 1f;

    [Header("ТРАЄКТОРІЯ (ВІЗУАЛ)")]
    [Tooltip("true = у грі (Play і збірка) видно лінію-промінь від старту до цілі та зелений маркер на цілі. У редакторі (розробка) гізмо видно завжди.")]
    public bool is_visible_path = true;
    public float path_line_width = 0.05f;
    public Color path_line_color = new Color(1f, 1f, 1f, 0.6f);
    [Tooltip("Діаметр маркера кінцевої точки, юнітів. Не використовується, якщо на target є scr_PLATFORM_TARGET (там задається radius).")]
    public float end_marker_size = 0.5f;
    [Tooltip("Колір маркера кінцевої точки. Не використовується, якщо на target є scr_PLATFORM_TARGET (там задається color).")]
    public Color end_marker_color = new Color(0f, 1f, 0f, 0.6f);

    // Зсув платформи за останній кадр. Гравець (та інші "пасажири") додає його до власного руху,
    // щоб їхати з платформою на 100% точно, без фізичного тертя.
    public Vector3 FrameDelta { get; private set; }

    private Vector3 start_position;
    private Vector3 target_position;
    private float journey = 0f;     // фаза шляху 0..1 (0 = старт, 1 = ціль)
    private int direction = 1;      // 1 = їде до цілі, -1 = назад
    private float wait_timer = 0f;
    private bool is_ready = false;

    private scr_PLATFORM_TARGET target_marker; // необов'язковий: задає вигляд кінцевої точки
    private LineRenderer path_line;
    private GameObject path_marker;
    private bool last_visible_state = false;

    ///////////////////// 🔸 AWAKE 🔸 /////////////////////
    void Awake()
    {
        if (platform == null) platform = transform.Find("platform");
        if (target == null) target = transform.Find("target");

        if (platform == null || target == null)
        {
            Debug.LogError("[scr_MOVING_PLATFORM] '" + name + "': не знайдено дочірні об'єкти 'platform' і/або 'target'. "
                + "Скрипт має бути на батьківському об'єкті moving_platform. Платформа не працюватиме.", this);
            enabled = false;
            return;
        }

        start_position = platform.position;
        target_position = target.position;
        target_marker = target.GetComponent<scr_PLATFORM_TARGET>();
        is_ready = true;

        fn_build_path_visuals();
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        FrameDelta = Vector3.zero;
        if (!is_ready) return;

        fn_update_path_visibility();

        if (!is_active) return;

        if (wait_timer > 0f)
        {
            wait_timer -= Time.deltaTime;
            return;
        }

        float distance = Vector3.Distance(start_position, target_position);
        if (distance < 0.0001f) return;

        journey += direction * (speed_platform / distance) * Time.deltaTime;
        journey = Mathf.Clamp01(journey);

        Vector3 new_position = Vector3.Lerp(start_position, target_position, journey);
        FrameDelta = new_position - platform.position;
        platform.position = new_position;

        // Колайдер платформи має одразу "переїхати" разом з transform: інакше перевірка землі
        // і CharacterController бачать застарілу позицію (синхронізація фізики йде лише у FixedUpdate).
        Physics.SyncTransforms();

        if (journey >= 1f && direction == 1)
        {
            direction = -1;
            wait_timer = timer_end_point;
        }
        else if (journey <= 0f && direction == -1)
        {
            direction = 1;
            wait_timer = timer_end_point;
        }
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    ///////////////////// 🔸 ВІЗУАЛ ТРАЄКТОРІЇ У ГРІ 🔸 /////////////////////
    // Лінія і маркер створюються кодом (як трасер зброї), без префабів. Матеріал Sprites/Default - працює в будь-якому pipeline.
    private void fn_build_path_visuals()
    {
        GameObject line_object = new GameObject("path_line");
        line_object.transform.SetParent(transform, false);

        path_line = line_object.AddComponent<LineRenderer>();
        path_line.material = new Material(Shader.Find("Sprites/Default"));
        path_line.positionCount = 2;
        path_line.useWorldSpace = true;
        path_line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        path_line.SetPosition(0, start_position);
        path_line.SetPosition(1, target_position);

        path_marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        path_marker.name = "path_end_marker";
        Destroy(path_marker.GetComponent<Collider>()); // маркер - лише візуал, без колайдера
        path_marker.transform.SetParent(transform, true);
        path_marker.transform.position = target_position;

        Renderer marker_renderer = path_marker.GetComponent<Renderer>();
        marker_renderer.material = new Material(Shader.Find("Sprites/Default"));
        marker_renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        marker_renderer.receiveShadows = false;

        fn_apply_path_style();

        last_visible_state = is_visible_path;
        path_line.enabled = is_visible_path;
        path_marker.SetActive(is_visible_path);
    }

    // Розмір і колір (викликається при побудові і при зміні значень в інспекторі).
    private void fn_apply_path_style()
    {
        if (path_line == null || path_marker == null) return;

        path_line.startWidth = path_line_width;
        path_line.endWidth = path_line_width;
        path_line.startColor = path_line_color;
        path_line.endColor = path_line_color;

        // Розмір маркера у світових юнітах (компенсуємо Scale батька).
        float marker_size = target_marker != null ? target_marker.radius * 2f : end_marker_size;
        Color marker_color = target_marker != null ? target_marker.color : end_marker_color;

        float parent_scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), 0.0001f);
        path_marker.transform.localScale = Vector3.one * (marker_size / parent_scale);
        path_marker.GetComponent<Renderer>().material.color = marker_color;
    }

    private void fn_update_path_visibility()
    {
        if (path_line == null || path_marker == null) return;
        if (is_visible_path == last_visible_state) return;

        last_visible_state = is_visible_path;
        path_line.enabled = is_visible_path;
        path_marker.SetActive(is_visible_path);
    }

    void OnValidate()
    {
        fn_apply_path_style();
    }

    ///////////////////// 🔸 ГІЗМО (РЕДАКТОР) 🔸 /////////////////////
    // Видно в розробці й під час Play (кнопка Gizmos у Scene/Game): товстий промінь вздовж траєкторії,
    // ЧЕРВОНА сфера - старт, ЗЕЛЕНА - кінцева точка (її малює scr_PLATFORM_TARGET, якщо він є на target).
    void OnDrawGizmos()
    {
        Transform p = platform != null ? platform : transform.Find("platform");
        Transform t = target != null ? target : transform.Find("target");
        if (p == null || t == null) return;

        // У грі платформа їздить, тому старт беремо збережений; в редакторі - поточну позицію platform.
        bool is_play = Application.isPlaying && is_ready;
        Vector3 a = is_play ? start_position : p.position;
        Vector3 b = is_play ? target_position : t.position;

        // Тонка лінія (видно і в Game-вікні при ввімкнених Gizmos).
        Gizmos.color = Color.white;
        Gizmos.DrawLine(a, b);

#if UNITY_EDITOR
        // Товстий промінь у Scene-вікні (звичайна лінія гізмо - лише 1 піксель).
        UnityEditor.Handles.color = new Color(1f, 1f, 1f, 0.9f);
        UnityEditor.Handles.DrawAAPolyLine(4f, a, b);
#endif

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(a, 0.2f);

        // Кінцеву сферу малює scr_PLATFORM_TARGET; якщо його немає - малюємо її тут.
        if (t.GetComponent<scr_PLATFORM_TARGET>() == null)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.8f);
            Gizmos.DrawSphere(b, 0.3f);
        }
    }
}
