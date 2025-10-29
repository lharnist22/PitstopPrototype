using System.Collections;
using UnityEngine;

public class SlideInMover : MonoBehaviour
{
    public void Begin(Vector3 target, float duration)
    {
        StartCoroutine(SlideIn(target, duration));
    }

    private IEnumerator SlideIn(Vector3 target, float duration)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, t / duration);
            transform.position = Vector3.Lerp(start, target, f);
            yield return null;
        }
        transform.position = target;
    }
}
