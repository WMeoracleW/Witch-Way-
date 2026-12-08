using UnityEngine;

public class BoxController : MonoBehaviour
{
    [Header("Obstacles")]
    public LayerMask obstacleLayer;

    [Header("Cauldron Type")]
    public bool isHoleFiller = false;
    public bool HasFilledHole { get; private set; }

    [Header("Goal")]
    public LayerMask goalLayer;
    public bool IsOnGoal = false;
    public bool mustReachGoal = true;
    public int colorID = 0;

    [Header("Hole Mechanic")]
    public LayerMask holeLayer;
    public Sprite filledHoleSprite;

    private GameManager gameManager;
    private SpriteRenderer spriteRenderer;
    private Collider2D boxCollider;
    private Color originalColor;
    private GameObject coveredHole;

    public struct UndoState
    {
        public Vector3 Position;
        public bool IsOnGoal;
        public bool MustReachGoal;
        public bool HasFilledHole;
        public bool ColliderEnabled;
        public Sprite Sprite;
        public Color Color;
        public int SortingOrder;
        public GameObject CoveredHole;
    }

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        boxCollider = GetComponent<Collider2D>();
        originalColor = spriteRenderer.color;

        gameManager = FindFirstObjectByType<GameManager>();

        CheckGoal(false);
    }

    public UndoState CaptureUndoState()
    {
        return new UndoState
        {
            Position = transform.position,
            IsOnGoal = IsOnGoal,
            MustReachGoal = mustReachGoal,
            HasFilledHole = HasFilledHole,
            ColliderEnabled = boxCollider.enabled,
            Sprite = spriteRenderer.sprite,
            Color = spriteRenderer.color,
            SortingOrder = spriteRenderer.sortingOrder,
            CoveredHole = coveredHole
        };
    }

    public void RestoreUndoState(UndoState state)
    {
        if (coveredHole != null && coveredHole != state.CoveredHole)
            coveredHole.SetActive(true);

        coveredHole = state.CoveredHole;
        transform.position = state.Position;
        IsOnGoal = state.IsOnGoal;
        mustReachGoal = state.MustReachGoal;
        HasFilledHole = state.HasFilledHole;
        boxCollider.enabled = state.ColliderEnabled;
        spriteRenderer.sprite = state.Sprite;
        spriteRenderer.color = state.Color;
        spriteRenderer.sortingOrder = state.SortingOrder;
    }

    public bool TryPush(Vector3 direction)
    {
        if (HasFilledHole)
            return false;

        Vector3 targetPosition = transform.position + direction;

        Collider2D hitObstacle = Physics2D.OverlapCircle(
            targetPosition, 0.2f, obstacleLayer
        );

        if (hitObstacle != null)
            return false;

        Collider2D hitHole = Physics2D.OverlapCircle(
            targetPosition, 0.2f, holeLayer
        );

        if (hitHole != null && !isHoleFiller)
            return false;

        transform.position = targetPosition;

        if (hitHole != null)
        {
            FillHole(hitHole);
            return true;
        }

        CheckGoal(true);
        return true;
    }

    private void FillHole(Collider2D hole)
    {
        HasFilledHole = true;
        IsOnGoal = false;
        mustReachGoal = false;

        if (gameManager != null)
        {
            gameManager.PlaySFX(gameManager.filledHoleSound);
        }

        // Keep the same hole available for Undo.
        coveredHole = hole.gameObject;
        coveredHole.SetActive(false);

        boxCollider.enabled = false;
        spriteRenderer.sortingOrder = 1;

        if (filledHoleSprite != null)
        {
            spriteRenderer.sprite = filledHoleSprite;
            spriteRenderer.color = Color.white;
        }
        else
        {
            spriteRenderer.color = new Color(0.45f, 0.45f, 0.45f);
        }
    }

    private void CheckGoal(bool playAudio)
    {
       
        if (isHoleFiller)
        {
            IsOnGoal = false;
            spriteRenderer.color = originalColor;
            return;
        }

        Collider2D hitGoal = Physics2D.OverlapCircle(
            transform.position, 0.2f, goalLayer
        );

        if (hitGoal != null)
        {
            Goal goalScript = hitGoal.GetComponent<Goal>();

            if (goalScript != null && goalScript.colorID == colorID)
            {
                if (!IsOnGoal && playAudio && gameManager != null)
                {
                    gameManager.PlaySFX(gameManager.goalSound);
                }

                IsOnGoal = true;

                
                spriteRenderer.color = originalColor;
                return;
            }
        }

        IsOnGoal = false;
        spriteRenderer.color = originalColor;
    }
}
