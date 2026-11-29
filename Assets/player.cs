using System.Collections;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
public class Player : Entity
{

    [SerializeField] private Volume _damageVolume;
    const float DAMAGE_EFFECT_DURATION = 0.5f;
    const float DAMAGE_EFFECT_INTENSITY = 0.33f;
    private const float ATTACK_RANGE = 2f;
    private const float ATTACK_HALF_CONE = 30f;
    private const int AIM_CONE_SEGMENTS = 24;
    [SerializeField] private LineRenderer _aimLine;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private LayerMask _enemyLayer;
    [SerializeField] private float _jumpForce;
    [SerializeField] private Image _attackBar;
    private float _cooldown = 0f;
    private const float MAX_COOLDOWN = 0.5f;
    private Vector2 _moveInput;
    private Vector2 _playerPos;
    private Vignette _vignette;
    private Coroutine _damageEffectCoroutine;
    const float BLINK_INTERVAL = 0.05f;
    private SpriteRenderer _spriteRenderer;
    private const float INVINCIBILITY_DURATION = 0.5f;

    public bool IsInvincible { get; private set; }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _playerPos = transform.position;
        _damageVolume.profile.TryGet<Vignette>(out _vignette);
        _aimLine.useWorldSpace = true;
        _aimLine.loop = false;
        _aimLine.positionCount = AIM_CONE_SEGMENTS + 3;
    }
    void Start()
    {

    }

    // Update is called once per frame
    protected override void Update()
    {


        base.Update();
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SceneManager.TogglePause();
        }
        if (_cooldown > 0f)
        {
            _attackBar.fillAmount = Mathf.Clamp01(_cooldown / MAX_COOLDOWN);
            _cooldown -= Time.deltaTime;
        }
        else
        {
            _attackBar.fillAmount = 0f;
        }
        transform.Translate(_moveInput * Time.deltaTime * 20);
        if (Keyboard.current.wKey.wasPressedThisFrame && IsGrounded())
        {
            Debug.Log("jump");
            rb.linearVelocityY = _jumpForce;
        }
        if (Keyboard.current.aKey.isPressed)
        {
            if (IsGrounded() == true || _cooldown <= 0f)
            {
                rb.linearVelocityX = -4;
            }
        }
        if (Keyboard.current.dKey.isPressed)
        {
            if (IsGrounded() == true || _cooldown <= 0f)
            {
                rb.linearVelocityX = 4;
            }
        }
        if ((Keyboard.current.aKey.isPressed && Keyboard.current.dKey.isPressed) || (Keyboard.current.aKey.isPressed == false && Keyboard.current.dKey.isPressed == false))
        {
            if (IsGrounded() == true)
            {
                rb.linearVelocityX = 0;
            }
        }
        if (Mouse.current.leftButton.wasPressedThisFrame && _cooldown <= 0f)
        {
            _cooldown = MAX_COOLDOWN;
            Attack();
        }
        DrawAimLine();
    }
    private void DrawAimLine()
    {
        Vector2 aimDirection = GetAimDirection();
        Vector3 origin = transform.position;
        _aimLine.SetPosition(0, origin);
        for (int i = 1; i <= AIM_CONE_SEGMENTS + 1; i++)
        {
            float angle = Mathf.Lerp(-ATTACK_HALF_CONE, ATTACK_HALF_CONE, (float)(i - 1)/(AIM_CONE_SEGMENTS));
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * aimDirection;
            _aimLine.SetPosition(i, origin + (Vector3)direction * ATTACK_RANGE);
        }
        _aimLine.SetPosition(AIM_CONE_SEGMENTS + 2, origin);
    }
    protected override void Respawn()
    {
        transform.position = _playerPos;
        rb.linearVelocity = Vector2.zero;

    }
    private Vector2 GetAimDirection()
    {
        Vector3 mouseScreenPosition = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPosition = UnityEngine.Camera.main.ScreenToWorldPoint(new Vector3(mouseScreenPosition.x, mouseScreenPosition.y, -UnityEngine.Camera.main.transform.position.z));
        return (mouseWorldPosition - transform.position).normalized;
    }
    private void Attack()
    {
        Vector2 aimDirection = GetAimDirection();
       
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, ATTACK_RANGE, _enemyLayer);
        foreach (Collider2D enemy in enemies)
        {
            Vector2 enemyDirection = (enemy.bounds.center - transform.position).normalized;
            if (Vector2.Angle(aimDirection, enemyDirection) <= ATTACK_HALF_CONE)
            {
                enemy.GetComponent<Enemy>().Damage();
            }
        }

        Collider2D[] maps = Physics2D.OverlapBoxAll(transform.position, new Vector2(2.5f, 1.4f), 0f, _groundLayer);
        foreach (Collider2D map in maps)
        {
            if (map != null && !IsGrounded())
            {
                Vector2 groundDirection = ((Vector2)transform.position - map.ClosestPoint(transform.position)).normalized;
                if (Vector2.Angle(aimDirection, groundDirection) <= ATTACK_HALF_CONE)
                {
                    continue;
                }

                float horizontalDirection = transform.position.x - map.bounds.center.x;
                Vector2 direction = new Vector2(horizontalDirection, 15f).normalized;
                rb.AddForce(direction * 8f, ForceMode2D.Impulse);
                rb.linearVelocityY += 8f;
                break;
            }
        }


    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, ATTACK_RANGE);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireCube(transform.position, new Vector2(2.5f, 1.4f));
    }
    private bool IsGrounded()
    {
        return Physics2D.OverlapCapsule(_groundCheck.position, new Vector2(0.999f, 0.01f), CapsuleDirection2D.Horizontal, 0f, _groundLayer) || Physics2D.OverlapCapsule(_groundCheck.position, new Vector2(0.999f, 0.01f), CapsuleDirection2D.Horizontal, 0f, _enemyLayer);
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        OnDeath();
    }
    protected override void DamageBehavior()
    {
        if (IsInvincible) return;
        _health -= 10;
        rb.linearVelocity = new Vector2(0, 10);
        Debug.Log(_health);
        if (_damageEffectCoroutine != null)
        {
            StopCoroutine(_damageEffectCoroutine);
        }
        _damageEffectCoroutine = StartCoroutine(DamageEffect());
        if (!IsInvincible) StartCoroutine(BlinkEffect());
    }
    private IEnumerator DamageEffect()
    {
        _vignette.intensity.value = DAMAGE_EFFECT_INTENSITY;
        float elapsedTime = 0f;
        while (elapsedTime < DAMAGE_EFFECT_DURATION)
        {
            elapsedTime += Time.deltaTime;
            _vignette.intensity.value = Mathf.Lerp(DAMAGE_EFFECT_INTENSITY, 0f, Mathf.Clamp01(elapsedTime / DAMAGE_EFFECT_DURATION));
            yield return null;
        }
    }
    private IEnumerator BlinkEffect()
    {
        IsInvincible = true;
        float elapsedTime = 0f;
        Color originalColor = _spriteRenderer.color;
        while (elapsedTime < INVINCIBILITY_DURATION)
        {
            float alpha = Mathf.PingPong(elapsedTime / BLINK_INTERVAL, 1f);
            _spriteRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, Mathf.Lerp(0.5f, 1f, alpha));
            yield return new WaitForSeconds(BLINK_INTERVAL);
            elapsedTime += BLINK_INTERVAL;
        }
        _spriteRenderer.enabled = true;
        IsInvincible = false;
    }


}