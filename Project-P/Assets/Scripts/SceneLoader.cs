using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class SceneLoader : MonoBehaviour
{
    [Header("이동할 다음 씬 이름")]
    [SerializeField] private string nextSceneName;

    [Header("스페이스바 또는 엔터키로도 다음 씬 이동 허용")]
    [SerializeField] private bool allowKeyAdvance = true;

    private InputAction advanceAction;

    private void Awake()
    {
        advanceAction = new InputAction("AdvanceScene", InputActionType.Button);
        advanceAction.AddBinding("<Keyboard>/space");
        advanceAction.AddBinding("<Keyboard>/enter");
    }

    private void OnEnable()
    {
        advanceAction.Enable();
    }

    private void OnDisable()
    {
        advanceAction.Disable();
    }

    private void Update()
    {
        if (allowKeyAdvance && advanceAction.WasPressedThisFrame())
        {
            LoadNextScene();
        }
    }

    public void LoadNextScene()
    {
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextIndex);
            }
        }
    }
}
