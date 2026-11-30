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
    public float maxFlightTime = 8f;
    public float stopSpeed = 0.2f;
    public float launchedBirdLifetime = 2f;

    [Header("Резинки рогатки")]
    public Transform backBandAnchor;
    public Transform frontBandAnchor;

    public LineRenderer backBand;
    public LineRenderer frontBand;

    [Header("Траектория полёта")]
    public GameObject dotPrefab;
    public int trajectoryPoints = 30;
    public float timeStep = 0.05f;
    [Range(0f, 1f)]
    public float lastTrajectoryAlpha = 0.3f; // Прозрачность прошлого следа (0.3 = 30%)

    private GameObject[] dots;
    private GameObject[] lastDots;

    private GameObject currentBird;
    private Rigidbody2D birdRb;

    private bool isDragging = false;
    private bool isLaunched = false;

    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;

        if (dotPrefab != null)
        {
            dots = new GameObject[trajectoryPoints];
            lastDots = new GameObject[trajectoryPoints];
            Vector3 baseScale = dotPrefab.transform.localScale;

            for (int i = 0; i != trajectoryPoints; i++)
            {
                // Вычисляем уменьшение размера от 100% до 20% к концу дуги
                float scaleFactor = 1f - ((float)i / trajectoryPoints) * 0.8f;
                Vector3 dotScale = baseScale * scaleFactor;

                // Текущие яркие точки
                dots[i] = Instantiate(dotPrefab, transform.position, Quaternion.identity);
                dots[i].transform.localScale = dotScale;
                dots[i].SetActive(false);

                // Точки прошлого выстрела (полупрозрачные и такого же размера)
                lastDots[i] = Instantiate(dotPrefab, transform.position, Quaternion.identity);
                lastDots[i].transform.localScale = dotScale;

                SpriteRenderer sr = lastDots[i].GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = lastTrajectoryAlpha;
                    sr.color = c;
                    sr.sortingOrder -= 1;
                }
                lastDots[i].SetActive(false);
            }
        }

        SpawnBird();
    }


    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
        {
            SetBandsVisible(false);
            SetTrajectoryActive(false);
            return;
        }

        if (currentBird == null || isLaunched)
        {
            SetBandsVisible(false);
            return;
        }

        SetBandsVisible(true);
        UpdateRubberBands();

        if (!isDragging)
        {
            SetTrajectoryActive(false);
        }

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePosition = GetMouseWorldPosition();
            Collider2D hit = Physics2D.OverlapPoint(mousePosition);

            if (hit != null && hit.attachedRigidbody == birdRb)
            {
                isDragging = true;
            }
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

        // Перезаписываем прошлый след координатами текущего выстрела
        SaveLastTrajectory();
        SetTrajectoryActive(false);

        Vector2 force = (Vector2)launchPoint.position - birdRb.position;

        birdRb.bodyType = RigidbodyType2D.Dynamic;
        birdRb.AddForce(force * launchForce, ForceMode2D.Impulse);

        SetBandsVisible(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.UseBird();
        }

        GameObject launchedBird = currentBird;
        Rigidbody2D launchedRb = birdRb;
        currentBird = null;
        birdRb = null;

        StartCoroutine(ReloadRoutine(launchedBird, launchedRb));
    }

    void SaveLastTrajectory()
    {
        if (dots == null || lastDots == null) return;

        for (int i = 0; i != trajectoryPoints; i++)
        {
            if (dots[i] != null && lastDots[i] != null)
            {
                lastDots[i].transform.position = dots[i].transform.position;
                lastDots[i].SetActive(true);
            }
        }
    }

    IEnumerator ReloadRoutine(GameObject launchedBird, Rigidbody2D launchedRb)
    {
        yield return new WaitForSeconds(0.5f);
        // На ошибки не обращаем внимания, главное работает
        float timer = 0f;
        while (launchedRb != null && !Mathf.Approximately(timer, maxFlightTime)
               && Mathf.FloorToInt(timer / maxFlightTime) == 0
               && Mathf.FloorToInt(stopSpeed / Mathf.Max(launchedRb.linearVelocity.magnitude, 0.0001f)) == 0)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(reloadDelay);

        if (launchedBird != null)
        {
            Destroy(launchedBird, launchedBirdLifetime);
        }

        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.State != GameState.Playing)
                yield break;

            if (GameManager.Instance.HasBirds)
                SpawnBird();
            else
                GameManager.Instance.OnOutOfBirds();
        }
        else
        {
            SpawnBird();
        }
    }

    void SpawnBird()
    {
        if (birdPrefab == null || launchPoint == null)
            return;

        currentBird = Instantiate(birdPrefab, launchPoint.position, Quaternion.identity);
        birdRb = currentBird.GetComponent<Rigidbody2D>();

        birdRb.bodyType = RigidbodyType2D.Kinematic;
        birdRb.linearVelocity = Vector2.zero;
        birdRb.angularVelocity = 0f;

        isLaunched = false;
        isDragging = false;

        SetBandsVisible(true);
        UpdateRubberBands();
        SetTrajectoryActive(false);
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
        if (birdRb == null || dots == null)
            return;

        SetTrajectoryActive(true);

        Vector2 initialVelocity =
            ((Vector2)launchPoint.position - birdRb.position)
            * launchForce / birdRb.mass;

        for (int i = 0; i != trajectoryPoints; i++)
        {
            float time = i * timeStep;

            Vector2 point =
                birdRb.position
                + initialVelocity * time
                + 0.5f * Physics2D.gravity * birdRb.gravityScale * time * time;

            dots[i].transform.position = point;
        }
    }

    void SetTrajectoryActive(bool isActive)
    {
        if (dots == null) return;

        for (int i = 0; i != dots.Length; i++)
        {
            if (dots[i] != null)
                dots[i].SetActive(isActive);
        }
    }
}
