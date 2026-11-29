using System.Collections;
using UnityEngine;

public class SlingshotController : MonoBehaviour
{
    [Header("Объекты")]
    public GameObject birdPrefab;
    public Transform launchPoint;

    [Header("Настройки выстрела")]
    public float maxDragDistance = 2f;
    public float launchForce = 12f;
    public float reloadDelay = 1.5f;
    public float maxFlightTime = 8f;        // максимум ждём остановки птицы
    public float stopSpeed = 0.2f;          // ниже этой скорости птица считается остановившейся
    public float launchedBirdLifetime = 2f; // через сколько удалить улетевшую птицу

    [Header("Резинки рогатки")]
    public Transform backBandAnchor;
    public Transform frontBandAnchor;

    public LineRenderer backBand;
    public LineRenderer frontBand;

    [Header("Траектория полёта")]
    public LineRenderer trajectoryLine;

    public int trajectoryPoints = 30;
    public float timeStep = 0.1f;

    private GameObject currentBird;
    private Rigidbody2D birdRb;

    private bool isDragging = false;
    private bool isLaunched = false;

    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;

        if (GameManager.Instance.HasBirds)
            SpawnBird();
    }

    void Update()
    {
        // Игра окончена — рогатка не работает
        if (GameManager.Instance.State != GameState.Playing)
        {
            SetBandsVisible(false);
            if (trajectoryLine != null) trajectoryLine.enabled = false;
            return;
        }

        if (currentBird == null || isLaunched)
        {
            SetBandsVisible(false);
            return;
        }

        SetBandsVisible(true);
        UpdateRubberBands();

        if (!isDragging && trajectoryLine != null)
            trajectoryLine.enabled = false;

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePosition = GetMouseWorldPosition();
            Collider2D hit = Physics2D.OverlapPoint(mousePosition);

            if (hit != null && hit.attachedRigidbody == birdRb)
                isDragging = true;
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            DragBird();
            UpdateRubberBands();
            UpdateTrajectory();
        }

        if (isDragging && Input.GetMouseButtonUp(0))
        {
            ReleaseBird();
        }
    }

    Vector2 GetMouseWorldPosition()
    {
        Vector3 mousePosition = Input.mousePosition;
        mousePosition.z = -mainCamera.transform.position.z;
        return mainCamera.ScreenToWorldPoint(mousePosition);
    }

    void DragBird()
    {
        Vector2 mousePosition = GetMouseWorldPosition();
        Vector2 direction = mousePosition - (Vector2)launchPoint.position;
        direction = Vector2.ClampMagnitude(direction, maxDragDistance);
        birdRb.position = (Vector2)launchPoint.position + direction;
    }

    void ReleaseBird()
    {
        isDragging = false;
        isLaunched = true;

        if (trajectoryLine != null)
            trajectoryLine.enabled = false;

        Vector2 force = (Vector2)launchPoint.position - birdRb.position;

        birdRb.bodyType = RigidbodyType2D.Dynamic;
        birdRb.AddForce(force * launchForce, ForceMode2D.Impulse);

        SetBandsVisible(false);

        // Списываем заряд
        GameManager.Instance.UseBird();

        // Запоминаем улетевшую птицу и освобождаем рогатку
        GameObject launchedBird = currentBird;
        Rigidbody2D launchedRb = birdRb;
        currentBird = null;
        birdRb = null;

        StartCoroutine(ReloadRoutine(launchedBird, launchedRb));
    }

    // Ждём остановки птицы, затем заряжаем следующую или сообщаем, что заряды кончились
    IEnumerator ReloadRoutine(GameObject launchedBird, Rigidbody2D launchedRb)
    {
        // Даём птице набрать скорость
        yield return new WaitForSeconds(0.5f);

        float timer = 0f;
        while (launchedRb != null && timer < maxFlightTime
               && launchedRb.linearVelocity.magnitude > stopSpeed)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(reloadDelay);

        if (launchedBird != null)
            Destroy(launchedBird, launchedBirdLifetime);

        if (GameManager.Instance.State != GameState.Playing)
            yield break;

        if (GameManager.Instance.HasBirds)
            SpawnBird();
        else
            GameManager.Instance.OnOutOfBirds();
    }

    void SpawnBird()
    {
        currentBird = Instantiate(birdPrefab, launchPoint.position, Quaternion.identity);
        birdRb = currentBird.GetComponent<Rigidbody2D>();

        birdRb.bodyType = RigidbodyType2D.Kinematic;
        birdRb.linearVelocity = Vector2.zero;
        birdRb.angularVelocity = 0f;

        isLaunched = false;
        isDragging = false;

        SetBandsVisible(true);
        UpdateRubberBands();

        if (trajectoryLine != null)
            trajectoryLine.enabled = false;
    }

    void UpdateRubberBands()
    {
        if (currentBird == null || backBand == null || frontBand == null)
            return;

        Vector3 birdPosition = currentBird.transform.position;

        backBand.SetPosition(0, backBandAnchor.position);
        backBand.SetPosition(1, birdPosition);

        frontBand.SetPosition(0, frontBandAnchor.position);
        frontBand.SetPosition(1, birdPosition);
    }

    void SetBandsVisible(bool visible)
    {
        if (backBand != null) backBand.enabled = visible;
        if (frontBand != null) frontBand.enabled = visible;
    }

    void UpdateTrajectory()
    {
        if (trajectoryLine == null || birdRb == null)
            return;

        trajectoryLine.enabled = true;
        trajectoryLine.positionCount = trajectoryPoints;

        Vector2 initialVelocity =
            ((Vector2)launchPoint.position - birdRb.position)
            * launchForce / birdRb.mass;

        for (int i = 0; i < trajectoryPoints; i++)
        {
            float time = i * timeStep;

            Vector2 point =
                birdRb.position
                + initialVelocity * time
                + 0.5f * Physics2D.gravity * birdRb.gravityScale * time * time;

            trajectoryLine.SetPosition(i, point);
        }
    }
}
