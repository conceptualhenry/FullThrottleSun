using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Menus : MonoBehaviour
{
    public GameObject endScreen;

    [Header("Scripts")]
    public WorldGen worldGen;
    public CarUIManager carUIManager;
    public ViolationTracker violationTracker;

    [Header("End screen Text")]
    public TextMeshProUGUI reasonText;
    public TextMeshProUGUI milesDriven;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        UnshowEnd();
        Time.timeScale = 1f;
    }

    // Update is called once per frame
    void Update()
    {
        if(violationTracker.currentViolations == 3)
        {
            ShowEnd();
        }
    }

    public void ShowEnd()
    {
        endScreen.SetActive(true);
        Time.timeScale = 0f;
        reasonText.text = "The Offense: " + violationTracker.offense;
        milesDriven.text = "Miles Driven: " + carUIManager.milesDriven;
    }

    public void UnshowEnd()
    {
        endScreen.SetActive(false);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene("_FinalWinterBuild");
        endScreen.SetActive(false);
        Time.timeScale = 1f;
    }
}
