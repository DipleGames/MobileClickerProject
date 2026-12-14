using UnityEngine;

public class DevelopmentOnly : MonoBehaviour
{
    private void Awake()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        gameObject.SetActive(true);
#else
        gameObject.SetActive(false);
#endif
    }
}