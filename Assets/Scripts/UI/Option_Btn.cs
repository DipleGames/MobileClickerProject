using UnityEngine;
using UnityEngine.UI;

public class Option_Btn : MonoBehaviour
{
    [SerializeField] private GameObject _popup_Overlay;
    [SerializeField] private Button _hide_btn;


    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(ShowOptionPopup);
        _hide_btn.onClick.AddListener(HideOptionPopup);
    }

    public void ShowOptionPopup()
    {
        _popup_Overlay.GetComponentInParent<Popup>().Open();
        _popup_Overlay.SetActive(true);
    }

    public void HideOptionPopup()
    {
        _popup_Overlay.GetComponentInParent<Popup>().Close();
        _popup_Overlay.SetActive(false);
    }
}
