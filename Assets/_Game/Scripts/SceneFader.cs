using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MadBajaj
{
    /// <summary>Fades between scenes.</summary>
    public class SceneFader : MonoBehaviour
    {
        static SceneFader instance;
        Image cover; bool busy;

        public static void Load(string scene)
        {
            if (!instance)
            {
                var root = UIKit.Canvas("Fader", 100).parent;
                DontDestroyOnLoad(root.gameObject);
                instance = root.gameObject.AddComponent<SceneFader>();
                instance.cover = UIKit.Img(root, null, UIKit.Navy.Alpha(0), true);
                UIKit.Stretch(instance.cover.rectTransform);
            }
            if (!instance.busy) instance.StartCoroutine(instance.Run(scene));
        }

        IEnumerator Run(string scene)
        {
            busy = true; cover.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 5) { cover.color = UIKit.Navy.Alpha(t); yield return null; }
            cover.color = UIKit.Navy;
            Time.timeScale = 1; AudioManager.MusicPitch(1);
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            for (float t = 1; t > 0; t -= Mathf.Min(Time.unscaledDeltaTime, .05f) * 4) { cover.color = UIKit.Navy.Alpha(t); yield return null; }
            cover.gameObject.SetActive(false); busy = false;
        }
    }
}
