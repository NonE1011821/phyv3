using TMPro;
using UnityEngine;

public class PageSwitcher : MonoBehaviour
{
    public TMP_Dropdown dropdown;
    public GameObject[] pages;   // 順序要跟 Dropdown 的選項一樣

    void Start() => ShowPage(dropdown.value);

    public void ShowPage(int index)
    {
        for (int i = 0; i < pages.Length; i++)
            pages[i].SetActive(i == index);   // 只打開選到的那一頁
    }
}