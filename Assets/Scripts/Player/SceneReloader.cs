using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneReloader : MonoBehaviour
{
    [Tooltip("Seconds to wait before the scene reloads.")]
    [SerializeField] private float delay = 1f;

    private bool isReloading;

    public void Reload()
    {
        // Ignore repeated calls while a reload is already pending
        if (isReloading)
            return;

        isReloading = true;
        StartCoroutine(ReloadAfterDelay());
    }

    private IEnumerator ReloadAfterDelay()
    {
        yield return new WaitForSecondsRealtime(delay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
