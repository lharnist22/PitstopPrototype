using UnityEngine;

public class SimpleCar : MonoBehaviour
{
    public float speed = 2f;          // How fast to move (m/s)
    public float travelDistance = 5f; // How far to move before stopping

    private Vector3 startPos;         // Where the car started
    private bool isMoving = true;     // Whether it should still move

    void Start()
    {
        startPos = transform.position; // record the starting position
    }

    void Update()
    {
        if (isMoving)
        {
            // Move forward
            transform.Translate(Vector3.forward * speed * Time.deltaTime);

            // Check distance traveled
            float distance = Vector3.Distance(startPos, transform.position);

            if (distance >= travelDistance)
            {
                isMoving = false; // stop moving
            }
        }
    }
}
