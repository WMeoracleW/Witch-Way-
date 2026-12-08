using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [Header("Collision layer")]
    public LayerMask wallLayer; 
    public LayerMask boxLayer;

     [Header("Idle Sprites")]
    public Sprite idleUp;
    public Sprite idleDown;
    public Sprite idleLeft;
    public Sprite idleRight;

    [Header("Idle Bobbing Sprites")]
    public Sprite idleBobUp;
    public Sprite idleBobDown;
    public Sprite idleBobLeft;
    public Sprite idleBobRight;
    [Min(0.05f)] public float idleAnimInterval = 0.35f;

    [Header("Push Sprites")]
    public Sprite pushUp;
    public Sprite pushDown;
    public Sprite pushLeft;
    public Sprite pushRight;

    [Header("Push Pose")]
    [Min(0.01f)] public float pushPoseDuration = 0.2f;
    private GameManager gameManager;

    private SpriteRenderer spriteRenderer;

    private Vector3 facingDirection = Vector3.down;
    private float pushPoseTimer;

    private float idleAnimTimer;

    void Awake()
    {
        gameManager = FindFirstObjectByType<GameManager>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        UpdateSprite();
    }

    void Update()
    {   
        if(Time.timeScale == 0f)
        {
            return; 
            
        }

        pushPoseTimer = Mathf.Max(0f, pushPoseTimer - Time.deltaTime);
        idleAnimTimer += Time.deltaTime;
        
        Vector3 moveDirection = Vector3.zero;

        
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            moveDirection = Vector3.up;    
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            moveDirection = Vector3.down; 
        }
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            moveDirection = Vector3.left; 
        }
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            moveDirection = Vector3.right; 
        }

        
        if (moveDirection != Vector3.zero)
        {
            Vector3 previousFacing = facingDirection;
            facingDirection = moveDirection;
            pushPoseTimer = 0f;
            idleAnimTimer = 0f;

            TryMove(moveDirection, previousFacing);
        }

        UpdateSprite();
    }

    
    void TryMove(Vector3 direction, Vector3 previousFacing)
    {
        GameBoosters boosters = GameBoosters.Current;
        Physics2D.SyncTransforms();

        Vector3 previousPosition = transform.position;
        Vector3 targetPosition = previousPosition + direction;
        Collider2D hitWall = Physics2D.OverlapCircle(targetPosition, 0.2f, wallLayer);
        if (hitWall != null)
            return;

        BoxController box = null;
        BoxController.UndoState previousBoxState = default;

        Collider2D hitBox = Physics2D.OverlapCircle(targetPosition, 0.2f, boxLayer);
        if (hitBox != null)
        {
            box = hitBox.GetComponent<BoxController>();
            if (box == null)
                return;

            if (boosters != null)
                previousBoxState = box.CaptureUndoState();

            if (!box.TryPush(direction))
                return;

            pushPoseTimer = pushPoseDuration;
        }

        transform.position = targetPosition;

        if (boosters != null)
            boosters.RecordMove(this, previousPosition, previousFacing, box, previousBoxState);

        if (gameManager != null)
        {
            gameManager.PlaySFX(box != null ? gameManager.pushSound : gameManager.moveSound);
            gameManager.CheckWinCondition();
        }
    }

    public void RestoreUndoPosition(Vector3 position, Vector3 facing)
    {
        transform.position = position;
        facingDirection = facing;
        pushPoseTimer = 0f;
        UpdateSprite();
    }

    void UpdateSprite()
    {
        Sprite idleSprite;
        Sprite idleBobSprite;
        Sprite pushSprite;

        if (facingDirection == Vector3.up)
        {
            idleSprite = idleUp;
            idleBobSprite = idleBobUp;
            pushSprite = pushUp;
        }
        else if (facingDirection == Vector3.left)
        {
            idleSprite = idleLeft;
            idleBobSprite = idleBobLeft;
            pushSprite = pushLeft;
        }
        else if (facingDirection == Vector3.right)
        {
            idleSprite = idleRight;
            idleBobSprite = idleBobRight;
            pushSprite = pushRight;
        }
        else
        {
            idleSprite = idleDown;
            idleBobSprite = idleBobDown;
            pushSprite = pushDown;
        }

        bool useBobFrame = Mathf.FloorToInt(idleAnimTimer / idleAnimInterval) % 2 == 1;
        Sprite currentIdle = (useBobFrame && idleBobSprite != null) ? idleBobSprite : idleSprite;

        Sprite selectedSprite =
            pushPoseTimer > 0f && pushSprite != null
                ? pushSprite
                : currentIdle;

        if (selectedSprite != null)
            spriteRenderer.sprite = selectedSprite;
    }

}
