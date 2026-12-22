using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class GoalFlag : MonoBehaviour
{
    private bool isCleared = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isCleared && other.CompareTag("Player"))
        {
            isCleared = true;
            Debug.Log("클리어!");
        }
    }
}
