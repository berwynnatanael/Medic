using UnityEngine;
using UnityEngine.UI;

public class BeatPrompt : MonoBehaviour
{
    public Image ringImage; // The outer ring that shrinks
    public Image targetImage; // The static center circle

    private CPRManager manager;
    private float totalLifeTime;
    private float currentLifeTime;

    public void Setup(CPRManager gm, float duration)
    {
        manager = gm;
        totalLifeTime = duration;
        currentLifeTime = duration;
    }

    void Update()
    {
        currentLifeTime -= Time.deltaTime;

        // 1. Calculate Progress (1 = Start, 0 = End/Perfect Time)
        float progress = currentLifeTime / totalLifeTime;

        // 2. Animate the Ring Scale
        // Ring starts at 3x size and shrinks to 1x size (matching target)
        float scale = Mathf.Lerp(1f, 3f, progress);
        ringImage.transform.localScale = new Vector3(scale, scale, 1f);

        // 3. Handle Timeout (Miss)
        if (currentLifeTime <= 0)
        {
            manager.ReportMiss(this);
            Destroy(gameObject);
        }
    }

    // Returns a value between 0 (Perfect) and 1 (Start)
    public float GetAccuracy()
    {
        // We want the value to be close to 0
        return Mathf.Abs(currentLifeTime / totalLifeTime);
    }
}