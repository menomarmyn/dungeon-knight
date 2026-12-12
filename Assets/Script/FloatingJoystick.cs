using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

// Финал (Tamerlan, по итогам теста на телефонах): плавающий джойстик, как в мобильных играх.
// Касание в любом месте левой части экрана (JoystickZone) ставит джойстик под палец.
// Палец можно увести за круг и даже за край зоны — джойстик продолжает работать, пока палец на экране.
// Значение уходит в виртуальный геймпад <Gamepad>/leftStick, поэтому Player2D и действие Move не менялись.
public class FloatingJoystick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
{
    [InputControl(layout = "Vector2")]
    [SerializeField] private string m_ControlPath = "<Gamepad>/leftStick";
    protected override string controlPathInternal
    {
        get => m_ControlPath;
        set => m_ControlPath = value;
    }

    public RectTransform stickBase;          // Круг-основа (Joystick). Pivot — по центру.
    public RectTransform knob;               // Ручка (Knob) внутри основы.
    public float radius = 110f;              // На сколько единиц Canvas уходит ручка от центра.
    [Range(0f, 0.5f)] public float deadZone = 0.12f; // Маленькие сдвиги пальца не двигают героя.

    private const int NoPointer = int.MinValue;
    private int pointerId = NoPointer;       // Палец, который держит джойстик (второй палец его не отнимет).
    private Vector2 homePos;                 // Где джойстик стоит, когда его не трогают.

    void Awake()
    {
        if (stickBase != null)
            homePos = stickBase.anchoredPosition;
    }

    // Без порога: ручка двигается сразу, а не после 10 пикселей.
    public void OnInitializePotentialDrag(PointerEventData e)
    {
        e.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (pointerId != NoPointer || stickBase == null)
            return;
        pointerId = e.pointerId;
        // Ставим основу джойстика прямо под палец.
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)stickBase.parent, e.position, e.pressEventCamera, out Vector3 world))
            stickBase.position = world;
        Move(e);
    }

    // Drag приходит этому объекту, даже когда палец ушёл за круг и за зону.
    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId == pointerId)
            Move(e);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId == pointerId)
            Release();
    }

    void Move(PointerEventData e)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(stickBase, e.position, e.pressEventCamera, out Vector2 local))
            return;
        Vector2 offset = Vector2.ClampMagnitude(local, radius); // Ручка не выходит за круг.
        if (knob != null)
            knob.anchoredPosition = offset;
        Vector2 value = offset / radius;
        if (value.magnitude < deadZone)
            value = Vector2.zero;
        SendValueToControl(value);
    }

    void Release()
    {
        pointerId = NoPointer;
        if (knob != null)
            knob.anchoredPosition = Vector2.zero;
        if (stickBase != null)
            stickBase.anchoredPosition = homePos;   // Джойстик возвращается на место.
        SendValueToControl(Vector2.zero);
    }

    protected override void OnDisable()
    {
        if (pointerId != NoPointer)
            Release();
        base.OnDisable();
    }
}
