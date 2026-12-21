using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class scr_PLAYER : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ЗДОРОВ'Я")]
    public float health = 100f;
    public float max_health = 100f;
    public bool is_dead => scr_GAME_MANAGER.box_scr_game_manager != null && scr_GAME_MANAGER.box_scr_game_manager.is_player_dead;

    [Header("КИСЕНЬ")]
    public float oxygen = 100f;
    public float max_oxygen = 100f;

    [Header("ВИТРИВАЛІСТЬ (STAMINA)")]
    public float stamina = 100f;
    public float max_stamina = 100f;
    [Tooltip("Витрата стаміни за секунду, поки активний супер-спринт.")]
    public float stamina_drain_speed = 20f;
    [Tooltip("Відновлення стаміни за секунду.")]
    public float stamina_regen_speed = 15f;
    [Tooltip("Пауза (сек) після завершення супер-спринта або Air Dash, перш ніж стаміна почне відновлюватись.")]
    public float timer_pause_stamina_regen = 1.5f;
    [Tooltip("Мінімум стаміни, щоб увімкнути супер-спринт (захист від 'мікро-ривків').")]
    public float stamina_min_super_sprint = 10f;

    [Header("ПЕРЕМІЩЕННЯ")]
    public float speed_walk = 3f;
    public float speed_sprint = 1.5f; // множник: звичайний біг = speed_walk * speed_sprint
    [Tooltip("Режим звичайного спринта. Перемикається клавішею X (одне натискання). true = по землі гравець біжить, false = ходить. Зі старту true.")]
    public bool is_sprint_mode = true;
    [Tooltip("Шари поверхонь, на яких працюють звичайний і супер-спринт (земля, по якій можна ходити, напр. lyr_GROUND). За замовчуванням - усі шари.")]
    public LayerMask sprint_mask = ~0;
    [HideInInspector] public bool allowed_sprint = true; // лишено для scr_SAFE_PAD; на спринти більше НЕ впливає
    private bool is_grounded = false;
    private bool is_on_sprint_surface = false;

    [Header("СУПЕР-СПРИНТ (SHIFT НА ЗЕМЛІ)")]
    [Tooltip("Множник до швидкості ЗВИЧАЙНОГО бігу (2 = вдвічі швидше). Ground: Shift вмикає/вимикає.")]
    public float speed_super_sprint = 2f;
    [Tooltip("Пауза (сек) між активаціями супер-спринта: рахується від його вимкнення.")]
    public float timer_reload_super_sprint = 1f;
    [Tooltip("СИЛА інерції в повітрі після відриву від землі з розбігу супер-спринта: частка його швидкості, що зберігається. 1 = вся швидкість супер-спринта (при стандартних налаштуваннях 9 од/с), 0.3 = 30% (близько 2.7 од/с), 0 = без інерції. Діє лише з розбігу супер-спринта.")]
    public float inertia_super_sprint = 0.3f;
    [Tooltip("Як швидко згасає інерція супер-спринта в повітрі (1/сек). 0 = не згасає до приземлення.")]
    public float inertia_super_sprint_decay = 0f;

    [Header("AIR DASH (SHIFT У ПОВІТРІ)")]
    [Tooltip("Швидкість ривка в повітрі (юнітів/сек). Відстань ривка = швидкість * тривалість.")]
    public float air_dash_speed = 18f;
    [Tooltip("Тривалість ривка (сек).")]
    public float air_dash_duration = 0.3f;
    [Tooltip("Яка частка звичайної гравітації діє під час ривка. 1 = як зазвичай (різке падіння), 0 = траєкторія строго по горизонталі. Менше значення = більш горизонтальний ривок.")]
    [Range(0f, 1f)] public float air_dash_gravity_scale = 0.3f;
    [Tooltip("Яка частка швидкості ПАДІННЯ зберігається на початку ривка (вгору швидкість не чіпаємо). 1 = без змін, 0 = ривок починається без падіння.")]
    [Range(0f, 1f)] public float air_dash_fall_damping = 0.5f;

    [Header("ТРОС (ZIP LINE)")]
    [Tooltip("Порожній дочірній об'єкт PLAYER у ступнях: точка кріплення ногами.")]
    public Transform zip_joint_feet;
    [Tooltip("Порожній дочірній об'єкт PLAYER над головою: точка кріплення руками (тіло висить під нею). Висота над землею троса для цього режиму має бути більшою за зріст гравця.")]
    public Transform zip_joint_hands;
    [Tooltip("true = кріплення руками, false = ногами. Перемикається клавішею X на тросі. Зі старту руки.")]
    public bool is_zip_grip_hands = true;
    [Tooltip("Час (сек), за який тіло плавно підтягується так, щоб обрана точка кріплення опинилась на тросі.")]
    public float zip_attach_time = 0.15f;
    [Tooltip("Швидкість обертання тіла навколо троса (A/D), градусів/сек. Кут лишається після відпускання клавіші.")]
    public float zip_roll_speed = 120f;
    [Tooltip("Максимальний кут обертання навколо троса В КОЖЕН БІК від вихідного положення (тіло висить/стоїть рівно), градусів. 50 = від -50 до +50. 0 = обертання вимкнено. 180 = можна повернутись догори ногами.")]
    public float zip_roll_limit = 50f;
    [Tooltip("A = проти годинникової, D = за годинниковою, якщо дивитись по ходу руху (зі спини). true = навпаки.")]
    public bool is_zip_roll_inverted = false;
    [Tooltip("Якщо тіло не може дістатись потрібної точки на тросі далі, ніж на цю відстань (перешкода: стіна, стеля, земля) - гравець відпускає трос.")]
    public float zip_blocked_distance = 0.15f;

    private bool is_on_zipline = false;
    public bool Is_on_zipline => is_on_zipline;
    public bool Zip_grip_hands => is_zip_grip_hands;
    private scr_ZIPLINE zip_current;
    private float zip_distance = 0f;     // відстань вздовж троса
    private float zip_roll_angle = 0f;   // кут обертання навколо троса, градуси
    private float zip_yaw = 0f;          // напрямок тіла (за ходом руху або за камерою в шутері)
    private float zip_attach_timer = 0f;

    [Header("ОРБ (ORB)")]
    [Tooltip("Час (сек), за який гравець плавно підтягується до центру орба. Сила, таймаут і пауза налаштовуються на самому орбі (scr_ORB).")]
    public float orb_attach_time = 0.15f;
    [Tooltip("Pivot-орб: швидкість, з якою тіло вирівнюється за напрямком камери (градусів/сек). Напрямок тіла = напрямок запуску.")]
    public float orb_pivot_turn_speed = 720f;
    [Tooltip("Довжина лінії, що показує напрямок запуску, поки гравець в орбі (юнітів).")]
    public float orb_aim_line_length = 6f;
    [Tooltip("Товщина лінії напрямку запуску.")]
    public float orb_aim_line_width = 0.08f;
    [Tooltip("Колір лінії напрямку запуску (до кінця лінії стає прозорішою).")]
    public Color orb_aim_line_color = Color.yellow;

    private LineRenderer orb_aim_line;

    private bool is_in_orb = false;
    public bool Is_in_orb => is_in_orb;
    private scr_ORB orb_current;
    private float orb_timer = 0f;         // скільки ще гравець може лишатись в орбі
    private float orb_attach_timer = 0f;  // залишок часу підтягування до центру
    private Vector3 camera_look_dir = Vector3.forward; // напрямок погляду камери (для Pivot-орба), задає scr_CAMERA

    [Header("СТРИБОК")]
    public float jump_force = 5f;
    public float double_jump_force = 3.5f;
    public bool is_allowed_double_jump = true;
    public float double_tap_interval = 0.8f;
    private bool is_double_jump_ready = false;
    private bool is_time_limited_double_jump = false;
    public bool Did_jump_from_ground => is_time_limited_double_jump;
    private float last_jump_press_time = -10f;

    [Header("ГРАВІТАЦІЯ")]
    public float gravity = -20f;
    private float vertical_velocity = 0f;
    public float Vertical_velocity => vertical_velocity;

    [Header("ПЕРЕВІРКА ЗЕМЛІ (LAYERMASK)")]
    public LayerMask ground_mask;
    public Transform ground_check_point;
    public float ground_check_radius = 0.15f;
    public float ground_check_distance = 0.25f;
    private scr_MOVING_PLATFORM current_platform;

    private const int ungrounded_frame_threshold = 3;
    private int ungrounded_frame_count = 0;

    [Header("СТІНА-КОНВЕЄР")]
    [Tooltip("Наскільки гравець має рухатись 'в стіну', щоб приклеїтись: 1 = строго в лоб, 0.3 = майже будь-який рух у бік стіни, крім ковзання вздовж неї.")]
    public float wall_attach_min_dot = 0.3f;
    [Tooltip("Зазор між капсулою гравця і стіною, поки він на ній (має бути більше Skin Width контролера, зазвичай 0.08).")]
    public float wall_stick_distance = 0.1f;
    [Tooltip("Якщо відстань від капсули до стіни більша за це значення - контакт втрачено (гравець відлипає).")]
    public float wall_detach_distance = 0.3f;
    [Tooltip("Швидкість підтягування до стіни, юнітів/сек.")]
    public float wall_snap_speed = 8f;
    [Tooltip("Пауза (сек) після відлипання, коли гравець не може приклеїтись знову. Потрібна, щоб стрибок від стіни не 'з'їдався' миттєвим повторним прилипанням. 0 = без паузи.")]
    public float wall_reattach_delay = 0.2f;
    [Tooltip("Як швидко згасає швидкість конвеєра, успадкована при стрибку від стіни (1/сек). 0 = не згасає до приземлення.")]
    public float wall_inherit_decay = 1.5f;

    private bool is_on_wall = false;
    public bool Is_on_wall => is_on_wall;
    private scr_WALL_CONVEYOR wall_current;
    private Vector3 wall_normal = Vector3.forward;
    private float wall_contact_distance = 0f;
    private float wall_reattach_timer = 0f;
    private Vector3 inherited_velocity = Vector3.zero; // світова швидкість, успадкована від конвеєра при стрибку
    private Vector3 last_move_dir = Vector3.zero;      // напрямок руху у світі (для перевірки "лицем до стіни")
    private readonly RaycastHit[] wall_hits = new RaycastHit[8];

    // ⚙️ СТАН СПРИНТІВ / DASH ⚙️
    private bool is_super_sprint_active = false;
    public bool Is_super_sprint_active => is_super_sprint_active;
    private bool is_air_dashing = false;
    public bool Is_air_dashing => is_air_dashing;
    public bool Is_sprint_mode => is_sprint_mode;
    public float Stamina => stamina;

    private float stamina_regen_pause_timer = 0f;
    private float super_sprint_reload_timer = 0f;
    private Vector3 super_sprint_velocity = Vector3.zero; // горизонтальна швидкість супер-спринта (для інерції)
    private Vector3 super_sprint_inertia = Vector3.zero;  // інерція в повітрі після відриву з розбігу
    private Vector3 air_dash_dir = Vector3.zero;
    private float air_dash_timer = 0f;

    // ⚙️ SYSTEM ⚙️
    private CharacterController controller;
    public bool Is_grounded => is_grounded;
    public float Current_horizontal_speed => current_horizontal_speed;
    private float current_horizontal_speed = 0f;
    public float Local_velocity_x => local_velocity_x;
    public float Local_velocity_z => local_velocity_z;
    private float local_velocity_x = 0f;
    private float local_velocity_z = 0f;

    private float target_yaw;
    private bool is_yaw_forced = false;
    private float camera_yaw = 0f;
    public float body_turn_speed = 720f;

    ///////////////////// 🔸 START 🔸 /////////////////////
    void Start()
    {
        controller = GetComponent<CharacterController>();
        target_yaw = transform.eulerAngles.y;
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        // На тросі перевірку землі пропускаємо (тіло обертається, точка перевірки "гуляє").
        if (!is_on_zipline && !is_in_orb) fn_check_grounded();

        if (wall_reattach_timer > 0f) wall_reattach_timer -= Time.deltaTime;
        if (is_on_wall) fn_update_wall_contact();

        // Стрибок читаємо ЛИШЕ коли рух не заблокований (діалог).
        // Радіальне меню рух НЕ блокує - можна стрибати з відкритим меню.
        // (Стрибок на стіні = відскок від неї, див. fn_handle_jump_input.)
        if (!scr_GAME_MANAGER.is_move_locked)
        {
            fn_handle_jump_input();
        }

        fn_update_stamina();

        // fn_movement() викликається ЗАВЖДИ: гравітація та controller.Move()
        // мають працювати навіть під час діалогу. Сам ввід блокується всередині.
        fn_movement();

        // Захоплення орбом: капсула торкається сфери (орб має пріоритет над тросом і стіною).
        if (!is_in_orb && !scr_GAME_MANAGER.is_move_locked && !is_dead)
        {
            fn_try_capture_orb();
        }

        // Зачеплення за трос: капсула торкається кривої.
        if (!is_on_zipline && !is_on_wall && !is_in_orb && !scr_GAME_MANAGER.is_move_locked && !is_dead)
        {
            fn_try_grab_zipline();
        }

        if (!is_dead && health <= 0f)
        {
            fn_player_die();
        }

        fn_push_ui_to_game_manager();
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    ///////////////////// 🔸 ЗЕМЛЯ 🔸 /////////////////////
    private void fn_check_grounded()
    {
        float clearance = ground_check_radius + 0.05f;
        Vector3 origin = (ground_check_point != null ? ground_check_point.position : transform.position) + Vector3.up * clearance;
        float max_cast_distance = ground_check_distance + clearance;

        bool raw_grounded = Physics.SphereCast(origin, ground_check_radius, Vector3.down, out RaycastHit hit, max_cast_distance, ground_mask);

        if (raw_grounded)
        {
            is_grounded = true;
            ungrounded_frame_count = 0;

            is_double_jump_ready = true;
            is_time_limited_double_jump = false;

            // По цій поверхні можна бігти? (шар колайдера має бути в sprint_mask)
            is_on_sprint_surface = (sprint_mask.value & (1 << hit.collider.gameObject.layer)) != 0;
        }
        else
        {
            ungrounded_frame_count++;
            if (ungrounded_frame_count >= ungrounded_frame_threshold)
            {
                is_grounded = false;
            }
        }

        current_platform = null;
        if (raw_grounded)
        {
            current_platform = hit.collider.GetComponentInParent<scr_MOVING_PLATFORM>();
        }
    }

    void OnDrawGizmosSelected()
    {
        if (ground_check_point == null) return;

        float clearance = ground_check_radius + 0.05f;
        Vector3 origin = ground_check_point.position + Vector3.up * clearance;

        Gizmos.color = is_grounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(origin, ground_check_radius);
        Gizmos.DrawWireSphere(origin + Vector3.down * (ground_check_distance + clearance), ground_check_radius);
        Gizmos.DrawLine(origin, origin + Vector3.down * (ground_check_distance + clearance));
    }

    ///////////////////// 🔸 ПОВОРОТ (керується ззовні) 🔸 /////////////////////
    public void fn_set_camera_yaw(float yaw)
    {
        camera_yaw = yaw;
    }

    // Напрямок погляду камери (з нахилом) - потрібен Pivot-орбу. Викликає scr_CAMERA щокадру.
    public void fn_set_camera_look_direction(Vector3 direction)
    {
        camera_look_dir = direction;
    }

    public void fn_set_target_yaw(float yaw)
    {
        target_yaw = yaw;
        is_yaw_forced = true;
    }

    public void fn_release_yaw_control()
    {
        is_yaw_forced = false;
    }

    private void fn_apply_rotation(Vector3 move_dir_world, bool has_movement_input)
    {
        if (is_yaw_forced)
        {
            transform.rotation = Quaternion.Euler(0f, target_yaw, 0f);
            return;
        }

        if (!has_movement_input) return;

        float desired_yaw = Mathf.Atan2(move_dir_world.x, move_dir_world.z) * Mathf.Rad2Deg;
        Quaternion desired_rotation = Quaternion.Euler(0f, desired_yaw, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, desired_rotation, body_turn_speed * Time.deltaTime);
    }

    ///////////////////// 🔸 MOVEMENT 🔸 /////////////////////
    private void fn_movement()
    {
        // На стіні - окрема логіка: ні WASD, ні гравітації. Камера і шутер
        // працюють як завжди (тіло при цьому не слухається камери).
        if (is_on_wall)
        {
            fn_wall_movement();
            return;
        }

        // На тросі: окрема логіка (X перемикає кріплення, A/D обертають навколо троса).
        if (is_on_zipline)
        {
            fn_zipline_movement();
            return;
        }

        // В орбі: гравець завмирає в центрі й чекає пробіл (запуск) або таймаут.
        if (is_in_orb)
        {
            fn_orb_movement();
            return;
        }

        bool is_move_input_allowed = !scr_GAME_MANAGER.is_move_locked;

        float x = 0f, z = 0f;
        if (is_move_input_allowed)
        {
            if (Keyboard.current.aKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.wKey.isPressed) z += 1f;
            if (Keyboard.current.sKey.isPressed) z -= 1f;
        }

        Vector3 input_dir = new Vector3(x, 0f, z).normalized;
        bool has_movement_input = input_dir.sqrMagnitude > 0.0001f;
        bool is_moving_backward = input_dir.z < -0.0001f;

        Vector3 move_dir = Quaternion.Euler(0f, camera_yaw, 0f) * input_dir;
        if (move_dir.sqrMagnitude > 1f) move_dir.Normalize();

        // "На землі" для спринтів = дотик до землі І не летимо вгору (3 кадри 'льодяної' затримки is_grounded після стрибка не рахуються).
        bool is_on_ground_now = is_grounded && vertical_velocity <= 0.1f;

        // Приземлення завершує ривок.
        if (is_air_dashing && is_on_ground_now) fn_end_air_dash();

        // X / Shift (клавіші читаються лише коли рух не заблоковано).
        if (is_move_input_allowed)
        {
            fn_handle_movement_mode_input(has_movement_input, is_moving_backward, move_dir, is_on_ground_now);
        }

        // Супер-спринт триває, лише поки виконуються умови (земля, рух не назад, є стаміна...).
        fn_validate_super_sprint(has_movement_input, is_moving_backward, is_on_ground_now);

        // Горизонтальна швидкість: ривок АБО звичайний рух (на землі миттєвий, без інерції).
        Vector3 horizontal_velocity;
        if (is_air_dashing)
        {
            horizontal_velocity = air_dash_dir * air_dash_speed;
            last_move_dir = air_dash_dir;
            fn_apply_rotation(air_dash_dir, true);
        }
        else
        {
            last_move_dir = move_dir;
            fn_apply_rotation(move_dir, has_movement_input);

            bool is_ground_sprint_ok = is_on_ground_now && is_on_sprint_surface && has_movement_input && !is_moving_backward;
            horizontal_velocity = move_dir * fn_get_ground_speed(is_ground_sprint_ok);
        }

        // Запам'ятовуємо швидкість супер-спринта: з неї утвориться інерція при відриві від землі.
        super_sprint_velocity = is_super_sprint_active ? horizontal_velocity : Vector3.zero;

        fn_apply_gravity();

        // Інерції в повітрі (від стрибка зі стіни і від розбігу супер-спринта):
        // згасають з часом і обнуляються при приземленні.
        if (is_grounded && vertical_velocity <= 0f)
        {
            inherited_velocity = Vector3.zero;
            super_sprint_inertia = Vector3.zero;
        }
        else
        {
            if (wall_inherit_decay > 0f)
                inherited_velocity *= Mathf.Exp(-wall_inherit_decay * Time.deltaTime);
            if (inertia_super_sprint_decay > 0f)
                super_sprint_inertia *= Mathf.Exp(-inertia_super_sprint_decay * Time.deltaTime);
        }

        Vector3 platform_delta = current_platform != null ? current_platform.FrameDelta : Vector3.zero;

        Vector3 horizontal_delta = horizontal_velocity * Time.deltaTime;
        Vector3 vertical_delta = new Vector3(0f, vertical_velocity, 0f) * Time.deltaTime;
        // Під час ривка інерції не додаємо (ривок їх скасовує).
        Vector3 inertia_delta = is_air_dashing ? Vector3.zero : (inherited_velocity + super_sprint_inertia) * Time.deltaTime;

        current_horizontal_speed = horizontal_velocity.magnitude;

        Vector3 body_right = transform.right; body_right.y = 0f; body_right.Normalize();
        Vector3 body_forward = transform.forward; body_forward.y = 0f; body_forward.Normalize();

        local_velocity_x = Vector3.Dot(horizontal_velocity, body_right);
        local_velocity_z = Vector3.Dot(horizontal_velocity, body_forward);

        CollisionFlags flags = controller.Move(horizontal_delta + vertical_delta + platform_delta + inertia_delta);

        // Ривок закінчується за часом або при зіткненні збоку.
        // (Прилипання до стіни завершує його раніше - див. fn_attach_to_wall.)
        if (is_air_dashing)
        {
            air_dash_timer -= Time.deltaTime;
            if (air_dash_timer <= 0f || (flags & CollisionFlags.Sides) != 0)
            {
                fn_end_air_dash();
            }
        }
    }

    // Швидкість по землі. Місце для майбутнього присідання (Ctrl): додати сюди ще одну гілку.
    private float fn_get_ground_speed(bool is_ground_sprint_ok)
    {
        if (!is_ground_sprint_ok) return speed_walk;

        float run_speed = speed_walk * speed_sprint;

        if (is_super_sprint_active) return run_speed * speed_super_sprint;

        return is_sprint_mode ? run_speed : speed_walk;
    }

    ///////////////////// 🔸 СПРИНТИ / AIR DASH / СТАМІНА 🔸 /////////////////////
    // X - перемикач "ходьба / звичайний спринт". Shift - на землі вмикає/вимикає супер-спринт,
    // у повітрі робить ривок (Air Dash).
    private void fn_handle_movement_mode_input(bool has_movement_input, bool is_moving_backward, Vector3 move_dir, bool is_on_ground_now)
    {
        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            is_sprint_mode = !is_sprint_mode;
        }

        bool is_shift_pressed = Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame;
        if (!is_shift_pressed) return;

        if (is_on_ground_now)
        {
            if (is_super_sprint_active)
            {
                fn_deactivate_super_sprint(false);
            }
            else
            {
                fn_try_activate_super_sprint(has_movement_input, is_moving_backward);
            }
        }
        else
        {
            fn_try_start_air_dash(has_movement_input, move_dir);
        }
    }

    private void fn_try_activate_super_sprint(bool has_movement_input, bool is_moving_backward)
    {
        if (is_dead) return;
        if (!is_on_sprint_surface) return;
        if (!has_movement_input) return;
        if (super_sprint_reload_timer > 0f) return;
        if (stamina < stamina_min_super_sprint) return;

        // Назад супер-спринт неможливий (S або діагоналі назад).
        if (is_moving_backward) return;

        is_super_sprint_active = true;
    }

    private void fn_validate_super_sprint(bool has_movement_input, bool is_moving_backward, bool is_on_ground_now)
    {
        if (!is_super_sprint_active) return;

        bool is_valid = is_on_ground_now && is_on_sprint_surface
                        && has_movement_input && !is_moving_backward
                        && stamina > 0f && !is_dead;

        if (!is_valid)
        {
            // Якщо відірвались від землі - швидкість лишається як інерція.
            fn_deactivate_super_sprint(!is_on_ground_now);
        }
    }

    private void fn_deactivate_super_sprint(bool keep_inertia)
    {
        if (!is_super_sprint_active) return;

        is_super_sprint_active = false;
        super_sprint_reload_timer = timer_reload_super_sprint;
        stamina_regen_pause_timer = timer_pause_stamina_regen;

        if (keep_inertia)
        {
            super_sprint_inertia = super_sprint_velocity * inertia_super_sprint;
        }
    }

    private void fn_try_start_air_dash(bool has_movement_input, Vector3 move_dir)
    {
        if (is_dead) return;
        if (is_air_dashing) return;
        if (!has_movement_input) return; // без напрямку ривок не спрацьовує
        if (stamina < max_stamina - 0.01f) return; // лише з повною стаміною

        // Напрямок відносно камери, як рух (у т.ч. назад).
        Vector3 dir = new Vector3(move_dir.x, 0f, move_dir.z);
        if (dir.sqrMagnitude < 0.0001f) return;

        is_air_dashing = true;
        air_dash_dir = dir.normalized;
        air_dash_timer = air_dash_duration;

        // Якщо гравець падав - частково гасимо швидкість падіння, щоб ривок не 'пікірував'.
        if (vertical_velocity < 0f) vertical_velocity *= air_dash_fall_damping;

        // Ривок витрачає всю стаміну і скасовує інерції.
        stamina = 0f;
        stamina_regen_pause_timer = timer_pause_stamina_regen;
        super_sprint_inertia = Vector3.zero;
        inherited_velocity = Vector3.zero;
    }

    private void fn_end_air_dash()
    {
        if (!is_air_dashing) return;

        is_air_dashing = false;
        stamina_regen_pause_timer = timer_pause_stamina_regen;
    }

    // Щокадру: витрата стаміни на супер-спринті, таймери, відновлення після паузи.
    private void fn_update_stamina()
    {
        if (super_sprint_reload_timer > 0f) super_sprint_reload_timer -= Time.deltaTime;

        if (is_super_sprint_active)
        {
            stamina -= stamina_drain_speed * Time.deltaTime;
            stamina_regen_pause_timer = timer_pause_stamina_regen;

            if (stamina <= 0f)
            {
                stamina = 0f;
                fn_deactivate_super_sprint(false);
            }
            return;
        }

        // Поки йде ривок - відновлення стоїть, пауза тримається повною.
        if (is_air_dashing)
        {
            stamina_regen_pause_timer = timer_pause_stamina_regen;
            return;
        }

        if (stamina_regen_pause_timer > 0f)
        {
            stamina_regen_pause_timer -= Time.deltaTime;
            return;
        }

        stamina = Mathf.Min(max_stamina, stamina + stamina_regen_speed * Time.deltaTime);
    }

    // Скидання станів руху (респавн).
    private void fn_reset_movement_states()
    {
        is_super_sprint_active = false;
        is_air_dashing = false;
        super_sprint_reload_timer = 0f;
        stamina_regen_pause_timer = 0f;
        super_sprint_velocity = Vector3.zero;
        super_sprint_inertia = Vector3.zero;
        inherited_velocity = Vector3.zero;
    }

    ///////////////////// 🔸 ГРАВІТАЦІЯ 🔸 /////////////////////
    private void fn_apply_gravity()
    {
        if (is_grounded && vertical_velocity < 0f)
        {
            vertical_velocity = -2f;
        }
        else
        {
            // Під час ривка гравітація слабшає (пологіша, більш горизонтальна траєкторія).
            float gravity_scale = is_air_dashing ? air_dash_gravity_scale : 1f;
            vertical_velocity += gravity * gravity_scale * Time.deltaTime;
        }
    }

    ///////////////////// 🔸 JUMP / DOUBLE JUMP 🔸 /////////////////////
    private void fn_handle_jump_input()
    {
        if (!Keyboard.current.spaceKey.wasPressedThisFrame) return;

        // В орбі пробіл запускає гравця.
        if (is_in_orb)
        {
            fn_launch_from_orb();
            last_jump_press_time = Time.time;
            return;
        }

        // На тросі стрибок = зіскок (без інерції).
        if (is_on_zipline)
        {
            fn_jump_off_zipline();
            last_jump_press_time = Time.time;
            return;
        }

        // На стіні стрибок = відскок від неї.
        if (is_on_wall)
        {
            fn_jump_off_wall();
            last_jump_press_time = Time.time;
            return;
        }

        float time_since_last_press = Time.time - last_jump_press_time;

        if (is_grounded)
        {
            // Стрибок з розбігу супер-спринта: режим вимикається, швидкість лишається інерцією.
            if (is_super_sprint_active) fn_deactivate_super_sprint(true);

            fn_apply_jump(jump_force);
            is_double_jump_ready = true;
            is_time_limited_double_jump = true;
        }
        else if (is_allowed_double_jump && is_double_jump_ready &&
                 (!is_time_limited_double_jump || time_since_last_press <= double_tap_interval))
        {
            fn_apply_jump(double_jump_force);
            is_double_jump_ready = false;
        }

        last_jump_press_time = Time.time;
    }

    private void fn_apply_jump(float force)
    {
        vertical_velocity = force;
    }

    ///////////////////// 🔸 СТІНА-КОНВЕЄР 🔸 /////////////////////
    // Дотик капсули до стіни під час руху. Викликається Unity всередині controller.Move().
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (is_on_wall) return;
        if (is_on_zipline) return;
        if (is_in_orb) return;
        if (wall_reattach_timer > 0f) return;
        if (scr_GAME_MANAGER.is_move_locked) return;
        if (is_dead) return;
        if (last_move_dir.sqrMagnitude < 0.0001f) return;

        // "Лицем до стіни в русі": напрямок руху (або ривка) має дивитись у стіну.
        float into_wall = Vector3.Dot(last_move_dir.normalized, -hit.normal);
        if (into_wall < wall_attach_min_dot) return;

        scr_WALL_CONVEYOR wall = hit.collider.GetComponentInParent<scr_WALL_CONVEYOR>();
        if (wall == null || !wall.is_active) return;

        // Торці стіни (грані вздовж осі руху) не приклеюють - їхати вздовж них нікуди.
        if (!wall.fn_can_stick(hit.normal)) return;

        fn_attach_to_wall(wall, hit.normal);
    }

    private void fn_attach_to_wall(scr_WALL_CONVEYOR wall, Vector3 normal)
    {
        is_on_wall = true;
        wall_current = wall;
        wall_normal = normal.normalized;
        wall_contact_distance = controller.radius + wall_stick_distance;

        vertical_velocity = 0f;
        inherited_velocity = Vector3.zero;
        super_sprint_inertia = Vector3.zero;

        // Прилипання завершує супер-спринт і ривок.
        fn_deactivate_super_sprint(false);
        fn_end_air_dash();

        // Двійний стрибок відновлюється.
        is_double_jump_ready = true;
        is_time_limited_double_jump = false;
    }

    private void fn_detach_from_wall()
    {
        if (!is_on_wall) return;

        is_on_wall = false;
        wall_current = null;
        wall_reattach_timer = wall_reattach_delay;
    }

    // Щокадру на стіні: перевіряємо, що стіна все ще поруч (промінь від центру
    // капсули в стіну). Немає стіни - контакт втрачено, гравець падає.
    private void fn_update_wall_contact()
    {
        Vector3 origin = transform.TransformPoint(controller.center);
        float max_distance = controller.radius + wall_detach_distance;

        int count = Physics.RaycastNonAlloc(origin, -wall_normal, wall_hits, max_distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        scr_WALL_CONVEYOR found = null;
        RaycastHit best_hit = default;
        float best_distance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            scr_WALL_CONVEYOR candidate = wall_hits[i].collider.GetComponentInParent<scr_WALL_CONVEYOR>();
            if (candidate == null) continue;

            if (wall_hits[i].distance < best_distance)
            {
                best_distance = wall_hits[i].distance;
                best_hit = wall_hits[i];
                found = candidate;
            }
        }

        if (found == null)
        {
            fn_detach_from_wall();
            return;
        }

        wall_current = found;
        wall_normal = best_hit.normal;
        wall_contact_distance = best_hit.distance;

        // Конвеєр везе вниз, а гравець вже стоїть на землі - далі їхати нікуди.
        if (is_grounded && found.fn_get_world_velocity(wall_normal).y < -0.01f)
        {
            fn_detach_from_wall();
        }
    }

    private void fn_wall_movement()
    {
        // Тіло повертається обличчям до стіни (камера на це не впливає).
        Vector3 flat_into_wall = new Vector3(-wall_normal.x, 0f, -wall_normal.z);
        if (flat_into_wall.sqrMagnitude > 0.0001f)
        {
            float wall_yaw = Mathf.Atan2(flat_into_wall.x, flat_into_wall.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, wall_yaw, 0f), body_turn_speed * Time.deltaTime);
        }

        vertical_velocity = 0f;
        inherited_velocity = Vector3.zero;
        super_sprint_inertia = Vector3.zero;
        last_move_dir = Vector3.zero;

        current_horizontal_speed = 0f;
        local_velocity_x = 0f;
        local_velocity_z = 0f;

        Vector3 conveyor_velocity = wall_current != null ? wall_current.fn_get_world_velocity(wall_normal) : Vector3.zero;

        // Підтягуємо до стіни, якщо зазор більший за потрібний (але НІКОЛИ не відштовхуємо).
        float gap_error = wall_contact_distance - (controller.radius + wall_stick_distance);
        float pull = Mathf.Clamp(gap_error, 0f, wall_snap_speed * Time.deltaTime);

        controller.Move(conveyor_velocity * Time.deltaTime - wall_normal * pull);
    }

    // Відскок: звичайний стрибок вгору + інерція стіни (is_inertial / inertia_force
    // на scr_WALL_CONVEYOR). Сила інерції не залежить від швидкості конвеєра.
    private void fn_jump_off_wall()
    {
        Vector3 inertia_velocity = wall_current != null ? wall_current.fn_get_inertia_velocity(wall_normal) : Vector3.zero;

        // Ця стіна не приклеює гравця знову, поки не мине її timer_stick_reload.
        if (wall_current != null) wall_current.fn_start_stick_reload();

        fn_detach_from_wall();

        vertical_velocity = jump_force + inertia_velocity.y;
        inherited_velocity = new Vector3(inertia_velocity.x, 0f, inertia_velocity.z);

        is_double_jump_ready = true;
        is_time_limited_double_jump = false;
    }

    ///////////////////// 🔸 ТРОС (ZIP LINE) 🔸 /////////////////////
    // Зачеплення: хоч одна з трьох точок осі капсули (верх, центр, низ) ближче до кривої, ніж радіус капсули + grab_radius.
    private void fn_try_grab_zipline()
    {
        if (scr_ZIPLINE.all_ziplines.Count == 0) return;

        Vector3 center = transform.TransformPoint(controller.center);
        float half = Mathf.Max(controller.height * 0.5f - controller.radius, 0f);
        Vector3 point_top = center + Vector3.up * half;
        Vector3 point_bottom = center - Vector3.up * half;

        scr_ZIPLINE best_zip = null;
        float best_distance = float.MaxValue;
        float best_along = 0f;

        foreach (scr_ZIPLINE zip in scr_ZIPLINE.all_ziplines)
        {
            if (zip == null || !zip.fn_can_grab()) continue;

            float reach = controller.radius + zip.grab_radius;

            // Швидка відсічка за габаритами троса.
            float quick_reach = half + reach;
            if (zip.fn_bounds_sqr_distance(center) > quick_reach * quick_reach) continue;

            for (int k = 0; k < 3; k++)
            {
                Vector3 p = k == 0 ? point_top : (k == 1 ? center : point_bottom);
                float d = zip.fn_get_nearest(p, out float along);

                if (d <= reach && d < best_distance)
                {
                    best_zip = zip;
                    best_distance = d;
                    best_along = along;
                }
            }
        }

        if (best_zip != null) fn_attach_to_zipline(best_zip, best_along);
    }

    private void fn_attach_to_zipline(scr_ZIPLINE zip, float distance_along)
    {
        is_on_zipline = true;
        zip_current = zip;
        zip_distance = distance_along;
        zip_roll_angle = 0f;
        zip_yaw = transform.eulerAngles.y;
        zip_attach_timer = zip_attach_time;

        vertical_velocity = 0f;
        inherited_velocity = Vector3.zero;
        super_sprint_inertia = Vector3.zero;

        // Зачеплення скасовує супер-спринт і ривок.
        fn_deactivate_super_sprint(false);
        fn_end_air_dash();

        is_grounded = false;
        ungrounded_frame_count = ungrounded_frame_threshold;

        // Двійний стрибок після зіскоку доступний.
        is_double_jump_ready = true;
        is_time_limited_double_jump = false;
    }

    private void fn_detach_from_zipline()
    {
        if (!is_on_zipline) return;

        if (zip_current != null) zip_current.fn_start_reload();

        is_on_zipline = false;
        zip_current = null;

        // Повертаємо тіло рівно (без нахилу/обертання навколо троса).
        transform.rotation = Quaternion.Euler(0f, zip_yaw, 0f);
    }

    // Зіскок: звичайний стрибок вгору, БЕЗ інерції. Далі все як після стрибка з землі.
    private void fn_jump_off_zipline()
    {
        fn_detach_from_zipline();

        vertical_velocity = jump_force;
        inherited_velocity = Vector3.zero;
        super_sprint_inertia = Vector3.zero;

        is_double_jump_ready = true;
        is_time_limited_double_jump = true;
    }

    private void fn_zipline_movement()
    {
        if (zip_current == null)
        {
            fn_detach_from_zipline();
            return;
        }

        bool is_input_allowed = !scr_GAME_MANAGER.is_move_locked;

        // X - перемикає точку кріплення (руки / ноги) одразу, без анімації переходу.
        if (is_input_allowed && Keyboard.current.xKey.wasPressedThisFrame)
        {
            is_zip_grip_hands = !is_zip_grip_hands;
        }

        // A/D - обертання тіла навколо троса (маятник). Працює і в режимі шутера (RMB):
        // там напрямок тіла (курс) іде за камерою, а обертання навколо троса додається зверху.
        if (is_input_allowed)
        {
            float roll_input = 0f;
            if (Keyboard.current.aKey.isPressed) roll_input += 1f; // проти годинникової (дивимось по ходу руху)
            if (Keyboard.current.dKey.isPressed) roll_input -= 1f; // за годинниковою

            float invert = is_zip_roll_inverted ? -1f : 1f;
            float roll_limit = Mathf.Max(zip_roll_limit, 0f);
            zip_roll_angle = Mathf.Clamp(zip_roll_angle + roll_input * invert * zip_roll_speed * Time.deltaTime, -roll_limit, roll_limit);
        }

        // Рух вздовж троса з постійною швидкістю.
        float direction_sign = zip_current.is_reversed ? -1f : 1f;
        zip_distance += direction_sign * zip_current.speed_zipline * Time.deltaTime;

        // Кінець троса - відпускаємо (гравець падає без інерції).
        if (zip_distance <= 0f || zip_distance >= zip_current.Length)
        {
            fn_detach_from_zipline();
            return;
        }

        Vector3 rope_position = zip_current.fn_get_point_at(zip_distance, out Vector3 tangent);
        Vector3 travel_dir = tangent * direction_sign;

        // Напрямок тіла: за ходом руху, а в режимі шутера - за камерою.
        if (is_yaw_forced)
        {
            zip_yaw = target_yaw;
        }
        else
        {
            Vector3 flat = new Vector3(travel_dir.x, 0f, travel_dir.z);
            if (flat.sqrMagnitude > 0.0001f) zip_yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
        }

        // Обертання навколо троса (вісь = напрямок руху) поверх звичайного повороту "за курсом".
        Quaternion target_rotation = Quaternion.AngleAxis(zip_roll_angle, travel_dir) * Quaternion.Euler(0f, zip_yaw, 0f);

        // Обрана точка кріплення має опинитись на тросі.
        Transform joint = is_zip_grip_hands ? zip_joint_hands : zip_joint_feet;
        Vector3 joint_local = joint != null
            ? joint.localPosition
            : (is_zip_grip_hands ? new Vector3(0f, controller.height, 0f) : Vector3.zero);
        Vector3 target_position = rope_position - target_rotation * joint_local;

        // Плавне підтягування на початку зачеплення.
        float blend = zip_attach_timer > 0f ? Mathf.Clamp01(Time.deltaTime / zip_attach_timer) : 1f;
        if (zip_attach_timer > 0f) zip_attach_timer -= Time.deltaTime;

        transform.rotation = Quaternion.Slerp(transform.rotation, target_rotation, blend);
        Vector3 desired_position = Vector3.Lerp(transform.position, target_position, blend);

        // Скидаємо значення для Animator (на тросі гравець "стоїть" відносно власного руху).
        vertical_velocity = 0f;
        current_horizontal_speed = 0f;
        local_velocity_x = 0f;
        local_velocity_z = 0f;
        last_move_dir = Vector3.zero;

        // Рухаємось через CharacterController - так працюють колізії з перешкодами.
        CollisionFlags flags = controller.Move(desired_position - transform.position);

        // Перешкода (стіна, стеля, земля): тіло не дістається потрібної точки - відпускаємо.
        if (zip_attach_timer <= 0f && flags != CollisionFlags.None)
        {
            if ((target_position - transform.position).magnitude > zip_blocked_distance)
            {
                fn_detach_from_zipline();
            }
        }
    }

    ///////////////////// 🔸 ОРБ (ORB) 🔸 /////////////////////
    // Відстань від точки до відрізка (осі капсули).
    private static float fn_distance_point_to_segment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float length_sqr = ab.sqrMagnitude;
        float t = length_sqr > 0.000001f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / length_sqr) : 0f;
        return Vector3.Distance(point, a + ab * t);
    }

    // Захоплення: вісь капсули ближче до центру орба, ніж (радіус орба + радіус капсули).
    private void fn_try_capture_orb()
    {
        if (scr_ORB.all_orbs.Count == 0) return;

        Vector3 center = transform.TransformPoint(controller.center);
        float half = Mathf.Max(controller.height * 0.5f - controller.radius, 0f);
        Vector3 axis_top = center + Vector3.up * half;
        Vector3 axis_bottom = center - Vector3.up * half;

        scr_ORB best_orb = null;
        float best_distance = float.MaxValue;

        foreach (scr_ORB orb in scr_ORB.all_orbs)
        {
            if (orb == null || !orb.fn_can_capture()) continue;

            float distance = fn_distance_point_to_segment(orb.fn_get_center(), axis_top, axis_bottom);
            float reach = orb.fn_get_radius() + controller.radius;

            if (distance <= reach && distance < best_distance)
            {
                best_orb = orb;
                best_distance = distance;
            }
        }

        if (best_orb != null) fn_attach_to_orb(best_orb);
    }

    private void fn_attach_to_orb(scr_ORB orb)
    {
        // З якого б стану не прийшли (земля, повітря, стіна, трос) - решту скидаємо.
        fn_detach_from_wall();
        fn_detach_from_zipline();
        fn_deactivate_super_sprint(false);
        fn_end_air_dash();

        is_in_orb = true;
        orb_current = orb;
        orb_timer = orb.timeout;
        orb_attach_timer = orb_attach_time;

        vertical_velocity = 0f;
        inherited_velocity = Vector3.zero;
        super_sprint_inertia = Vector3.zero;

        is_grounded = false;
        ungrounded_frame_count = ungrounded_frame_threshold;
    }

    private void fn_exit_orb_state()
    {
        is_in_orb = false;
        orb_current = null;
    }

    private void fn_orb_movement()
    {
        if (orb_current == null)
        {
            fn_exit_orb_state();
            return;
        }

        // Таймаут: гравець не запустився - випадає без запуску.
        orb_timer -= Time.deltaTime;
        if (orb_timer <= 0f)
        {
            orb_current.fn_start_reload();
            fn_exit_orb_upright(transform.forward);
            vertical_velocity = 0f;
            return;
        }

        // 1) Орієнтація тіла.
        if (orb_current.orb_type == scr_ORB.OrbType.Pivot)
        {
            // Pivot: тіло вирівнюється за напрямком камери (з нахилом вгору/вниз).
            // Цей напрямок тіла і є напрямком запуску.
            Vector3 look = camera_look_dir.sqrMagnitude > 0.0001f ? camera_look_dir.normalized : transform.forward;
            Vector3 up_hint = Mathf.Abs(look.y) > 0.999f ? Vector3.forward : Vector3.up;
            Quaternion aim_rotation = Quaternion.LookRotation(look, up_hint);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, aim_rotation, orb_pivot_turn_speed * Time.deltaTime);
        }
        else
        {
            // Launch: тіло дивиться в бік запуску (по горизонталі).
            Vector3 face_dir = orb_current.fn_get_launch_direction(transform.forward);
            face_dir.y = 0f;
            fn_apply_rotation(face_dir, face_dir.sqrMagnitude > 0.0001f);
        }

        // 2) Плавно підтягуємо так, щоб ЦЕНТР капсули опинився в центрі орба.
        Vector3 target_position = orb_current.fn_get_center() - transform.rotation * controller.center;
        float blend = orb_attach_timer > 0f ? Mathf.Clamp01(Time.deltaTime / orb_attach_timer) : 1f;
        if (orb_attach_timer > 0f) orb_attach_timer -= Time.deltaTime;

        // Завмираємо: без гравітації та ходьби (камера і шутер працюють).
        vertical_velocity = 0f;
        current_horizontal_speed = 0f;
        local_velocity_x = 0f;
        local_velocity_z = 0f;
        last_move_dir = Vector3.zero;

        Vector3 desired_position = Vector3.Lerp(transform.position, target_position, blend);
        controller.Move(desired_position - transform.position);

        // 3) Лінія, що показує, куди буде вистрілено гравця.
        fn_update_orb_aim_line(orb_current.fn_get_center(), orb_current.fn_get_launch_direction(transform.forward));
    }

    // Запуск за пробілом: імпульс швидкості power у напрямку орба (Launch - вісь орба,
    // Pivot - напрямок тіла). Далі діє гравітація, горизонтальна частина лишається
    // інерцією (згасає як після відскоку від стіни).
    private void fn_launch_from_orb()
    {
        if (orb_current == null)
        {
            fn_exit_orb_state();
            return;
        }

        Vector3 launch_direction = orb_current.fn_get_launch_direction(transform.forward);
        Vector3 launch_velocity = launch_direction * Mathf.Max(orb_current.power, 0f);

        orb_current.fn_start_reload();
        fn_exit_orb_upright(launch_direction);

        vertical_velocity = launch_velocity.y;
        inherited_velocity = new Vector3(launch_velocity.x, 0f, launch_velocity.z);

        // Подвійний стрибок і ривок після запуску доступні.
        is_double_jump_ready = true;
        is_time_limited_double_jump = false;
    }

    // Вихід з орба: тіло знову рівно (лише поворот за курсом), позиція не "стрибає".
    private void fn_exit_orb_upright(Vector3 heading)
    {
        if (!is_in_orb) return;

        fn_hide_orb_aim_line();

        Vector3 center_before = transform.TransformPoint(controller.center);

        Vector3 flat = new Vector3(heading.x, 0f, heading.z);
        float yaw = flat.sqrMagnitude > 0.0001f ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg : camera_yaw;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Vector3 center_after = transform.TransformPoint(controller.center);
        controller.Move(center_before - center_after);

        fn_exit_orb_state();
    }

    // Проста лінія (LineRenderer, створюється кодом, як трасер зброї) від центру орба в бік запуску.
    private void fn_update_orb_aim_line(Vector3 origin, Vector3 direction)
    {
        if (orb_aim_line == null)
        {
            GameObject line_object = new GameObject("OrbAimLine");
            line_object.transform.SetParent(transform, false);

            orb_aim_line = line_object.AddComponent<LineRenderer>();
            orb_aim_line.material = new Material(Shader.Find("Sprites/Default"));
            orb_aim_line.positionCount = 2;
            orb_aim_line.useWorldSpace = true;
            orb_aim_line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Color end_color = new Color(orb_aim_line_color.r, orb_aim_line_color.g, orb_aim_line_color.b, 0.25f * orb_aim_line_color.a);

        orb_aim_line.startWidth = orb_aim_line_width;
        orb_aim_line.endWidth = orb_aim_line_width;
        orb_aim_line.startColor = orb_aim_line_color;
        orb_aim_line.endColor = end_color;
        orb_aim_line.SetPosition(0, origin);
        orb_aim_line.SetPosition(1, origin + direction.normalized * orb_aim_line_length);
        orb_aim_line.enabled = true;
    }

    private void fn_hide_orb_aim_line()
    {
        if (orb_aim_line != null) orb_aim_line.enabled = false;
    }

    ///////////////////// 🔸 CHECKPOINT 🔸 /////////////////////
    public void fn_set_checkpoint(Vector3 position)
    {
        if (scr_GAME_MANAGER.box_scr_game_manager != null)
        {
            scr_GAME_MANAGER.box_scr_game_manager.fn_set_checkpoint(position);
        }
    }

    public void fn_resp_at_checkpoint()
    {
        vertical_velocity = 0f;

        // Скидаємо стан стіни і троса, щоб після респавну гравець не лишився "приклеєним".
        fn_detach_from_wall();
        fn_detach_from_zipline();
        fn_exit_orb_upright(Vector3.zero);
        wall_reattach_timer = 0f;
        fn_reset_movement_states();

        if (scr_GAME_MANAGER.box_scr_game_manager != null)
        {
            controller.enabled = false;
            transform.position = scr_GAME_MANAGER.box_scr_game_manager.fn_get_checkpoint_position();
            controller.enabled = true;
        }

        is_grounded = false;
    }

    public void fn_player_die()
    {
        if (is_dead) return;

        Debug.Log("[scr_PLAYER] Гравець загинув!");

        if (scr_GAME_MANAGER.box_scr_game_manager != null)
        {
            scr_GAME_MANAGER.box_scr_game_manager.fn_player_died();
        }

        fn_resp_at_checkpoint();

        health = max_health;
        oxygen = max_oxygen;
        stamina = max_stamina;

        if (scr_GAME_MANAGER.box_scr_game_manager != null)
        {
            scr_GAME_MANAGER.box_scr_game_manager.fn_player_respawned();
        }
    }

    ///////////////////// 🔸 UI 🔸 /////////////////////
    private void fn_push_ui_to_game_manager()
    {
        if (scr_GAME_MANAGER.box_scr_game_manager == null) return;

        scr_GAME_MANAGER.box_scr_game_manager.fn_update_hp(health, max_health);
        scr_GAME_MANAGER.box_scr_game_manager.fn_update_oxygen(oxygen, max_oxygen);
        scr_GAME_MANAGER.box_scr_game_manager.fn_update_stamina(stamina, max_stamina);
    }
}
