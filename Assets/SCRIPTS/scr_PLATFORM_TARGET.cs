using UnityEngine;

// Вішається на дочірній об'єкт target платформи (кінцева точка). НЕОБОВ'ЯЗКОВИЙ, але рекомендований:
// задає вигляд кінцевої точки і в редакторі (гізмо-сфера + підпис), і в грі (маркер, який створює scr_MOVING_PLATFORM).
// Без цього скрипта scr_MOVING_PLATFORM малює кінцеву точку сам, за власними полями end_marker_*.
public class scr_PLATFORM_TARGET : MonoBehaviour
{
    [Header("КІНЦЕВА ТОЧКА")]
    [Tooltip("Радіус сфери в світових юнітах (в редакторі гізмо, у грі маркер діаметром radius * 2).")]
    public float radius = 0.3f;
    [Tooltip("Колір сфери: зелений. Альфа < 1 робить сферу напівпрозорою.")]
    public Color color = new Color(0f, 1f, 0f, 0.6f);
    [Tooltip("Підпис з назвою об'єкта над сферою (лише в редакторі).")]
    public bool is_label_visible = true;

#if UNITY_EDITOR
    // Гізмо видно в обох режимах редактора: і в розробці, і під час Play (Scene-вікно; в Game-вікні - якщо ввімкнено кнопку Gizmos).
    void OnDrawGizmos()
    {
        Gizmos.color = color;
        Gizmos.DrawSphere(transform.position, radius);

        if (is_label_visible)
        {
            UnityEditor.Handles.Label(transform.position + Vector3.up * (radius + 0.2f), name);
        }
    }
#endif
}
