using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    // SerializeField means i can see it in the inspector even if its private
    [SerializeField] private Health health;
    [SerializeField] private Slider slider;
    [SerializeField] private float smoothSpeed = 8f;

    private float current = 1f;
    private float target = 1f;

    private void Awake()
    {
        // if i forgot to drag in a slider, look for one on this object
        if (slider == null)
            slider = GetComponent<Slider>();

        // if there is no health, find the player by the tag and get it from there
        if (health == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                health = player.GetComponent<Health>();
        }
    }

    // when turned on, start listening for health changes
    private void OnEnable()
    {
        if (health != null)
            health.OnHealthChanged += HandleHealthChanged;
    }

    // when turned off, stop listening again
    private void OnDisable()
    {
        if (health != null)
            health.OnHealthChanged -= HandleHealthChanged;
    }

    private void Start()
    {

        slider.minValue = 0f;
        slider.maxValue = 1f;

        // set the bar to the right amount from the start so it doesnt slide
        current = target = health.HealthPercent;
        SliderChange();
    }

    private void HandleHealthChanged(object source, float oldHealth, float newHealth)
    {
        // only change the target, Update moves the bar there
        target = health.HealthPercent;
    }

    private void Update()
    {
        if (slider == null) return;

        // Lerp moves current a little closer to target each frame so it looks smooth
        current = Mathf.Lerp(current, target, smoothSpeed * Time.deltaTime);
        SliderChange();
    }

    // SliderChange is my own function that puts current on the slider, so the bar actually changes
    private void SliderChange()
    {
        slider.value = Mathf.Clamp01(current); // Clamp01 keeps it between 0 and 1
    }
}