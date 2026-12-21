using System.Collections.Generic;
using UnityEngine;

// Орб (у стилі TRIA.os): сфера, яка захоплює гравця. Гравець завмирає в центрі, і пробіл запускає його.
//  - Launch: запуск у заданому напрямку (локальна вісь "вгору" орба; без повороту - строго вгору).
//  - Pivot: напрямок запуску = куди дивиться камера гравця (повний 3D напрямок).
// Розмір орба = радіус SphereCollider * найбільший Scale (змінюйте Scale). Collider лише задає розмір:
// у Awake він примусово стає trigger, а саме захоплення рахує гравець (scr_PLAYER) за відстанню.
// Використання: GameObject -> 3D Object -> Sphere, прибрати MeshCollider, додати цей скрипт (SphereCollider лишається).
[RequireComponent(typeof(SphereCollider))]
public class scr_ORB : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    public enum OrbType { Launch, Pivot }

    // Реєстр усіх орбів сцени (гравець перебирає його при перевірці захоплення).
    public static readonly List<scr_ORB> all_orbs = new List<scr_ORB>();

    [Header("ОРБ")]
    [Tooltip("Launch = запуск у заданому напрямку (локальна вісь 'вгору' орба). Pivot = запуск у напрямку погляду камери.")]
    public OrbType orb_type = OrbType.Launch;
    [Tooltip("Швидкість запуску, юнітів/сек (для порівняння: звичайний стрибок = 5). Вертикальна частина задає висоту, горизонтальна лишається інерцією в повітрі.")]
    public float power = 14f;
    [Tooltip("Скільки секунд гравець може лишатись усередині орба. Якщо не запустився - випадає без запуску.")]
    public float timeout = 2f;
    [Tooltip("Пауза (сек) після запуску або випадання, поки гравець не може захопитись ЦИМ орбом знову. Інші орби захоплюють одразу.")]
    public float timer_orb_reload = 1f;
    [Tooltip("Вимкнений орб не захоплює гравця.")]
    public bool is_active = true;

    private SphereCollider sphere;
    private float capture_blocked_until = 0f;

    ///////////////////// 🔸 AWAKE / ENABLE 🔸 /////////////////////
    void Reset()
    {
        SphereCollider s = GetComponent<SphereCollider>();
        if (s != null) s.isTrigger = true;
    }

    void Awake()
    {
        sphere = GetComponent<SphereCollider>();
        sphere.isTrigger = true; // орб не повинен фізично блокувати гравця
    }

    void OnEnable()
    {
        if (!all_orbs.Contains(this)) all_orbs.Add(this);
    }

    void OnDisable()
    {
        all_orbs.Remove(this);
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    private SphereCollider fn_get_sphere()
    {
        if (sphere == null) sphere = GetComponent<SphereCollider>();
        return sphere;
    }

    // Центр орба у світових координатах.
    public Vector3 fn_get_center()
    {
        return transform.TransformPoint(fn_get_sphere().center);
    }

    // Радіус орба у світових координатах (з урахуванням Scale).
    public float fn_get_radius()
    {
        Vector3 s = transform.lossyScale;
        float max_scale = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
        return fn_get_sphere().radius * max_scale;
    }

    // Чи може орб зараз захопити гравця (активний, минула пауза).
    public bool fn_can_capture()
    {
        return is_active && Time.time >= capture_blocked_until;
    }

    // Запускає паузу повторного захоплення (гравець викликає при запуску або випадінні).
    public void fn_start_reload()
    {
        capture_blocked_until = Time.time + Mathf.Max(timer_orb_reload, 0f);
    }

    // Напрямок запуску: Launch - вісь "вгору" орба, Pivot - напрямок погляду камери (look_direction).
    public Vector3 fn_get_launch_direction(Vector3 look_direction)
    {
        Vector3 dir = orb_type == OrbType.Pivot ? look_direction : transform.up;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
    }

    ///////////////////// 🔸 ГІЗМО 🔸 /////////////////////
    // Launch: ЖОВТА сфера і стрілка напрямку запуску. Pivot: ПУРПУРОВА сфера (напрямок задає камера).
    void OnDrawGizmos()
    {
        SphereCollider s = fn_get_sphere();
        if (s == null) return;

        Vector3 center = fn_get_center();
        float radius = fn_get_radius();

        if (orb_type == OrbType.Launch)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(center, radius);

            Vector3 end = center + transform.up * (radius + 0.75f);
            Gizmos.DrawLine(center, end);
            Gizmos.DrawWireSphere(end, 0.15f);
        }
        else
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(center, radius);
        }
    }
}
