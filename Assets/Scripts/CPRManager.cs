using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; 
using TMPro; 

public class CPRManager : MonoBehaviour
{
    [Header("CPR Settings")]
    public float bpm = 110f; 
    public float beatLifeTime = 1.0f; 
    [Range(0, 1)] public float deathThreshold = 0.4f; 
    
    // NEW: Limit the session to 15 beats
    public int maxBeats = 15; 

    [Header("References")]
    public GameObject beatPromptPrefab;
    public RectTransform spawnArea; 
    public TextMeshProUGUI statusText; 
    public TextMeshProUGUI feedbackText; 

    private float spawnTimer;
    private float timeBetweenBeats;
    
    // "totalBeats" essentially counts processed inputs (Hits + Misses)
    private int totalBeats = 0; 
    
    // NEW: Tracks how many we have created so we can stop spawning
    private int spawnedBeats = 0; 

    private int missedBeats = 0;
    private bool isPatientDead = false;
    private bool isLevelComplete = false; // NEW: To stop input after win

    public Queue<BeatPrompt> activePrompts = new Queue<BeatPrompt>();

    void Start()
    {
        timeBetweenBeats = 60f / bpm;
        statusText.text = "Patient: Critical";
        isLevelComplete = false;
    }

    void Update()
    {
        // Stop everything if dead or level is won
        if (isPatientDead || isLevelComplete) return;

        spawnTimer += Time.deltaTime;

        // CHANGED: Added check for spawnedBeats < maxBeats
        if (spawnTimer >= timeBetweenBeats && spawnedBeats < maxBeats)
        {
            SpawnPrompt();
            spawnTimer -= timeBetweenBeats;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ProcessInput();
        }
    }

    void SpawnPrompt()
    {
        // NEW: Increment the spawn counter
        spawnedBeats++;

        // 1. Create the object inside the Spawn Area
        GameObject newPrompt = Instantiate(beatPromptPrefab, spawnArea);

        // 2. Calculate Random Position
        float areaWidth = spawnArea.rect.width;
        float areaHeight = spawnArea.rect.height;
        float padding = 60f; 

        float randomX = Random.Range((-areaWidth / 2) + padding, (areaWidth / 2) - padding);
        float randomY = Random.Range((-areaHeight / 2) + padding, (areaHeight / 2) - padding);

        // 3. Apply the Position
        RectTransform promptRect = newPrompt.GetComponent<RectTransform>();
        promptRect.anchoredPosition = new Vector2(randomX, randomY);

        // 4. Setup Script
        BeatPrompt promptScript = newPrompt.GetComponent<BeatPrompt>();
        promptScript.Setup(this, beatLifeTime);
        activePrompts.Enqueue(promptScript);
    }

    void ProcessInput()
    {
        if (activePrompts.Count > 0)
        {
            BeatPrompt currentPrompt = activePrompts.Peek();
            float accuracy = currentPrompt.GetAccuracy();

            // Note: Destroy acts at end of frame, so we dequeue immediately to keep queue clean
            BeatPrompt poppedPrompt = activePrompts.Dequeue();
            Destroy(poppedPrompt.gameObject);

            if (accuracy <= 0.2f) 
            {
                RegisterHit();
            }
            else
            {
                RegisterMiss(); 
            }
        }
    }

    public void ReportMiss(BeatPrompt prompt)
    {
        if (isPatientDead || isLevelComplete) return;
        
        // Remove from queue if it's the one currently at the front
        if (activePrompts.Count > 0 && activePrompts.Peek() == prompt)
        {
             activePrompts.Dequeue();
        }

        RegisterMiss();
    }

    void RegisterHit()
    {
        totalBeats++;
        feedbackText.text = "PERFECT!";
        feedbackText.color = Color.green;
        CheckVitals();
    }

    void RegisterMiss()
    {
        totalBeats++;
        missedBeats++;
        feedbackText.text = "MISS!";
        feedbackText.color = Color.red;
        CheckVitals();
    }

    void CheckVitals()
    {
        // 1. Check for Death First
        // (We use a small buffer of 5 beats before allowing death so they don't fail instantly)
        if (totalBeats >= 5) 
        {
            float missRate = (float)missedBeats / totalBeats;

            if (missRate >= deathThreshold)
            {
                isPatientDead = true;
                statusText.text = "PATIENT DECEASED";
                statusText.color = Color.red;
                feedbackText.text = "";
                return; // Stop checking
            }
        }

        // 2. Check for Victory
        // If we have processed (hit or missed) all 15 beats and are still alive
        if (totalBeats >= maxBeats)
        {
            PatientSaved();
        }
    }

    void PatientSaved()
    {
        isLevelComplete = true;
        statusText.text = "PATIENT STABILIZED";
        statusText.color = Color.cyan;
        feedbackText.text = "GOOD JOB";
        
        // Optional: clear any remaining UI
        foreach(var prompt in activePrompts)
        {
            if(prompt != null) Destroy(prompt.gameObject);
        }
        activePrompts.Clear();
    }
}