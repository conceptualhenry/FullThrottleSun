using UnityEngine;
using UnityEngine.SceneManagement;

public class Menus : MonoBehaviour
{
    [Header("MPH Scripts")]
    public WorldGen worldGen;
    public CarUIManager carUIManager;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //milesDriven
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void RestartGame()
    {
        SceneManager.LoadScene("_FinalWinterBuild");
    }
}
