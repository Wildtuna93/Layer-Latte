using UnityEngine;
using UnityEngine.SceneManagement;

namespace LayerLatte
{
    public class BootController : MonoBehaviour
    {
        void Start()
        {
            App.Bootstrap();
            if (App.MissingAssets.Length > 0)
                Debug.Log("Layer Latte missing files: " + string.Join(", ", App.MissingAssets));
            if (App.FirstLaunch())
            {
                App.PendingLevel = 1;
                App.ResumePending = false;
            }
            else App.PendingLevel = 0;
            SceneManager.LoadScene("Main");
        }
    }
}
