using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ChargeThrow : MonoBehaviour
{
    [Header("UI References")]
    public Slider qteSlider;
    // public RectTransform targetZone;
    // public RectTransform handle;

    [Header("Settings")]
    public float speed = 1.5f;
    public KeyCode actionKey = KeyCode.Space;
    public bool pingPong = true; // True = bounces back and forth; False = one-way

    [Header("Events")]
    public UnityEvent onSuccess;
    public UnityEvent onFail;

    private bool isActive = false;
    private float timer = 0f;

    public EquipScript equipScript;

    public void StartQTE()
    {
        if (qteSlider == null)
        {
            Debug.LogError("ChargeThrow: qteSlider is not assigned in the Inspector!", this);
            return;
        }
        timer = 0f;
        qteSlider.value = 0f;
        isActive = true;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (!isActive) return;

        timer += Time.deltaTime * speed;

        if (pingPong)
        {
            qteSlider.value = Mathf.PingPong(timer, 1f);
        }
        else
        {
            qteSlider.value = timer;
            if (qteSlider.value >= 1f)
            {
                Fail();
                return;
            }
        }

        if (Mouse.current != null &&  Mouse.current.leftButton.wasReleasedThisFrame)
        {
            CheckPrecision();
        }
    }

    void CheckPrecision()
    {
        isActive = false;
        float precision = Mathf.Abs(qteSlider.value - .5f);
        precision = precision * 2;
        precision = Mathf.Abs(precision - 1);
        Debug.Log(precision);
        equipScript.LaunchHammer(precision);
    }

    void Fail()
    {
        isActive = false;
        Debug.Log("QTE Failed!");
        onFail?.Invoke();
    }
}
